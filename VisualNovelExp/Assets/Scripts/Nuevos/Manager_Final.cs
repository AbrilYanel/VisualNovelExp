using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class Manager_Final : MonoBehaviour
{
    public static Manager_Final I;

    static bool finalMostrado;

    [Header("Progreso")]
    public PlayerProgress playerProgress;

    [Header("Cámara del final")]
    [Tooltip("Cámara aparte, SIN tag MainCamera ni Audio Listener, con un componente Skybox (cubemap nocturno). Ponla lejos de la ciudad")]
    public Camera camaraFinal;
    [Tooltip("Grados por segundo")]
    public float velocidadPaneo = 6f;
    [Tooltip("Grados que mira hacia arriba (para ver el skyline abajo y el cielo arriba)")]
    public float inclinacionArriba = 15f;
    [Tooltip("Cuánto sube y baja la cámara suavemente, en grados. 0 = fija")]
    public float oscilacionVertical = 3f;
    public float rotacionInicial = 0f;
 
    public Material skyboxTarde;

    [Header("Fuegos artificiales y música")]
    public Fuegos_Artificiales fuegos;
    [Tooltip("Opcional: música que arranca con el paneo")]
    public AudioSource musicaFinal;
    [Tooltip("Segundos de paneo con fuegos antes de mostrar el mensaje")]
    public float segundosAntesDelMensaje = 20f;

    [Header("Fundido a negro (opcional)")]
    [Tooltip("CanvasGroup de una imagen negra a pantalla completa, con alpha 0")]
    public CanvasGroup fundidoNegro;
    public float duracionFundido = 1f;
    public float retrasoInicial = 0.8f;

    [Header("Mensaje final")]
    public GameObject panelFinal;
    public TextMeshProUGUI textoTitulo;
    public TextMeshProUGUI textoMensaje;
    public string titulo = "¡Felicitaciones!";
    [TextArea(3, 8)]
    public string mensaje = "Tu entrevista llegó a tiempo y el festival del barrio fue todo un éxito.\n\nGracias por jugar y por animarte a aprender japonés. ¡Esperamos que hayas disfrutado el paseo!\n\nありがとうございました (arigatō gozaimashita)";
    public Button botonMenu;
    public Button botonContinuar;
    [Tooltip("Nombre de la escena del menú principal (tiene que estar en Build Settings)")]
    public string escenaMenu = "MainMenu";

    [Header("HUD")]
    [Tooltip("Objetos que se apagan durante el final y se restauran al continuar (HUD, retrato, música de la ciudad...). " +
             "No pongas aquí objetos que contengan este script ni el panel final")]
    public GameObject[] ocultarDuranteElFinal;

    [Header("Audio")]
    public bool silenciarOtrosAudios = true;
    [Tooltip("AudioSources que NO se pausan aunque estén sonando")]
    public AudioSource[] audiosExcluidos;

    [Header("Detección automática")]
    [Tooltip("Cada cuántos segundos revisa si ya se cumplen las condiciones del final")]
    public float intervaloChequeo = 0.5f;

    bool paneando;
    float tiempoPaneo;
    bool enTransicion;
    bool[] estadoHUD;
    float tiempoChequeo;
    float tiempoSilencio;
    readonly List<AudioSource> audiosPausados = new List<AudioSource>();

    // Se muestra cuando: es el día del festival, la entrevista (entrega) está completada
    // y el festival está completado. Ya NO importa si es de noche o de día.
    public static bool PendienteDeMostrar(PlayerProgress progreso)
    {
        if (finalMostrado) return false;
        if (progreso == null) return false;
        if (!progreso.entrevistaCompletada || !progreso.festivalCompletado) return false;

        var dia = Manager_Dia.I;
        return dia != null && dia.Dia == dia.diaDelFestival;
    }

    void Awake()
    {
        I = this;
        if (camaraFinal) camaraFinal.gameObject.SetActive(false);
        if (panelFinal) panelFinal.SetActive(false);
        if (fundidoNegro) { fundidoNegro.alpha = 0f; fundidoNegro.blocksRaycasts = false; }
        if (fuegos && fuegos.camara == null && camaraFinal) fuegos.camara = camaraFinal.transform;
    }

    void OnDestroy() { if (I == this) I = null; }

    void Start()
    {
        if (playerProgress == null && Manager_Interaccion.I) playerProgress = Manager_Interaccion.I.playerProgress;

        // Partida nueva: el festival aún no está completado, así que se permite mostrar el final otra vez
        if (playerProgress != null && !playerProgress.festivalCompletado)
            finalMostrado = false;

        if (camaraFinal == null) Debug.LogError("[Manager_Final] Falta asignar Camara Final", this);
        if (panelFinal == null) Debug.LogError("[Manager_Final] Falta asignar Panel Final", this);

        if (botonMenu) botonMenu.onClick.AddListener(VolverAlMenu);
        if (botonContinuar) botonContinuar.onClick.AddListener(Continuar);

        IniciarSiCorresponde();
    }

    void Update()
    {
        // Revisa cada cierto tiempo si ya se cumplieron las condiciones
        // (así se activa solo en cuanto se completa la entrevista, sin recargar la escena)
        if (!finalMostrado && !paneando)
        {
            tiempoChequeo += Time.unscaledDeltaTime;
            if (tiempoChequeo >= intervaloChequeo)
            {
                tiempoChequeo = 0f;
                IniciarSiCorresponde();
            }
        }

        if (!paneando) return;
        tiempoPaneo += Time.deltaTime;
        AplicarPaneo();

        // Por si algún script vuelve a lanzar el ambiente durante el final
        tiempoSilencio += Time.unscaledDeltaTime;
        if (tiempoSilencio >= intervaloChequeo)
        {
            tiempoSilencio = 0f;
            SilenciarOtrosAudios();
        }
    }

    // También se puede llamar desde otro script: Manager_Final.I.IniciarSiCorresponde();
    public void IniciarSiCorresponde()
    {
        if (PendienteDeMostrar(playerProgress)) StartCoroutine(Secuencia());
    }

    void AplicarSkyboxTarde()
    {
        if (camaraFinal == null || skyboxTarde == null) return;

        // La cámara dibuja el cielo con su propio componente Skybox (si no lo tiene, se lo agrega)
        var sky = camaraFinal.GetComponent<Skybox>();
        if (sky == null) sky = camaraFinal.gameObject.AddComponent<Skybox>();
        sky.material = skyboxTarde;
        camaraFinal.clearFlags = CameraClearFlags.Skybox;
    }

    void AplicarPaneo()
    {
        if (camaraFinal == null) return;
        float yaw = rotacionInicial + tiempoPaneo * velocidadPaneo;
        float arriba = inclinacionArriba + Mathf.Sin(tiempoPaneo * 0.35f) * oscilacionVertical;
        camaraFinal.transform.rotation = Quaternion.Euler(-arriba, yaw, 0f);
    }

    IEnumerator Secuencia()
    {
        finalMostrado = true;
        enTransicion = true;

        yield return null;
        yield return new WaitForSeconds(retrasoInicial);

        EventosJuego.Emitir("final_inicio");

        var mi = Manager_Interaccion.I;
        if (mi) mi.BloquearJugador();
        Cursor.visible = false;

        if (fundidoNegro) yield return StartCoroutine(Fundido(0f, 1f));

        OcultarHUD();
        SilenciarOtrosAudios();
        tiempoSilencio = 0f;
        tiempoPaneo = 0f;
        AplicarSkyboxTarde();
        if (camaraFinal)
        {
            camaraFinal.gameObject.SetActive(true);
            AplicarPaneo();
        }
        paneando = true;
        if (musicaFinal) musicaFinal.Play();
        if (fuegos) fuegos.Iniciar();

        if (fundidoNegro) yield return StartCoroutine(Fundido(1f, 0f));

        yield return new WaitForSeconds(segundosAntesDelMensaje);
        MostrarMensaje();
    }

    void MostrarMensaje()
    {
        if (textoTitulo) textoTitulo.text = titulo;
        if (textoMensaje) textoMensaje.text = mensaje;
        if (panelFinal) panelFinal.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        enTransicion = false;
    }

    void Continuar()
    {
        if (!enTransicion) StartCoroutine(ContinuarJugando());
    }

    IEnumerator ContinuarJugando()
    {
        enTransicion = true;
        EventosJuego.Emitir("final_continuar");
        if (panelFinal) panelFinal.SetActive(false);
        Cursor.visible = false;

        if (fundidoNegro) yield return StartCoroutine(Fundido(0f, 1f));

        paneando = false;
        if (fuegos) fuegos.Detener();
        if (musicaFinal) musicaFinal.Stop();
        if (camaraFinal) camaraFinal.gameObject.SetActive(false);
        RestaurarHUD();
        ReanudarAudios();

        if (fundidoNegro) yield return StartCoroutine(Fundido(1f, 0f));

        var mi = Manager_Interaccion.I;
        if (mi) mi.LiberarJugador();
        enTransicion = false;
    }

    void VolverAlMenu()
    {
        if (enTransicion) return;
        enTransicion = true;
        EventosJuego.Emitir("final_menu");

        EstadoUI.Bloqueada = false;
        Partida.Iniciada = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(escenaMenu);
    }

    IEnumerator Fundido(float desde, float hasta)
    {
        if (fundidoNegro == null) yield break;

        float t = 0f;
        while (t < duracionFundido)
        {
            t += Time.deltaTime;
            fundidoNegro.alpha = Mathf.Lerp(desde, hasta, t / duracionFundido);
            yield return null;
        }
        fundidoNegro.alpha = hasta;
    }

    void SilenciarOtrosAudios()
    {
        if (!silenciarOtrosAudios) return;

#if UNITY_2022_2_OR_NEWER
        var todos = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
#else
        var todos = FindObjectsOfType<AudioSource>();
#endif
        foreach (var a in todos)
        {
            if (a == null || !a.isPlaying) continue;
            if (a == musicaFinal) continue;
            if (fuegos && a.transform.IsChildOf(fuegos.transform)) continue;
            if (audiosExcluidos != null && System.Array.IndexOf(audiosExcluidos, a) >= 0) continue;

            a.Pause();
            audiosPausados.Add(a);
        }
    }

    void ReanudarAudios()
    {
        foreach (var a in audiosPausados)
            if (a != null) a.UnPause();
        audiosPausados.Clear();
    }

    void OcultarHUD()
    {
        if (ocultarDuranteElFinal == null) return;
        estadoHUD = new bool[ocultarDuranteElFinal.Length];
        for (int i = 0; i < ocultarDuranteElFinal.Length; i++)
        {
            var go = ocultarDuranteElFinal[i];
            if (go == null) continue;
            estadoHUD[i] = go.activeSelf;
            go.SetActive(false);
        }
    }

    void RestaurarHUD()
    {
        if (ocultarDuranteElFinal == null || estadoHUD == null) return;
        for (int i = 0; i < ocultarDuranteElFinal.Length && i < estadoHUD.Length; i++)
        {
            var go = ocultarDuranteElFinal[i];
            if (go != null) go.SetActive(estadoHUD[i]);
        }
    }

    [ContextMenu("Forzar final")]
    void Forzar()
    {
        finalMostrado = false;
        StartCoroutine(Secuencia());
    }
}