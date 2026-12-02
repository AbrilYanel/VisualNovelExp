using UnityEngine;

public enum TipoEspera
{
    Segundos,            // espera un tiempo fijo
    SemaforoPorSonido    // espera según si un AudioSource está sonando
}

[System.Serializable]
public class PuntoEspera
{
    public int indicePunto = 1;

    public TipoEspera tipo = TipoEspera.SemaforoPorSonido;

    public float segundos = 3f;

    public AudioSource semaforo;

    public bool esperarMientrasSuena = true;
}

public class NpcRecorrido : MonoBehaviour
{
    enum Estado { Caminando, Esperando, Oculto }

    [Header("Ruta")]
    [SerializeField] Transform rutaRaiz;

    [Header("Movimiento")]
    [SerializeField] float velocidad = 1.4f;        
    [SerializeField] float velocidadGiro = 360f;    
    [SerializeField] float distanciaLlegada = 0.1f;

    [Header("Esperas")]
    [SerializeField] PuntoEspera[] esperas;
    [SerializeField] bool mirarSiguientePunto = true;
    [SerializeField] float esperaMaxima = 0f;

    [Header("Animator (opcional)")]
    [SerializeField] string parametroCaminando = "Caminando";

    [Header("Reaparición")]
    [SerializeField] float esperaOculto = 2f;

    Vector3[] puntos;
    Renderer[] renderers;
    Collider col;
    Animator anim;
    bool usaAnimator;
    int hashCaminando;
    Transform tr;

    Estado estado;
    int destino;
    float temporizador;
    PuntoEspera esperaActual;

    void Awake()
    {
        tr = transform;
        col = GetComponent<Collider>();
        renderers = GetComponentsInChildren<Renderer>(true);

        anim = GetComponentInChildren<Animator>();
        usaAnimator = anim != null && !string.IsNullOrEmpty(parametroCaminando);
        if (usaAnimator) hashCaminando = Animator.StringToHash(parametroCaminando);

        int n = rutaRaiz != null ? rutaRaiz.childCount : 0;
        if (n < 2)
        {
            Debug.LogError("[NpcRecorrido] La ruta necesita al menos 2 puntos", this);
            enabled = false;
            return;
        }

        puntos = new Vector3[n];
        for (int i = 0; i < n; i++) puntos[i] = rutaRaiz.GetChild(i).position;

        Reiniciar();
        estado = Estado.Caminando;
        Caminar(true);
    }

    void Update()
    {
        switch (estado)
        {
            case Estado.Caminando: ActualizarCamino(); break;
            case Estado.Esperando: ActualizarEspera(); break;
            case Estado.Oculto: ActualizarOculto(); break;
        }
    }


    void ActualizarCamino()
    {
        Vector3 objetivo = puntos[destino];
        tr.position = Vector3.MoveTowards(tr.position, objetivo, velocidad * Time.deltaTime);
        Girar(objetivo);

        if ((objetivo - tr.position).sqrMagnitude <= distanciaLlegada * distanciaLlegada)
            AlLlegar();
    }

    void AlLlegar()
    {
        PuntoEspera espera = BuscarEspera(destino);
        if (espera != null && DebeEsperar(espera))
        {
            esperaActual = espera;
            temporizador = espera.tipo == TipoEspera.Segundos ? espera.segundos : esperaMaxima;
            estado = Estado.Esperando;
            Caminar(false);   // idle
            return;
        }

        Avanzar();
    }

    void Avanzar()
    {
        destino++;
        if (destino >= puntos.Length) Terminar();
    }


    bool DebeEsperar(PuntoEspera e)
    {
        if (e.tipo == TipoEspera.Segundos) return e.segundos > 0f;
        if (e.semaforo == null) return false;                    // sin semáforo asignado: no espera
        return e.semaforo.isPlaying == e.esperarMientrasSuena;   // si ya está en verde, pasa sin detenerse
    }

    void ActualizarEspera()
    {
        if (mirarSiguientePunto && destino + 1 < puntos.Length)
            Girar(puntos[destino + 1]);

        bool terminada;
        if (esperaActual.tipo == TipoEspera.Segundos)
        {
            temporizador -= Time.deltaTime;
            terminada = temporizador <= 0f;
        }
        else
        {
            bool sigueEnRojo = esperaActual.semaforo != null
                            && esperaActual.semaforo.isPlaying == esperaActual.esperarMientrasSuena;

            if (esperaMaxima > 0f)
            {
                temporizador -= Time.deltaTime;
                if (temporizador <= 0f) sigueEnRojo = false;
            }
            terminada = !sigueEnRojo;
        }

        if (terminada)
        {
            esperaActual = null;
            estado = Estado.Caminando;
            Caminar(true);
            Avanzar();
        }
    }

    PuntoEspera BuscarEspera(int indice)
    {
        if (esperas == null) return null;
        for (int i = 0; i < esperas.Length; i++)
            if (esperas[i].indicePunto == indice) return esperas[i];
        return null;
    }


    void Terminar()
    {
        if (esperaOculto > 0f)
        {
            estado = Estado.Oculto;
            temporizador = esperaOculto;
            Visible(false);
        }
        else
        {
            Reiniciar();
        }
    }

    void ActualizarOculto()
    {
        temporizador -= Time.deltaTime;
        if (temporizador > 0f) return;

        Reiniciar();
        estado = Estado.Caminando;
        Caminar(true);
        Visible(true);
    }

    void Reiniciar()
    {
        tr.position = puntos[0];
        destino = 1;

        Vector3 dir = puntos[1] - puntos[0];
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f) tr.rotation = Quaternion.LookRotation(dir);
    }


    void Girar(Vector3 objetivo)
    {
        Vector3 dir = objetivo - tr.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;

        tr.rotation = Quaternion.RotateTowards(tr.rotation, Quaternion.LookRotation(dir), velocidadGiro * Time.deltaTime);
    }

    void Caminar(bool caminando)
    {
        if (usaAnimator) anim.SetBool(hashCaminando, caminando);
    }

    void Visible(bool v)
    {
        for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = v;
        if (col != null) col.enabled = v;
    }

    void OnDrawGizmosSelected()
    {
        if (rutaRaiz == null) return;

        for (int i = 0; i < rutaRaiz.childCount; i++)
        {
            Vector3 a = rutaRaiz.GetChild(i).position;
            Gizmos.color = BuscarEspera(i) != null ? Color.yellow : Color.cyan;
            Gizmos.DrawSphere(a, 0.15f);

            if (i + 1 < rutaRaiz.childCount)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(a, rutaRaiz.GetChild(i + 1).position);
            }
        }
    }
}