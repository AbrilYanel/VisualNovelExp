using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Objeto_Casa : MonoBehaviour, IInteractuable
{
    public enum Accion { SoloPalabra, Espejo, Comer, Dormir, Entretener, Puerta }

    [Header("Qué hace")]
    public Accion accion = Accion.SoloPalabra;
    [Tooltip("Evento para el tutorial: espejo, refrigerador, cama, pc, puerta")]
    public string idEvento = "objeto";
    public float cantidad = 40f;

    [Header("Sonido")]
    [Tooltip("Sonido que suena al interactuar con este objeto")]
    public AudioClip sonido;
    [Range(0f, 1f)] public float volumen = 1f;

    [Header("Palabra que enseña")]
    public string hiragana = "<b>かがみ</b>";
    public string romaji = "<b>kagami</b>";
    public string traduccion = "<b>espejo</b>";

    [Header("Según la acción")]
    public PlayerProgress playerProgress;
    [TextArea(2, 4)] public string mensajeExtra;
    public string escenaDestino = "Ciudad";
    public string puntoDestino = "desde_casa";

    public void Interact()
    {
        if (Manager_Tutorial.I != null && !Manager_Tutorial.I.PermiteEvento(idEvento))
        {
            Mostrar("Todavía no. Sigue las indicaciones de arriba.");
            return;
        }
        RegistrarPalabra();
        string palabra = $"{hiragana}  ({romaji})  =  {traduccion}";

        switch (accion)
        {
            case Accion.SoloPalabra:
                Reproducir();
                Mostrar(palabra);
                EventosJuego.Emitir(idEvento);
                break;

            case Accion.Espejo:
                Reproducir();
                Mostrar(palabra + "\nEste eres tú. Presiona C cuando quieras verte.");
                if (Panel_Personaje.I) Panel_Personaje.I.Abrir();
                EventosJuego.Emitir(idEvento);
                break;

            case Accion.Comer:
                if (playerProgress != null && playerProgress.ConsumirComida())
                {
                    Reproducir();
                    Manager_Necesidades.I.Sumar(Necesidad.Hambre, cantidad);
                    Mostrar(palabra + $"\nComiste. Comida que queda: {playerProgress.comida}");
                    EventosJuego.Emitir(idEvento);
                }
                else
                {
                    Mostrar(palabra + "\nNo queda comida. Cómprala en la konbini.");
                }
                break;

            case Accion.Dormir:
                Reproducir();
                Fundido.I.Hacer(
                    () => Manager_Necesidades.I.Sumar(Necesidad.Energia, 100f),
                    1.2f,
                    () =>
                    {
                        if (Manager_Dia.I) Manager_Dia.I.Dormir();
                        else Mostrar(palabra + "\nDormiste y recuperaste toda tu energía.");
                    });
                EventosJuego.Emitir(idEvento);
                break;

            case Accion.Entretener:
                Reproducir();
                bool primeraVez = Partida.vistos.Add("mensaje_" + idEvento);
                string extra = primeraVez ? mensajeExtra : "";

                Manager_Necesidades.I.Sumar(Necesidad.Diversion, cantidad);
                if (string.IsNullOrEmpty(extra))
                {
                    Mostrar(palabra + "\nTe divertiste un rato.");
                }
                else
                {
                    MostrarConBoton(palabra + "\n\n" + extra);
                }

                EventosJuego.Emitir(idEvento);
                break;

            case Accion.Puerta:
                if (Manager_Tutorial.I != null && !Manager_Tutorial.I.PuedeSalir)
                {
                    Mostrar("Antes de salir, termina de revisar la casa.");
                    return;
                }
                Reproducir();
                EventosJuego.Emitir(idEvento);
                EventosJuego.Emitir("cambio_escena", escenaDestino);
                Punto_Aparicion.siguiente = puntoDestino;
                Fundido.I.Hacer(() => SceneManager.LoadScene(escenaDestino), 0.2f);
                break;
        }
    }

    // Reproduce el sonido en un objeto temporal que sobrevive al cambio de escena
    // (importante para la puerta, que carga otra escena enseguida).
    void Reproducir()
    {
        if (sonido == null) return;

        var go = new GameObject("Sonido_" + idEvento);
        DontDestroyOnLoad(go);

        var fuente = go.AddComponent<AudioSource>();
        fuente.clip = sonido;
        fuente.volume = volumen;
        fuente.spatialBlend = 0f; // 2D: se escucha igual sin importar la distancia
        fuente.Play();

        Destroy(go, sonido.length + 0.1f);
    }

    void RegistrarPalabra()
    {
        if (string.IsNullOrEmpty(romaji)) return;
        if (!Partida.vistos.Add("palabra_" + romaji)) return; // ya registrada en esta partida
        var journal = FindObjectOfType<Manager_Journal>();
        if (journal) journal.RegistrarPalabras(new List<PalabraAprendida> {
            new PalabraAprendida {
                hiragana = hiragana, romaji = romaji,
                traduccion = traduccion, idFuente = "objeto_" + idEvento }
        });
        EventosJuego.Emitir("palabra_aprendida", romaji);
    }

    void Mostrar(string texto, float segundos = 4f)
    {
        if (Mensaje_UI.I) Mensaje_UI.I.Mostrar(texto, segundos);
    }

    void MostrarConBoton(string texto)
    {
        if (Mensaje_UI.I) Mensaje_UI.I.MostrarConBoton(texto);
    }
}