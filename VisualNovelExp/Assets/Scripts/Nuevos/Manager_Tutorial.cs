using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Manager_Tutorial : MonoBehaviour
{
    public static Manager_Tutorial I;

    [System.Serializable]
    public class Paso
    {
        [TextArea(2, 4)] public string texto;
        public string eventoEsperado;
    }

    public float velocidadTexto = 0.03f;
    Coroutine corutinaTexto;

    public PlayerProgress playerProgress;
    public GameObject panelTutorial;
    public TextMeshProUGUI textoTutorial;
    public List<Paso> pasos = new List<Paso>();

    int indice;
    public bool Completo { get; private set; }
    public bool PuedeSalir => Completo ||
        (indice < pasos.Count && pasos[indice].eventoEsperado == "puerta");

    void Awake() { I = this; }
    void OnDestroy() { if (I == this) I = null; }
    void OnEnable() { EventosJuego.AlOcurrir += AlEvento; }
    void OnDisable() { EventosJuego.AlOcurrir -= AlEvento; }

    void Start()
    {
        // Al volver a casa desde la ciudad, el tutorial no se repite
        if (playerProgress != null && playerProgress.tutorialCompleto)
        {
            Completo = true;
            if (panelTutorial) panelTutorial.SetActive(false);
            return;
        }

        if (playerProgress == null)
            Debug.LogWarning("[Tutorial] Falta asignar Player Progress: el tutorial se repetirá al volver a casa.", this);
        if (playerProgress != null) indice = Mathf.Clamp(playerProgress.pasoTutorial, 0, pasos.Count);
        if (indice >= pasos.Count) { Terminar(); return; }
        if (indice > 0) { Mostrar(); return; } 

        if (pasos.Count == 0) { Terminar(); return; }
        EventosJuego.Emitir("tutorial_inicio");
        Mostrar();
    }

    void AlEvento(string evento, string detalle)
    {
        if (Completo || indice >= pasos.Count) return;
        if (evento != pasos[indice].eventoEsperado) return;
        indice++;
        if (playerProgress != null) playerProgress.pasoTutorial = indice;
        EventosJuego.Emitir("tutorial_paso", indice.ToString());
        if (indice >= pasos.Count) Terminar();
        else Mostrar();
    }

    public bool PermiteEvento(string evento)
    {
        if (Completo) return true;
        if (evento == "cama") return false;   // no se puede dormir durante el tutorial

        if (indice < pasos.Count && pasos[indice].eventoEsperado == evento) return true;
        for (int i = indice + 1; i < pasos.Count; i++)
            if (pasos[i].eventoEsperado == evento) return false;                         
        return true;                                                                      
    }

    void Mostrar()
    {
        if (panelTutorial) panelTutorial.SetActive(true);
        if (textoTutorial)
        {
            if (corutinaTexto != null) StopCoroutine(corutinaTexto);
            corutinaTexto = StartCoroutine(EscribirTexto(pasos[indice].texto));
        }
    }

    IEnumerator EscribirTexto(string textoCompleto)
    {
        textoTutorial.text = textoCompleto;
        textoTutorial.maxVisibleCharacters = 0;

        textoTutorial.ForceMeshUpdate();
        int totalCaracteres = textoTutorial.textInfo.characterCount;

        for (int i = 0; i <= totalCaracteres; i++)
        {
            textoTutorial.maxVisibleCharacters = i;
            yield return new WaitForSeconds(velocidadTexto);
        }

        corutinaTexto = null;
    }

    void Terminar()
    {
        Completo = true;
        Debug.Log("[Tutorial] Terminado");
        if (playerProgress != null) playerProgress.tutorialCompleto = true;
        if (panelTutorial) panelTutorial.SetActive(false);
        EventosJuego.Emitir("tutorial_fin");

    }
}