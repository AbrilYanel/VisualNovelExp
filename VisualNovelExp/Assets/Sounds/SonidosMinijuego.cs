using UnityEngine;

public class Sonidos_Minijuego : MonoBehaviour
{
    static Sonidos_Minijuego I;

    [Header("Clips")]
    public AudioClip clipCorrecto;
    public AudioClip clipIncorrecto;

    [Header("Volumen")]
    [Range(0f, 1f)] public float volumen = 0.8f;

    AudioSource fuente;

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);   

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;       
    }

    void OnDestroy()
    {
        if (I == this) I = null;
    }

    public static void Correcto() { if (I != null) I.Reproducir(I.clipCorrecto); }
    public static void Incorrecto() { if (I != null) I.Reproducir(I.clipIncorrecto); }

    void Reproducir(AudioClip clip)
    {
        if (clip != null) fuente.PlayOneShot(clip, volumen);
    }
}