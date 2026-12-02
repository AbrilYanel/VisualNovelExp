using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class KanaCaracter
{
    public string kana;   
    public string romaji; 
}

[CreateAssetMenu(fileName = "KanaData", menuName = "Kanas/KanaData")]
public class KanaData : ScriptableObject
{
    [Header("Identificación")]
    public string id;          
    public string nombreFila; 

    [Header("Contenido")]
    public List<KanaCaracter> caracteres;

    [Header("Precio")]
    public int costo = 15;
}