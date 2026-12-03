using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Mensaje_UI : MonoBehaviour
{
    public static Mensaje_UI I;
    public GameObject caja;
    public TextMeshProUGUI texto;
    public Button botonCerrar;

    Coroutine actual;
    bool bloqueandoJugador;

    void Awake()
    {
        I = this;
        if (caja) caja.SetActive(false);
        if (botonCerrar)
        {
            botonCerrar.onClick.AddListener(Cerrar);
            botonCerrar.gameObject.SetActive(false);
        }
    }

    public void Mostrar(string mensaje, float segundos = 4f)
    {
        if (actual != null) StopCoroutine(actual);
        if (bloqueandoJugador)
        {
            if (Manager_Interaccion.I) Manager_Interaccion.I.LiberarJugador();
            bloqueandoJugador = false;
        }
        if (botonCerrar) botonCerrar.gameObject.SetActive(false);
        actual = StartCoroutine(Rutina(mensaje, segundos));
    }

    public void MostrarConBoton(string mensaje)
    {
        if (actual != null)
        {
            StopCoroutine(actual);
            actual = null;
        }

        if (!bloqueandoJugador)
        {
            if (Manager_Interaccion.I) Manager_Interaccion.I.BloquearJugador();
            bloqueandoJugador = true;
        }

        if (botonCerrar) botonCerrar.gameObject.SetActive(true);
        if (texto) texto.text = mensaje;
        if (caja) caja.SetActive(true);
    }

    public void Cerrar()
    {
        if (actual != null)
        {
            StopCoroutine(actual);
            actual = null;
        }

        if (bloqueandoJugador)
        {
            if (Manager_Interaccion.I) Manager_Interaccion.I.LiberarJugador();
            bloqueandoJugador = false;
        }

        if (botonCerrar) botonCerrar.gameObject.SetActive(false);
        if (caja) caja.SetActive(false);
    }

    IEnumerator Rutina(string mensaje, float segundos)
    {
        texto.text = mensaje;
        caja.SetActive(true);
        yield return new WaitForSeconds(segundos);
        caja.SetActive(false);
        actual = null;
    }
}
