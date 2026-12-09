using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SlotPalabra : MonoBehaviour
{
    public BloquePalabra OcupadoPor { get; private set; }
    private Image imagenFondo;

    public Color colorVacio = new Color(0.9f, 0.9f, 0.9f);
    public Color colorOcupado = new Color(0.8f, 0.95f, 0.8f);

    void Awake()
    {
        imagenFondo = GetComponent<Image>();
        imagenFondo.color = colorVacio;
    }

    public void ColocarBloque(BloquePalabra bloque)
    {
        // Si había otro bloque, lo devolvemos a su contenedor
        if (OcupadoPor != null && OcupadoPor != bloque)
            OcupadoPor.VolverAlContenedor();

        OcupadoPor = bloque;
        RectTransform bloqueRT = bloque.GetComponent<RectTransform>();

        bloque.transform.SetParent(transform, false);

        // Que ocupe todo el slot, sin heredar escalas raras
        bloqueRT.localScale = Vector3.one;
        bloqueRT.anchorMin = Vector2.zero;
        bloqueRT.anchorMax = Vector2.one;
        bloqueRT.offsetMin = Vector2.zero;
        bloqueRT.offsetMax = Vector2.zero;

        imagenFondo.color = colorOcupado;
    }

    // Solo libera el slot. El bloque se encarga de moverse (BloquePalabra).
    public void LiberarBloque()
    {
        OcupadoPor = null;
        imagenFondo.color = colorVacio;
    }

    public bool EstaVacio() => OcupadoPor == null;
}