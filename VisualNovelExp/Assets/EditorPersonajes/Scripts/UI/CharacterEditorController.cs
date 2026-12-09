using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CharacterEditorController : MonoBehaviour
{
    [Header("Datos")]
    public CharacterSlotConfig config;
    public CharacterPartLibrary library;

    [Header("Escena")]
    public CharacterLookRenderer lookRenderer;
    public TabBar categoryBar;   
    public TabBar slotBar;       
    public PartGridPanel grid;   

    [Header("Color")]
   
    public VersionEditor version = VersionEditor.Alta;
    ColorPaletteConfig paletas => lookRenderer != null ? lookRenderer.PaletaDe(version) : null;
    public ColorGridPanel colorGrid;

    [Header("Editor simple")]
    public List<string> slotsSoloColor = new List<string>();
    public ColorGridPanel colorGridEnGrilla;
    public List<PiezasPermitidas> piezasPermitidas = new List<PiezasPermitidas>();

    [System.Serializable]
    public class PiezasPermitidas
    {
        public string slotId;
        public List<string> itemIds = new List<string>();
    }

    [Header("Nombre")]
    public TMPro.TMP_InputField inputNombre;
    public string nombrePorDefecto = "Kai";
    public int largoMaximo = 16;

    [Header("Confirmar reset")]
    public GameObject panelConfirmarReset;


    public string nextSceneName = "MainScene";

    [Header("Personaje inicial")]
    public List<string> defaultSlotIds = new List<string>
    {
        "skin_body",
        "hair_front", "hair_upper_back", "hair_lower_back",
        "face_ears", "face_mouth", "face_eye_shape", "face_pupil",
        "clothes_shirt"
    };


    [Header("Editor simple peinados")]
    public string slotPeinado = "hair_style";
    public List<string> slotsDePelo = new List<string>
    {
        "hair_front", "hair_right_front", "hair_left_front", "hair_upper_back",
        "hair_lower_back", "hair_left_lower", "hair_right_lower"
    };
    public List<Peinado> peinados = new List<Peinado>();

    [System.Serializable]
    public class Peinado
    {
        [Tooltip("ID del ícono en el slot de peinado (ej: 001)")]
        public string itemId;
        public List<SlotSelection> piezas = new List<SlotSelection>();
        [Tooltip("Color de las piezas: grupo de la paleta + índice (ej: hair / 3). Vacío = color por defecto")]
        public List<ColorSelection> colores = new List<ColorSelection>();
    }

    private CharacterLook current = new CharacterLook();
    private SlotDefinition currentSlot;

   

    void Start()
    {
        if (config == null || library == null || lookRenderer == null ||
            categoryBar == null || slotBar == null || grid == null)
        {
            Debug.LogError("[EditorController] Faltan referencias en el Inspector.", this);
            return;
        }

        ResearchAnalytics.LogEditorOpen();
        EventosJuego.Emitir("editor_inicio");

        if (CharacterLookSaveSystem.HasSavedLook())
        {
            current = CharacterLookSaveSystem.Load();
            current.RemoveInvalid(library);
            EnsureRequiredSlots(current);
        }
        else
        {
            current = CreateDefaultLook();
        }

        current.version = version.ToString();
        if (paletas == null)
            Debug.LogWarning($"[EditorController] El renderer no tiene asignada la Paleta {version}.", this);

        lookRenderer.ApplyLook(current);
        if (panelConfirmarReset) panelConfirmarReset.SetActive(false);
        if (inputNombre)
        {
            inputNombre.characterLimit = largoMaximo;
            inputNombre.text = current.nombre ?? "";
            inputNombre.onEndEdit.AddListener(GuardarNombre);
        }

        categoryBar.Populate(
            config.categories.Select(c => c.displayName).ToList(),
            OpenCategory,
            0);
        OpenCategory(0);
    }


    public void OpenCategory(int index)
    {
        if (index < 0 || index >= config.categories.Count) return;

        var slots = config.categories[index].slots;
        if (slots.Count == 0) return;

        slotBar.gameObject.SetActive(true);
        slotBar.Populate(
            slots.Select(s => s.displayName).ToList(),
            i => OpenSlot(slots[i]),
            0);

        OpenSlot(slots[0]);

        if (slots.Count <= 1) slotBar.gameObject.SetActive(false);
    }

    private void OpenSlot(SlotDefinition slot)
    {
        currentSlot = slot;

        bool soloColor = EsSoloColor(slot.id);
        grid.gameObject.SetActive(!soloColor);
        if (colorGridEnGrilla) colorGridEnGrilla.gameObject.SetActive(soloColor);

        if (soloColor)
        {
            if (colorGrid) colorGrid.gameObject.SetActive(false);
            MostrarColoresEnGrilla(slot);
            return;
        }

        var items = FiltrarPermitidas(slot.id, library.GetItems(slot.id));

        if (EsSlotPeinado(slot.id))
            grid.Populate(items, false, PeinadoActual(), SelectPeinado);   
        else
            grid.Populate(items, slot.canBeEmpty, current.GetItemId(slot.id), entry => SelectPart(slot, entry));

        MostrarPaleta(slot);
    }


    private List<PartEntry> FiltrarPermitidas(string slotId, IEnumerable<PartEntry> items)
    {
        if (items == null) return new List<PartEntry>();
        var lista = items.ToList();

        var regla = piezasPermitidas.Find(r => r.slotId == slotId);
        if (regla == null || regla.itemIds.Count == 0) return lista;

        var resultado = new List<PartEntry>();
        foreach (string id in regla.itemIds)
        {
            var entry = lista.Find(e => e.id == id);
            if (entry != null) resultado.Add(entry);
            else Debug.LogWarning($"[EditorController] {slotId}={id} está en Piezas Permitidas pero no existe en la biblioteca.", this);
        }
        return resultado;
    }


    private bool EsSoloColor(string slotId)
    {
        return colorGridEnGrilla != null && slotsSoloColor.Contains(slotId);
    }

    private void MostrarColoresEnGrilla(SlotDefinition slot)
    {
        var grupo = paletas != null ? paletas.GrupoQueAparece(slot.id) : null;
        if (grupo == null || grupo.colores.Count == 0)
        {
            Debug.LogWarning($"[EditorController] {slot.id} está en Slots Solo Color pero ninguna paleta aparece en él.", this);
            colorGridEnGrilla.gameObject.SetActive(false);
            return;
        }

        int actual = current.GetColorIndex(grupo.id);
        if (actual < 0) actual = grupo.colorPorDefecto;
        colorGridEnGrilla.Populate(grupo, actual, i => SelectColor(grupo, i));
    }

  
    private void SelectPart(SlotDefinition slot, PartEntry entry)
    {
        current.SetItemId(slot.id, entry?.id);
        lookRenderer.SetPart(slot.id, entry);
        ResearchAnalytics.LogEditorInteraction(slot.id, entry != null ? entry.id : "none");
        EventosJuego.Emitir("editor_seleccion", slot.id + ":" + (entry != null ? entry.id : "none"));
    }

  
    private bool EsSlotPeinado(string slotId)
    {
        return !string.IsNullOrEmpty(slotPeinado) && peinados.Count > 0 && slotId == slotPeinado;
    }

    // un clic en el ícono pone todas las piezas del peinado, el ícono no se guarda ni se dibuja
    private void SelectPeinado(PartEntry icono)
    {
        if (icono == null) return;
        var p = peinados.Find(x => x.itemId == icono.id);
        if (p == null)
        {
            Debug.LogWarning($"[EditorController] El ícono {icono.id} no tiene peinado cargado en la lista.", this);
            return;
        }

        foreach (string slotId in slotsDePelo)
        {
            var sel = p.piezas.Find(s => s.slotId == slotId);
            string itemId = sel != null ? sel.itemId : null;
            PartEntry pieza = string.IsNullOrEmpty(itemId) ? null : library.FindById(slotId, itemId);
            if (!string.IsNullOrEmpty(itemId) && pieza == null)
                Debug.LogWarning($"[EditorController] El peinado {p.itemId} usa {slotId}={itemId}, que no existe.", this);

            current.SetItemId(slotId, pieza?.id);
        }

        // Primero vuelve al color por defecto todos los grupos que usan los peinados,
        // así no queda el color del peinado anterior. después pone los de este peinado
        foreach (string grupoId in GruposDeColorDePeinados())
            current.SetColorIndex(grupoId, -1);
        foreach (var c in p.colores)
            current.SetColorIndex(c.grupoId, c.indice);

        // ApplyLook redibuja piezas y colores juntos
        lookRenderer.ApplyLook(current);

        // Un solo registro por clic
        ResearchAnalytics.LogEditorInteraction(slotPeinado, icono.id);
        EventosJuego.Emitir("editor_seleccion", slotPeinado + ":" + icono.id);
    }

    private string PeinadoActual()
    {
        foreach (var p in peinados)
        {
            bool igual = true;
            foreach (string slotId in slotsDePelo)
            {
                var sel = p.piezas.Find(s => s.slotId == slotId);
                string esperado = sel != null ? sel.itemId ?? "" : "";
                string actual = current.GetItemId(slotId) ?? "";
                if (esperado != actual) { igual = false; break; }
            }

            if (igual)
            {
                foreach (string grupoId in GruposDeColorDePeinados())
                {
                    var c = p.colores.Find(x => x.grupoId == grupoId);
                    int esperado = c != null ? c.indice : ColorPorDefecto(grupoId);
                    int actual = current.GetColorIndex(grupoId);
                    if (actual < 0) actual = ColorPorDefecto(grupoId);
                    if (esperado != actual) { igual = false; break; }
                }
            }

            if (igual) return p.itemId;
        }
        return null;
    }

    private List<string> GruposDeColorDePeinados()
    {
        return peinados.SelectMany(p => p.colores).Select(c => c.grupoId).Distinct().ToList();
    }

    private int ColorPorDefecto(string grupoId)
    {
        var grupo = paletas != null ? paletas.grupos.Find(g => g.id == grupoId) : null;
        return grupo != null ? grupo.colorPorDefecto : -1;
    }

    // Muestra la grilla de color si esta subcategoría tiene paleta. sino la oculta
    private void MostrarPaleta(SlotDefinition slot)
    {
        if (colorGrid == null) return;
        var grupo = paletas != null ? paletas.GrupoQueAparece(slot.id) : null;
        bool hay = grupo != null && grupo.colores.Count > 0;
        colorGrid.gameObject.SetActive(hay);
        if (!hay) return;

        int actual = current.GetColorIndex(grupo.id);
        if (actual < 0) actual = grupo.colorPorDefecto;
        colorGrid.Populate(grupo, actual, i => SelectColor(grupo, i));
    }

    private void SelectColor(GrupoColor grupo, int indice)
    {
        current.SetColorIndex(grupo.id, indice);
        lookRenderer.ApplyLook(current);
        ResearchAnalytics.LogEditorInteraction("color_" + grupo.id, indice.ToString());
        EventosJuego.Emitir("editor_color", grupo.id + ":" + indice);
    }


    public void ResetCharacter()
    {
        string nombre = current.nombre;
        current = CreateDefaultLook();
        current.nombre = nombre;               
        lookRenderer.ApplyLook(current);
        if (currentSlot != null) OpenSlot(currentSlot);
        ResearchAnalytics.LogEditorInteraction("reset", "reset_character");
        EventosJuego.Emitir("editor_reset");
    }

    public void PedirReset()
    {
        if (panelConfirmarReset) panelConfirmarReset.SetActive(true);
        else ResetCharacter();
    }

    public void ConfirmarReset()
    {
        if (panelConfirmarReset) panelConfirmarReset.SetActive(false);
        ResetCharacter();
    }

    public void CancelarReset()
    {
        if (panelConfirmarReset) panelConfirmarReset.SetActive(false);
        ResearchAnalytics.LogEditorInteraction("reset", "cancelado");
        EventosJuego.Emitir("editor_reset_cancelado");
    }

    private void GuardarNombre(string texto)
    {
        current.nombre = texto.Trim();
        EventosJuego.Emitir("editor_nombre", current.nombre.Length.ToString());
    }

    public void ConfirmAndSave()
    {
        ResearchAnalytics.LogEditorClose();
        EventosJuego.Emitir("editor_fin", $"piezas{current.selections.Count}:colores{current.colores.Count}");

        if (inputNombre) current.nombre = inputNombre.text.Trim();
        if (string.IsNullOrEmpty(current.nombre)) current.nombre = nombrePorDefecto;
        current.version = version.ToString();   // el juego usa la paleta de esta versión
        CharacterLookSaveSystem.Save(current);
        CharacterLookSaveSystem.DeleteLegacySave();
        Debug.Log($"Guardado: {current}");

        if (!string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    public CharacterLook GetCurrentLook() => current;


    private CharacterLook CreateDefaultLook()
    {
        var look = new CharacterLook { version = version.ToString() };
        foreach (string slotId in defaultSlotIds)
        {
            var items = library.GetItems(slotId);
            if (items != null && items.Count > 0) look.SetItemId(slotId, items[0].id);
        }
        EnsureRequiredSlots(look);
        return look;
    }

    private void EnsureRequiredSlots(CharacterLook look)
    {
        foreach (var slot in config.AllSlots())
        {
            if (EsSlotPeinado(slot.id)) continue;
            if (slot.canBeEmpty || look.HasItem(slot.id)) continue;

            var items = library.GetItems(slot.id);
            if (items != null && items.Count > 0) look.SetItemId(slot.id, items[0].id);
        }
    }
}