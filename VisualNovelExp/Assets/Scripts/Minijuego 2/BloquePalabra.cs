using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class BloquePalabra : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public TextMeshProUGUI texto;
    public string valor;
    public Transform contenedorOriginal;

    private RectTransform rt;
    private Canvas canvas;
    private Image imagenFondo;
    private SlotPalabra slotActual = null;

    private Vector2 anchorMinOrig, anchorMaxOrig, pivotOrig, sizeDeltaOrig;
    private Vector3 escalaOrig = Vector3.one;
    private bool formaGuardada = false;

    [Header("Colores")]
    public Color colorNormal = Color.white;
    public Color colorArrastrando = new Color(1f, 1f, 0.6f);

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        var c = GetComponentInParent<Canvas>();
        canvas = c != null ? c.rootCanvas : null;
        imagenFondo = GetComponent<Image>();
        GuardarFormaOriginal();
    }

    void GuardarFormaOriginal()
    {
        if (formaGuardada) return;
        anchorMinOrig = rt.anchorMin;
        anchorMaxOrig = rt.anchorMax;
        pivotOrig = rt.pivot;
        sizeDeltaOrig = rt.sizeDelta;
        escalaOrig = rt.localScale == Vector3.zero ? Vector3.one : rt.localScale;
        formaGuardada = true;
    }

    void AplicarFormaOriginal()
    {
        rt.anchorMin = anchorMinOrig;
        rt.anchorMax = anchorMaxOrig;
        rt.pivot = pivotOrig;
        rt.sizeDelta = sizeDeltaOrig;
        rt.localScale = escalaOrig;
    }

    public void Configurar(string _valor, Transform _contenedorOriginal)
    {
        valor = _valor;
        texto.text = _valor;
        contenedorOriginal = _contenedorOriginal;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        Vector3 posMundo = rt.position;
        imagenFondo.color = colorArrastrando;


        if (slotActual != null)
        {
            slotActual.LiberarBloque();
            slotActual = null;
        }

        if (canvas != null) transform.SetParent(canvas.transform, false);
        AplicarFormaOriginal();            // vuelve a su tamaño normal mientras se arrastra
        transform.SetAsLastSibling();
        rt.position = posMundo;            // queda justo bajo el cursor
    }

    public void OnDrag(PointerEventData eventData)
    {
        float escala = canvas != null ? canvas.scaleFactor : 1f;
        rt.anchoredPosition += eventData.delta / escala;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        imagenFondo.color = colorNormal;

        SlotPalabra slotCercano = EncontrarSlotCercano();

        if (slotCercano != null && slotCercano.EstaVacio())
        {
            slotActual = slotCercano;
            slotCercano.ColocarBloque(this);
        }
        else
        {
            VolverAlContenedor();
        }
    }

    public void VolverAlContenedor()
    {
        slotActual = null;
        transform.SetParent(contenedorOriginal, false);
        AplicarFormaOriginal();
        rt.anchoredPosition = Vector2.zero;
        imagenFondo.color = colorNormal;
        transform.SetAsLastSibling();

        if (contenedorOriginal is RectTransform c)
            LayoutRebuilder.ForceRebuildLayoutImmediate(c);
    }

    SlotPalabra EncontrarSlotCercano()
    {
        SlotPalabra[] slots = FindObjectsOfType<SlotPalabra>();
        SlotPalabra cercano = null;
        float distanciaMin = 80f; // distancia máxima para soltar

        foreach (var slot in slots)
        {
            float dist = Vector2.Distance(
                rt.position,
                slot.GetComponent<RectTransform>().position
            );
            if (dist < distanciaMin)
            {
                distanciaMin = dist;
                cercano = slot;
            }
        }
        return cercano;
    }
}