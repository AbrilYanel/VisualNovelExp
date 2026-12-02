using System.Collections.Generic;
using UnityEngine;

public enum CategoriaPalabra
{
    Vocabulario,     // valor por defecto
    LetrasNumeros
}

[System.Serializable]
public class PalabraAprendida
{
    public string hiragana;
    public string romaji;
    public string traduccion;
    public string idFuente; // "neko_minijuego", para no duplicar (debe ser único por palabra)
    public CategoriaPalabra categoria = CategoriaPalabra.Vocabulario;
}

[CreateAssetMenu(fileName = "JournalData", menuName = "Journal/JournalData")]
public class JournalData : ScriptableObject
{
    public List<PalabraAprendida> palabrasAprendidas = new List<PalabraAprendida>();

    public void AgregarPalabra(PalabraAprendida palabra)
    {
        if (palabrasAprendidas.Exists(p => p.idFuente == palabra.idFuente))
            return;

        palabrasAprendidas.Insert(0, palabra);
    }

    public void LimpiarTodo()
    {
        palabrasAprendidas.Clear();
    }
}