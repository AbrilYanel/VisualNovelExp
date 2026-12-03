using UnityEngine;
using TMPro;
using Unity.VisualScripting;

public class IndicadorInteraccion : MonoBehaviour
{
    [SerializeField] TMP_Text textoInteraccion;          // texto centrado en el Canvas
    [SerializeField] float distancia = 1f;             // usa la misma distancia que Player_Camera
    [SerializeField] string textoPorDefecto = "Presiona E";
    [Tooltip("Oculta el texto cuando el cursor está libre (diálogos, minijuegos, pausa, journal)")]
    [SerializeField] bool ocultarConCursorLibre = true;

    Camera cam;
    [SerializeField] public Player_Camera jugadorCamara;

    void Start()
    {
        cam = Camera.main;
        distancia = jugadorCamara.interactDistance;
        Mostrar(null);
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        Mostrar(BuscarTexto());
    }

    string BuscarTexto()
    {
        if (cam == null) return null;
        if (ocultarConCursorLibre && Cursor.lockState != CursorLockMode.Locked) return null;

       /* Debug.DrawRay(cam.transform.position, cam.transform.forward * distancia, Color.red);*/

        if (!Physics.Raycast(cam.transform.position, cam.transform.forward,
                             out RaycastHit hit, distancia, ~0, QueryTriggerInteraction.Ignore))
            return null;

       /* Debug.Log($"Golpea: {hit.collider.name} a {hit.distance:F2}");*/

        var interactuable = hit.collider.GetComponentInParent<IInteractuable>();
        if (interactuable == null) return null;

        if (interactuable is Behaviour b && !b.isActiveAndEnabled) return null;

        var npc = hit.collider.GetComponentInParent<Interaccion_NPC>();
        if (npc != null && npc.completado && !npc.repetible) return null;

        var mensaje = hit.collider.GetComponentInParent<MensajeInteraccion>();
        if (mensaje != null && !string.IsNullOrEmpty(mensaje.texto)) return mensaje.texto;

        return textoPorDefecto;
    }

    void Mostrar(string texto)
    {
        if (textoInteraccion == null) return;

        bool visible = !string.IsNullOrEmpty(texto);
        if (visible && textoInteraccion.text != texto) textoInteraccion.text = texto;
        if (textoInteraccion.gameObject.activeSelf != visible) textoInteraccion.gameObject.SetActive(visible);
    }

    void OnDisable()
    {
        if (textoInteraccion != null) textoInteraccion.gameObject.SetActive(false);
    }
}