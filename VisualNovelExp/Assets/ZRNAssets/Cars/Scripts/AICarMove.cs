using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class AICarMove : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] GameObject targetAICar;              
    [SerializeField] GameObject[] targetNavMeshObjects;   

    [Header("Movimiento")]
    [SerializeField] float velocidad = 5f;
    [SerializeField] float aceleracion = 4f;     
    [SerializeField] float frenada = 12f;       
    [SerializeField] float distanciaLlegada = 0.5f;
    [SerializeField] float aceleracionAgente = 60f; 

    [Header("Reaparición")]
    [SerializeField] float esperaInicial = 3f;
    [SerializeField] float esperaAlReaparecer = 1.5f;
    [SerializeField] bool ocultarModeloAlReaparecer = true;

    [Header("Semáforo")]
    [SerializeField] AudioSource semaforo;        
    [SerializeField] Transform lineaDeParada;     
    [Tooltip("Con NpcRecorrido (el NPC espera mientras suena) dejar DESMARCADO: el auto frena cuando NO suena")]
    [SerializeField] bool frenarCuandoSuena = false;
    [SerializeField] float distanciaFrenadoSemaforo = 10f;
    [SerializeField] float margenLinea = 0.5f;
    [Tooltip("Segundos extra de espera tras cambiar la señal, para que el NPC termine de cruzar")]
    [SerializeField] float retrasoArranque = 2f;

    [Header("Detección del jugador")]
    [SerializeField] Transform jugador;          
    [SerializeField] float distanciaDeteccion = 8f;
    [SerializeField] float anchoDeteccion = 3f;
    [SerializeField] float distanciaParadaJugador = 3f;
    [SerializeField] float esperaReanudar = 0.7f;

    [Header("Bocina")]
    [SerializeField] AudioSource bocina;          
    [SerializeField] AudioClip[] clipsBocina;
    [Tooltip("0 = suena una sola vez por detección")]
    [SerializeField] float intervaloBocina = 2.5f;

    NavMeshAgent agente;
    int destinoActual;
    bool circulando;
    float velocidadActual;
    bool detenidoAnim;

    float ultimaSenalParar = -999f;
    bool jugadorBloqueando;
    float ultimaVezJugador;
    float proximaBocina;

    void Start()
    {
        agente = GetComponent<NavMeshAgent>();
        agente.acceleration = aceleracionAgente;

        if (jugador == null)
        {
            var go = GameObject.FindGameObjectWithTag("Player");
            if (go) jugador = go.transform;
            else Debug.LogWarning("[AICarMove] No se encontró al jugador: no detectará su presencia", this);
        }

        InitAICar();
    }

    public void InitAICar()
    {
        StopAllCoroutines();
        StartCoroutine(Reaparecer(esperaInicial));
    }

    IEnumerator Reaparecer(float espera)
    {
        circulando = false;

        bool ocultar = ocultarModeloAlReaparecer && targetAICar != null && targetAICar != gameObject;
        if (ocultar) targetAICar.SetActive(false);

        if (agente.isOnNavMesh)
        {
            agente.ResetPath();
            agente.velocity = Vector3.zero;
        }

        yield return new WaitForSeconds(espera);

        var inicio = targetNavMeshObjects[0].transform;
        agente.Warp(inicio.position);
        transform.rotation = inicio.rotation;

        destinoActual = 1;
        velocidadActual = velocidad;
        agente.speed = velocidadActual;
        ultimaSenalParar = -999f;
        jugadorBloqueando = false;
        agente.SetDestination(targetNavMeshObjects[destinoActual].transform.position);

        if (ocultar) targetAICar.SetActive(true);
        detenidoAnim = false;
        ReproducirAnim("01_Run");
        circulando = true;
    }

    void Update()
    {
        if (!circulando) return;

        float objetivo = velocidad;
        objetivo = Mathf.Min(objetivo, VelocidadPorSemaforo());
        objetivo = Mathf.Min(objetivo, VelocidadPorJugador());

        float tasa = objetivo < velocidadActual ? frenada : aceleracion;
        velocidadActual = Mathf.MoveTowards(velocidadActual, objetivo, tasa * Time.deltaTime);
        agente.speed = velocidadActual;

        ActualizarAnimacion();
        AvanzarWaypoints();
    }

    float VelocidadPorSemaforo()
    {
        if (semaforo == null || lineaDeParada == null) return velocidad;

        bool debeParar = semaforo.isPlaying == frenarCuandoSuena;
        if (debeParar) ultimaSenalParar = Time.time;
        else if (Time.time - ultimaSenalParar > retrasoArranque) return velocidad;

        float adelante = DistanciaAdelante(lineaDeParada.position);
        if (adelante < -margenLinea) return velocidad;

        return FrenadoHasta(adelante - margenLinea, distanciaFrenadoSemaforo);
    }

    float VelocidadPorJugador()
    {
        if (JugadorAlFrente(out float distancia))
        {
            ultimaVezJugador = Time.time;

            if (!jugadorBloqueando)
            {
                jugadorBloqueando = true;
                Bocinar();
                proximaBocina = Time.time + intervaloBocina;
            }
            else if (intervaloBocina > 0f && Time.time >= proximaBocina)
            {
                Bocinar();
                proximaBocina = Time.time + intervaloBocina;
            }

            return FrenadoHasta(distancia - distanciaParadaJugador, distanciaDeteccion - distanciaParadaJugador);
        }

        if (jugadorBloqueando)
        {
            if (Time.time - ultimaVezJugador < esperaReanudar) return 0f;
            jugadorBloqueando = false;
        }
        return velocidad;
    }

    bool JugadorAlFrente(out float distancia)
    {
        distancia = 0f;
        if (jugador == null) return false;

        Vector3 v = jugador.position - transform.position;
        if (Mathf.Abs(v.y) > 3f) return false;  
        v.y = 0f;

        Vector3 f = transform.forward; f.y = 0f; f.Normalize();
        Vector3 r = transform.right; r.y = 0f; r.Normalize();

        float adelante = Vector3.Dot(v, f);
        float lateral = Vector3.Dot(v, r);

        if (adelante <= 0f || adelante > distanciaDeteccion) return false;
        if (Mathf.Abs(lateral) > anchoDeteccion * 0.5f) return false;

        distancia = adelante;
        return true;
    }

    void Bocinar()
    {
        if (bocina == null || clipsBocina == null || clipsBocina.Length == 0) return;
        var clip = clipsBocina[Random.Range(0, clipsBocina.Length)];
        if (clip) bocina.PlayOneShot(clip);
    }

    float FrenadoHasta(float distanciaLibre, float distanciaFrenado)
    {
        return velocidad * Mathf.Clamp01(distanciaLibre / Mathf.Max(0.1f, distanciaFrenado));
    }

    float DistanciaAdelante(Vector3 punto)
    {
        Vector3 v = punto - transform.position; v.y = 0f;
        Vector3 f = transform.forward; f.y = 0f; f.Normalize();
        return Vector3.Dot(v, f);
    }

    void AvanzarWaypoints()
    {
        if (agente.pathPending) return;
        if (agente.remainingDistance > distanciaLlegada) return;

        destinoActual++;
        if (destinoActual >= targetNavMeshObjects.Length)
            StartCoroutine(Reaparecer(esperaAlReaparecer));
        else
            agente.SetDestination(targetNavMeshObjects[destinoActual].transform.position);
    }

    void ActualizarAnimacion()
    {
        bool parado = velocidadActual < 0.05f;
        if (parado == detenidoAnim) return;
        detenidoAnim = parado;
        ReproducirAnim(parado ? "00_Stop" : "01_Run");
    }

    void ReproducirAnim(string nombre)
    {
        if (targetAICar == null) return;
        var anim = targetAICar.GetComponent<Animation>();
        if (anim != null && anim.GetClip(nombre) != null) anim.Play(nombre);
    }

    void OnDrawGizmosSelected()
    {
        if (lineaDeParada)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(lineaDeParada.position, 0.3f);
        }

        Gizmos.color = Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(0f, 1f, distanciaDeteccion * 0.5f),
                            new Vector3(anchoDeteccion, 2f, distanciaDeteccion));
    }
}