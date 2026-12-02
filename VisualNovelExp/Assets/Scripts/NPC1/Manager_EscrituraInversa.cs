using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Serialization;

public class Manager_EscrituraInversa : MonoBehaviour
{
    [Header("Refs")]
    public Manager_Interaccion interaccionManager;
    public KanaInventario kanaInventario;

    [Header("UI")]
    public TextMeshProUGUI textoRomaji; 

    public TMP_InputField inputKana; 

    public TextMeshProUGUI textoPista;
    public TextMeshProUGUI textoProgreso;
    public TextMeshProUGUI textoFeedback;
    public Button botonConfirmar;
    public Button botonPista;

    [Header("UI opcional")]
    public TextMeshProUGUI textoSubtitulo; 
    public TextMeshProUGUI textoPlaceholderInput; 

    [Header("Datos")]
    public List<ItemEscritura> items;

    public List<KanaData> filasPermitidas;

    [Header("Reglas")]
    public int rondas = 8;
    public int aciertosNecesarios = 5;

    [FormerlySerializedAs("aceptarRomajiComoFallback")]
    public bool aceptarKanaComoFallback = true;

    int indice = 0;
    int aciertos = 0;
    List<ItemEscritura> mazo;
    ItemEscritura actual;
    int pistasUsadas = 0;
    bool esperando;

    public Manager_Journal managerJournal;

    [System.Serializable]
    public class ItemEscritura
    {
        public string kanaCorrecto; // は
        public string romaji;       // ha
        public string idFilaKana = "fila_ha";
        public string pista = "ha – fila HA";
    }

    void Awake()
    {
        if (botonConfirmar) botonConfirmar.onClick.AddListener(Confirmar);
        if (botonPista) botonPista.onClick.AddListener(DarPista);
        if (inputKana) inputKana.onSubmit.AddListener((s) => Confirmar());
    }

    public void Iniciar()
    {
        // autogenerar si no hay items manuales
        if ((items == null || items.Count == 0) && filasPermitidas != null)
        {
            items = new List<ItemEscritura>();
            foreach (var fila in filasPermitidas)
            {
                if (fila == null) continue;
                foreach (var c in fila.caracteres)
                {
                    items.Add(new ItemEscritura
                    {
                        kanaCorrecto = c.kana,
                        romaji = c.romaji,
                        idFilaKana = fila.id,
                        pista = $"{c.romaji} – {fila.nombreFila}"
                    });
                }
            }
        }

        if (items == null || items.Count == 0)
        {
            Debug.LogError("[EscrituraInversa] sin items");
            interaccionManager.OnMinigameFinished(false);
            return;
        }

        // filtrar solo desbloqueados si hay inventario
        mazo = new List<ItemEscritura>(items);
        if (kanaInventario != null)
            mazo.RemoveAll(it => !string.IsNullOrEmpty(it.idFilaKana) && !kanaInventario.EstaDesbloqueado(it.idFilaKana));

        if (mazo.Count == 0) mazo = new List<ItemEscritura>(items); // fallback test

        Shuffle(mazo);
        if (mazo.Count > rondas) mazo = mazo.GetRange(0, rondas);

        indice = 0;
        esperando = false;
        aciertos = 0;
        pistasUsadas = 0;
        Siguiente();
    }

    void Siguiente()
    {
        esperando = false;
        if (indice >= mazo.Count || indice >= rondas)
        {
            Terminar();
            return;
        }
        actual = mazo[indice];

        if (textoRomaji)
        {
            textoRomaji.text = actual.kanaCorrecto;
            textoRomaji.fontSize = 96; 
        }

       
        if (textoSubtitulo) textoSubtitulo.text = "Escribi el romaji y presiona Enter";

        if (textoProgreso) textoProgreso.text = $"{indice + 1} / {Mathf.Min(rondas, mazo.Count)}   ✓ {aciertos}";
        if (textoPista) textoPista.text = "";
        if (textoFeedback) textoFeedback.text = "";

        if (inputKana)
        {
            inputKana.text = "";
            
            var ph = inputKana.placeholder as TextMeshProUGUI;
            if (ph) ph.text = "escribí en romaji...";
            if (textoPlaceholderInput) textoPlaceholderInput.text = "romaji...";
            inputKana.ActivateInputField();
            inputKana.Select();
        }
    }

    void DarPista()
    {
        pistasUsadas++;
        if (textoPista)
        {
           
            string rom = actual.romaji;
            string pistaMostrar = pistasUsadas == 1 ? $"{rom[0]}___" :
                                  pistasUsadas == 2 && rom.Length > 1 ? $"{rom.Substring(0, Mathf.Min(2, rom.Length))}___" :
                                  rom; 
            textoPista.text = $"💡 {pistaMostrar}  ·  {actual.idFilaKana}";
        }
    }

    public void Confirmar()
    {
        if (actual == null || esperando) return;
        string respuesta = inputKana ? inputKana.text.Trim().ToLower() : "";
       
        respuesta = respuesta.Replace(" ", "").Replace("-", "");

        if (string.IsNullOrEmpty(respuesta))
        {
            if (textoFeedback) { textoFeedback.color = Color.yellow; textoFeedback.text = "Escribi el romaji y presiona Enter"; }
            if (inputKana) { inputKana.ActivateInputField(); }
            return;
        }

        
        bool ok = respuesta == actual.romaji.ToLower();

        if (!ok && aceptarKanaComoFallback)
            ok = respuesta == actual.kanaCorrecto;

        if (!ok)
            ok = EsVarianteAceptable(respuesta, actual.romaji.ToLower());

        if (textoFeedback)
        {
            textoFeedback.color = ok ? new Color(0.2f, 0.8f, 0.2f) : new Color(0.9f, 0.2f, 0.2f);
            textoFeedback.text = ok ? "Correcto!" : $"Era: {actual.romaji}  ({actual.kanaCorrecto})";
        }

        if (ok)
        {
            Sonidos_Minijuego.Correcto();
            aciertos++;
            if (managerJournal) managerJournal.RegistrarLetra(actual.kanaCorrecto, actual.romaji);
        }
        else
        {
            Sonidos_Minijuego.Incorrecto();
        }
        indice++;
        esperando = true;
        Invoke(nameof(Siguiente), ok ? 0.9f : 1.4f);
    }

    bool EsVarianteAceptable(string input, string correcto)
    {
        var mapa = new Dictionary<string, string[]>
        {
            {"shi", new[]{"si","shi","ci"}},
            {"chi", new[]{"ti","chi"}},
            {"tsu", new[]{"tu","tsu"}},
            {"fu", new[]{"hu","fu"}},
            {"ji", new[]{"zi","ji","dji"}},
            {"sha", new[]{"sya","sha"}},
            {"shu", new[]{"syu","shu"}},
            {"sho", new[]{"syo","sho"}},
            {"cha", new[]{"tya","cha"}},
            {"chu", new[]{"tyu","chu"}},
            {"cho", new[]{"tyo","cho"}},
            {"ja", new[]{"zya","ja"}},
            {"ju", new[]{"zyu","ju"}},
            {"jo", new[]{"zyo","jo"}},
        };
        if (mapa.ContainsKey(correcto))
            return System.Array.Exists(mapa[correcto], v => v == input);
        // búsqueda inversa
        foreach (var kv in mapa)
            if (System.Array.Exists(kv.Value, v => v == correcto) && System.Array.Exists(kv.Value, v => v == input))
                return true;
        return false;
    }

    void Terminar()
    {
        int requeridos = aciertosNecesarios + (pistasUsadas > 3 ? 1 : 0);
        bool exito = aciertos >= requeridos;
        Debug.Log($"[EscrituraInversa] Fin: {aciertos}/{rondas}  pistas:{pistasUsadas}  exito:{exito}");
        interaccionManager.OnMinigameFinished(exito);
    }

    void Shuffle<T>(List<T> l) { for (int i = l.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (l[i], l[j]) = (l[j], l[i]); } }

    // test rápido desde inspector
    [ContextMenu("Test Iniciar")]
    void TestIniciar() => Iniciar();

    public void Detener() { CancelInvoke(); StopAllCoroutines(); }
}
