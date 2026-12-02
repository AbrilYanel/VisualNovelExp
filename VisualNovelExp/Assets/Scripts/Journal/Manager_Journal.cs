using System.Collections.Generic;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Manager_Journal : MonoBehaviour
{
    [Header("Data")]
    public JournalData journalData;

    [Header("UI")]
    public GameObject journalPanel;
    public Transform contenedor;        
    public GameObject entradaPrefab;
    public TextMeshProUGUI textoVacio; 
    public Animator animator;
    private bool estaAbierto = false;

    [Header("Buscador y categorías")]
    public TMP_InputField campoBusqueda;
    public Button botonTodo;
    public Button botonVocabulario;
    public Button botonLetras;
    public Color colorBotonActivo = Color.white;
    public Color colorBotonInactivo = new Color(1f, 1f, 1f, 0.5f);

    private CategoriaPalabra? filtroCategoria = null;   
    private string textoBusqueda = "";                  

    [Header("Animación")]
    [Tooltip("Tiempo mínimo entre abrir y cerrar, para ignorar pulsaciones muy rápidas")]
    public float tiempoEntreToggles = 0.3f;
    private float proximoToggle;
    private Coroutine corrutinaCierre;
    public GameObject icono;

    // Úsalo en los scripts del jugador para ignorar WASD, E, etc. mientras se escribe
    public bool EscribiendoEnBuscador => campoBusqueda != null && campoBusqueda.isFocused;

    void Start()
    {
        journalPanel.SetActive(false);
        if (Partida.vistos.Add("journal_limpio")) journalData.LimpiarTodo();

        if (campoBusqueda) campoBusqueda.onValueChanged.AddListener(AlCambiarBusqueda);
        if (botonTodo) botonTodo.onClick.AddListener(() => CambiarCategoria(null));
        if (botonVocabulario) botonVocabulario.onClick.AddListener(() => CambiarCategoria(CategoriaPalabra.Vocabulario));
        if (botonLetras) botonLetras.onClick.AddListener(() => CambiarCategoria(CategoriaPalabra.LetrasNumeros));
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Tab)) return;
        if (Time.unscaledTime < proximoToggle) return;
        proximoToggle = Time.unscaledTime + tiempoEntreToggles;

        if (estaAbierto) CerrarJournal();
        else AbrirJournal();
    }

    public void AbrirJournal()
    {
        if (corrutinaCierre != null) { StopCoroutine(corrutinaCierre); corrutinaCierre = null; }

        EventosJuego.Emitir("journal");
        estaAbierto = true;
        journalPanel.SetActive(true);
        icono.SetActive(false);
        if (animator)
        {
            animator.ResetTrigger("Close");
            animator.SetTrigger("Open");
        }

        filtroCategoria = null;
        textoBusqueda = "";
        if (campoBusqueda) campoBusqueda.SetTextWithoutNotify("");
        ActualizarBotones();
        RefrescarLista();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CerrarJournal()
    {
        estaAbierto = false;
        if (campoBusqueda) campoBusqueda.DeactivateInputField();
        icono.SetActive(true);


        if (animator)
        {
            animator.ResetTrigger("Open");
            animator.SetTrigger("Close");
        }

        if (!EstadoUI.Bloqueada)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (corrutinaCierre != null) StopCoroutine(corrutinaCierre);
        corrutinaCierre = StartCoroutine(DesactivarTrasAnimacion());
    }

    IEnumerator DesactivarTrasAnimacion()
    {
        if (animator == null)
        {
            journalPanel.SetActive(false);
            corrutinaCierre = null;
            yield break;
        }

        yield return null;

        float t = 0f;
        while (!animator.GetCurrentAnimatorStateInfo(0).IsName("Close") && t < 1f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        while (animator.GetCurrentAnimatorStateInfo(0).IsName("Close") &&
               animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            yield return null;

        if (!estaAbierto) journalPanel.SetActive(false);   // solo si sigue cerrado
        corrutinaCierre = null;
    }


    void AlCambiarBusqueda(string texto)
    {
        textoBusqueda = Normalizar(texto);
        RefrescarLista();
    }

    void CambiarCategoria(CategoriaPalabra? categoria)
    {
        filtroCategoria = categoria;
        ActualizarBotones();
        RefrescarLista();
    }

    void ActualizarBotones()
    {
        Pintar(botonTodo, filtroCategoria == null);
        Pintar(botonVocabulario, filtroCategoria == CategoriaPalabra.Vocabulario);
        Pintar(botonLetras, filtroCategoria == CategoriaPalabra.LetrasNumeros);
    }

    void Pintar(Button boton, bool activo)
    {
        if (boton && boton.image)
            boton.image.color = activo ? colorBotonActivo : colorBotonInactivo;
    }

    bool CumpleFiltros(PalabraAprendida p)
    {
        if (filtroCategoria.HasValue && p.categoria != filtroCategoria.Value)
            return false;

        if (textoBusqueda.Length == 0)
            return true;

        return Normalizar(p.hiragana).Contains(textoBusqueda)
            || Normalizar(p.romaji).Contains(textoBusqueda)
            || Normalizar(p.traduccion).Contains(textoBusqueda);
    }

  
    static string Normalizar(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";

        s = s.ToLowerInvariant();
        var sb = new StringBuilder(s.Length);
        foreach (char c in s)
        {
            switch (c)
            {
                case 'á': case 'à': case 'ä': case 'â': case 'ā': sb.Append('a'); break;
                case 'é': case 'è': case 'ë': case 'ê': case 'ē': sb.Append('e'); break;
                case 'í': case 'ì': case 'ï': case 'î': case 'ī': sb.Append('i'); break;
                case 'ó': case 'ò': case 'ö': case 'ô': case 'ō': sb.Append('o'); break;
                case 'ú': case 'ù': case 'ü': case 'û': case 'ū': sb.Append('u'); break;
                case 'ñ': sb.Append('n'); break;
                default: sb.Append(c); break;
            }
        }
        return sb.ToString().Trim();
    }

  
    void RefrescarLista()
    {
      
        foreach (Transform t in contenedor)
            Destroy(t.gameObject);

     
        var lista = journalData.palabrasAprendidas;
        int mostradas = 0;

        for (int i = 0; i < lista.Count; i++)
        {
            PalabraAprendida palabra = lista[i];
            if (!CumpleFiltros(palabra)) continue;

            GameObject entrada = Instantiate(entradaPrefab, contenedor);
            EntradaJournal ej = entrada.GetComponent<EntradaJournal>();
            ej.Configurar(palabra.hiragana, palabra.romaji, palabra.traduccion);
            mostradas++;
        }

        if (mostradas == 0)
        {
            textoVacio.gameObject.SetActive(true);
            textoVacio.text = lista.Count == 0
                ? "Todavía no has aprendido ninguna palabra.\n¡Habla con los NPCs!"
                : "No se encontró ninguna palabra con ese filtro.";
        }
        else
        {
            textoVacio.gameObject.SetActive(false);
        }
    }

    public void RegistrarPalabras(List<PalabraAprendida> palabras)
    {
       
        for (int i = palabras.Count - 1; i >= 0; i--)
            journalData.AgregarPalabra(palabras[i]);
    }

    public void RegistrarLetra(string kana, string romaji, string detalle = "Hiragana")
    {
        journalData.AgregarPalabra(new PalabraAprendida
        {
            hiragana = kana,
            romaji = romaji,
            traduccion = detalle,
            idFuente = "kana_" + kana,
            categoria = CategoriaPalabra.LetrasNumeros
        });
    }
}