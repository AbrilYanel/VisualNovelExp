using System.Linq;
using UnityEngine;
using TMPro;

public class Manager_Objetivo : MonoBehaviour
{
    public TextMeshProUGUI textoObjetivo;
    public PlayerProgress playerProgress;
    public string textoSinObjetivos = "explora el barrio o descansa en casa";
    public string nombreDirector = "Director";
    public TextMeshProUGUI textoDia;

    [Header("Presentación")]
    [Tooltip("Palabra que se muestra arriba de la recomendación (antes decía 'Objetivo')")]
    public string titulo = "Sugerencia";

    [Header("Misión del festival")]
    [Tooltip("Se usa si no se encuentra al NPC entrevistado en la escena (en la ciudad se toma de Manager_Camara)")]
    public string nombreEntrevistado = "tu entrevistado";
    [Tooltip("NPC extra que no deben aparecer como sugerencia suelta. El Director y el entrevistado se excluyen solos")]
    public Interaccion_NPC[] excluirDeLaSugerencia;

    [Header("Final del juego")]
    public string textoFinalEnCiudad = "es de noche: vuelve a casa, el festival está por comenzar";
    public string textoFinalEnCasa = "sal de casa: ¡el festival está por comenzar!";

    Interaccion_NPC[] npcs;
    float proximaRevision;

    void Start()
    {
        npcs = FindObjectsOfType<Interaccion_NPC>()
            .Where(n => n.cuentaComoObjetivo && !EsDeLaMision(n))
            .OrderBy(n => n.orden)
            .ToArray();
    }

    bool EsDeLaMision(Interaccion_NPC n)
    {
        if (excluirDeLaSugerencia != null && System.Array.IndexOf(excluirDeLaSugerencia, n) >= 0) return true;

        return n.GetComponentInParent<NPC_Director>() != null
            || n.GetComponentInChildren<NPC_Director>() != null
            || n.GetComponentInParent<NPC_Entrevistado>() != null
            || n.GetComponentInChildren<NPC_Entrevistado>() != null;
    }

    void Update()
    {
        if (Time.time < proximaRevision) return;
        proximaRevision = Time.time + 0.5f;
        string prefijo = Manager_Dia.I ? $"Día {Manager_Dia.I.Dia} · {Manager_Dia.I.Franja}" : "";
        if (textoObjetivo) textoObjetivo.text = "<b>" + titulo + "</b>\n" + Calcular();
        if (textoDia) textoDia.text = prefijo;
    }

    string Calcular()
    {
        var tutorial = Manager_Tutorial.I;
        if (tutorial != null && !tutorial.Completo) return "Sigue las indicaciones de la casa";

        if (Manager_Final.PendienteDeMostrar(playerProgress))
            return Manager_Final.I != null ? textoFinalEnCiudad : textoFinalEnCasa;

        var dia = Manager_Dia.I;
        if (dia != null && dia.EsDeNoche) return "es de noche: vuelve a casa a dormir";

        var nec = Manager_Necesidades.I;
        if (nec != null)
        {
            float u = Manager_Necesidades.UMBRAL_BAJO;
            bool hayComida = playerProgress != null && playerProgress.comida > 0;
            if (nec.hambre < u) return hayComida ? "tienes hambre: come en casa" : "tienes hambre: compra comida en la tienda";
            if (nec.energia < u) return "tienes sueño: duerme en tu cama";
            if (nec.diversion < u) return "estás aburrido: usa la PC o compra una revista";
        }

        bool festivalPendiente = playerProgress != null && !playerProgress.festivalCompletado;

        if (festivalPendiente && dia != null && playerProgress.dia >= dia.diaDelFestival)
            return "¡es el festival! " + TextoMision();

        foreach (var n in npcs)
        {
            bool habilitado = playerProgress == null || playerProgress.PuedeInteractuar(n.nivelRequerido);
            if (!n.Completado && habilitado) return "habla con " + n.nombreVisible;
        }

        if (festivalPendiente) return TextoMision();
        return textoSinObjetivos;
    }

    string TextoMision()
    {
        if (playerProgress != null)
        {
            if (playerProgress.entrevistaCompletada) return "lleva la entrevista al " + nombreDirector;
            if (playerProgress.permisoObtenido) return "graba la entrevista con " + NombreEntrevistado() + " (presiona R)";
            if (playerProgress.tieneCamara) return "busca a " + NombreEntrevistado() + " para la entrevista";
        }
        return "prepara la entrevista del festival con el " + nombreDirector;
    }

    string NombreEntrevistado()
    {
        var cam = Manager_Camara.Instance;
        if (cam != null && cam.npcEntrevistado != null && !string.IsNullOrEmpty(cam.npcEntrevistado.nombreVisible))
            return cam.npcEntrevistado.nombreVisible;
        return nombreEntrevistado;
    }
}