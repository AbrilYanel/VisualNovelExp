using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PartGridPanel : MonoBehaviour
{
    [Header("Referencias UI")]
    [Tooltip("El Content del ScrollView con Grid Layout Group")]
    public Transform buttonContainer;
    [Tooltip("Prefab del boton. Si tiene un hijo llamado 'Icon' con Image, ahi pone la miniatura")]
    public GameObject buttonPrefab;

    [Header("Boton 'ninguno'")]
    [Tooltip("Opcional: sprite (una X, por ejemplo). Si esta vacio se usa el texto de abajo")]
    public Sprite noneIcon;
    public string noneLabel = "X";

    [Header("Feedback visual")]
    public Color selectedColor = new Color(1f, 0.8f, 0.2f);
    public Color normalColor = Color.white;

    [Header("Tamaño de celda automático")]
    [Tooltip("Ajusta columnas y cell size del Grid Layout Group segun la cantidad de botones")]
    public bool autoCellSize = true;
    [Tooltip("Columnas con POCAS opciones (celdas grandes). Tiene que ser menor que Max Columns")]
    public int minColumns = 2;
    [Tooltip("Columnas con MUCHAS opciones (celdas chicas). Si ni asi entran, se scrollea hacia abajo")]
    public int maxColumns = 7;
    [Tooltip("Ancho (px) a reservar a la derecha para la barra de scroll vertical. 0 si se superpone")]
    public float scrollbarReserve = 0f;
    [Tooltip("Una celda nunca sera mas chica que esto (en pixeles)")]
    public float minCellSize = 70f;
    [Tooltip("Una celda nunca sera mas grande que esto (en pixeles)")]
    public float maxCellSize = 220f;

    private readonly List<Button> buttons = new List<Button>();

    private GridLayoutGroup grid;
    private float cellAspect = 1f; // alto / ancho, se toma del cell size original
    private int lastCount;

    private void OnEnable()
    {
        // Si el panel estaba desactivado al hacer Populate, el ancho del Content
        // todavia no era valido. Al activarse recalculamos.
        if (lastCount > 0) ApplyCellSize(lastCount);
    }

    public void Populate(List<PartEntry> items, bool includeNone, string selectedId, Action<PartEntry> onSelect)
    {
        if (buttonContainer == null || buttonPrefab == null)
        {
            Debug.LogError("[PartGridPanel] Faltan Button Container o Button Prefab.", this);
            return;
        }

        UiUtil.ClearChildren(buttonContainer);
        buttons.Clear();

        // Cantidad total de botones que vamos a mostrar (incluye el "ninguno")
        int count = includeNone ? 1 : 0;
        if (items != null)
        {
            foreach (var item in items)
                if (item != null) count++;
        }
        lastCount = count;
        ApplyCellSize(count);

        if (includeNone)
        {
            var noneButton = AddButton("Btn_none", noneIcon, noneLabel, () => onSelect?.Invoke(null));
            UiUtil.SetSelected(noneButton, string.IsNullOrEmpty(selectedId), selectedColor, normalColor);
        }

        if (items == null || items.Count == 0)
        {
            Debug.LogWarning("[PartGridPanel] Este slot no tiene piezas importadas.", this);
            return;
        }

        foreach (var item in items)
        {
            if (item == null) continue;

            var captured = item;
            Sprite icon = item.icon != null ? item.icon : item.sprite;

            var button = AddButton("Btn_" + item.id, icon, null, () => onSelect?.Invoke(captured));
            UiUtil.SetSelected(button, item.id == selectedId, selectedColor, normalColor);
        }
    }

    private bool EnsureGrid()
    {
        if (grid != null) return true;
        if (buttonContainer == null) return false;

        grid = buttonContainer.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            Debug.LogWarning("[PartGridPanel] El Button Container no tiene Grid Layout Group.", this);
            return false;
        }

        // Guardamos la proporcion original de la celda para respetarla al escalar
        if (grid.cellSize.x > 0f) cellAspect = grid.cellSize.y / grid.cellSize.x;
        return true;
    }

    private void ApplyCellSize(int count)
    {
        if (!autoCellSize || count <= 0 || !EnsureGrid()) return;

        // Usamos el Viewport (padre del Content) como area visible
        var area = (buttonContainer.parent as RectTransform) ?? (buttonContainer as RectTransform);
        if (area == null) return;

        // Asegura que los tamaños esten actualizados
        Canvas.ForceUpdateCanvases();
        float usableW = area.rect.width - scrollbarReserve - grid.padding.left - grid.padding.right;
        float usableH = area.rect.height - grid.padding.top - grid.padding.bottom;
        if (usableW <= 0f || usableH <= 0f) return; // panel todavia inactivo, se reintenta en OnEnable

        int minCols = Mathf.Max(1, Mathf.Min(minColumns, maxColumns));
        int maxCols = Mathf.Max(minCols, Mathf.Max(minColumns, maxColumns));

        // Probamos de menos a mas columnas y nos quedamos con la primera cantidad
        // en la que TODOS los botones entran sin scroll (asi las celdas quedan lo mas grandes posible).
        // Si ninguna entra, usamos el maximo de columnas y se scrollea.
        int columns = minCols;
        for (int c = minCols; c <= maxCols; c++)
        {
            float cellW = CellWidthFor(c, usableW);
            if (c > minCols && cellW < minCellSize) break; // ya quedarian demasiado chicas

            columns = c;

            float cellH = Mathf.Min(cellW, maxCellSize) * cellAspect;
            int rows = Mathf.CeilToInt(count / (float)c);
            float totalH = rows * cellH + grid.spacing.y * (rows - 1);
            if (totalH <= usableH) break;
        }

        float cell = Mathf.Floor(Mathf.Min(CellWidthFor(columns, usableW), maxCellSize));

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.cellSize = new Vector2(cell, cell * cellAspect);
    }

    private float CellWidthFor(int columns, float usableWidth)
    {
        return (usableWidth - grid.spacing.x * (columns - 1)) / columns;
    }

    private Button AddButton(string objectName, Sprite icon, string label, Action onClick)
    {
        var go = Instantiate(buttonPrefab, buttonContainer);
        go.name = objectName;

        var button = go.GetComponent<Button>();
        if (button == null)
        {
            Debug.LogError("[PartGridPanel] El prefab no tiene componente Button.", this);
            return null;
        }

        var rootImage = go.GetComponent<Image>();
        Image iconImage = null;

        var iconTransform = go.transform.Find("Icon");
        if (iconTransform != null) iconImage = iconTransform.GetComponent<Image>();

        if (iconImage == null)
        {
            var images = go.GetComponentsInChildren<Image>(true);
            if (images.Length > 1) iconImage = images[1];
            else if (images.Length == 1) iconImage = images[0];
        }

        if (iconImage != null)
        {
            if (icon != null)
            {
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.enabled = true;
            }
            else if (iconImage != rootImage)
            {
                iconImage.enabled = false;
            }
        }

        if (icon == null && label != null) UiUtil.SetLabel(go, label);

        buttons.Add(button);
        button.onClick.AddListener(() =>
        {
            Highlight(button);
            onClick?.Invoke();
        });

        return button;
    }

    private void Highlight(Button clicked)
    {
        foreach (var b in buttons)
            UiUtil.SetSelected(b, b == clicked, selectedColor, normalColor);
    }
}