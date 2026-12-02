using UnityEngine;
using System.Collections.Generic;


[CreateAssetMenu(fileName = "DialogueNode", menuName = "Dialogue/Node")]
public class Nodo_Dialogo : ScriptableObject
{
    public string speakerName;
    [Header("Retratos")]
    [Tooltip("Opcional: reemplaza el retrato del NPC solo en este nodo (para expresiones)")]
    public Sprite retratoNPC;
    [Tooltip("Marcado: habla el jugador")]
    public bool hablaJugador;
    [TextArea] public string sentence;

    public bool hasChoices;
    public string option1Text;
    public string option2Text;
    public Nodo_Dialogo option1Next;
    public Nodo_Dialogo option2Next;

    public bool startsMinigame;
    public bool endsDialogue;
    public Nodo_Dialogo nextNode;

    public enum TipoMinijuego
    {
      
        Minijuego1,   //  Emparejar
        Minijuego2,   //  FillBlank / WordOrder
        VerdaderoFalso,   // NPC1 
        Memorama,         // NPC2 
        Emparejar,        // NPC3 
        FillBlank,        // NPC4 
        KanaRush,         // NPC5
        EscrituraInversa, // NPC6 
        WordOrder,        // NPC7 
        QuizCortesia,     // NPC8 
        Entrevista        // NPC9
    }
    public TipoMinijuego tipoMinijuego;

    [Header("Ficha que se muestra antes del minijuego")]
    public List<PalabraAprendida> vocabulario = new List<PalabraAprendida>();

    public bool reintentarMinijuego;

    // Eventos misión
    public bool daCamara;
    public bool entregaEntrevista;
    public bool daPermiso;
}
