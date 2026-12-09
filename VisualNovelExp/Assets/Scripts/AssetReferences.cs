using UnityEngine;

public class AssetReferences : MonoBehaviour
{
    public EntrevistaData entrevistaData;

    void Awake()
    {
        Manager_Entrevista manager = FindObjectOfType<Manager_Entrevista>();
        if (manager != null && manager.entrevistaData == null)
        {
            manager.entrevistaData = entrevistaData;

        }
    }
}