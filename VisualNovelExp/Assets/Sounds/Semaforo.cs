using UnityEngine;

public class Semaforo : MonoBehaviour
{
    [Header("Ciclo")]
    [SerializeField] float segundosRojo = 8f;
    [SerializeField] float segundosVerde = 10f;
    [SerializeField] bool empezarEnRojo = true;
   
    [SerializeField] float desfase = 0f;

    [Header("Sonido")]
  
    [SerializeField] AudioSource sonido;
    [SerializeField] AudioClip clip;
   
    [SerializeField] bool sonarEnRojo = true;
 
    [SerializeField] bool repetir = true;

    [Header("Luces")]
    [SerializeField] GameObject luzRoja;
    [SerializeField] GameObject luzVerde;

    public bool EsRojo { get; private set; }

    float restante;

    void Start()
    {
        EsRojo = empezarEnRojo;
        restante = Duracion();

        float ciclo = Mathf.Max(0.1f, segundosRojo) + Mathf.Max(0.1f, segundosVerde);
        if (desfase > 0f)
        {
            float d = desfase % ciclo;
            while (d >= restante)
            {
                d -= restante;
                EsRojo = !EsRojo;
                restante = Duracion();
            }
            restante -= d;
        }

        Aplicar();
    }

    void Update()
    {
        restante -= Time.deltaTime;
        if (restante > 0f) return;

        EsRojo = !EsRojo;
        restante = Duracion();
        Aplicar();
    }

    float Duracion()
    {
        return Mathf.Max(0.1f, EsRojo ? segundosRojo : segundosVerde);
    }

    void Aplicar()
    {
        if (luzRoja) luzRoja.SetActive(EsRojo);
        if (luzVerde) luzVerde.SetActive(!EsRojo);

        if (sonido == null) return;

        bool debeSonar = EsRojo == sonarEnRojo;
        if (debeSonar && clip != null)
        {
            sonido.clip = clip;
            sonido.loop = repetir;
            sonido.Play();
        }
        else
        {
            sonido.Stop();
        }
    }
}