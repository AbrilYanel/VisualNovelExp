using System.Collections;
using UnityEngine;

public class Fuegos_Artificiales : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Los fuegos aparecen frente a esta cámara (Manager_Final la asigna sola)")]
    public Transform camara;
    [Tooltip("Opcional. Vacío = se crea un material simple con una textura circular suave")]
    public Material materialParticulas;

    [Header("Ritmo")]
    public float intervaloMin = 0.35f;
    public float intervaloMax = 1.2f;

    [Header("Posición (relativa a la cámara)")]
    public float distanciaMin = 70f;
    public float distanciaMax = 120f;
    [Tooltip("Cuánto se alejan hacia los costados de donde mira la cámara (grados)")]
    public float anguloHorizontal = 40f;
    [Tooltip("Altura sobre el horizonte, en grados")]
    public float elevacionMin = 12f;
    public float elevacionMax = 40f;

    [Header("Cohete")]
    public float alturaAscenso = 40f;
    public float duracionAscenso = 0.9f;

    [Header("Explosión")]
    public int particulasMin = 80;
    public int particulasMax = 140;
    public float velocidad = 22f;
    public float tamano = 2f;
    public float duracion = 2f;
    public float gravedad = 0.25f;
    [Tooltip("Cuánto frenan las chispas después de explotar")]
    public float frenado = 1.8f;
    public Color[] colores =
    {
        new Color(1f, 0.35f, 0.3f),
        new Color(1f, 0.8f, 0.25f),
        new Color(0.4f, 0.8f, 1f),
        new Color(0.6f, 1f, 0.5f),
        new Color(0.9f, 0.5f, 1f),
        Color.white
    };

    [Header("Sonido (opcional)")]
    public AudioSource audioSource;
    public AudioClip[] sonidosExplosion;
    public bool esperarFinDelSonido = true;
    [Tooltip("Qué parte del sonido anterior hay que esperar antes de permitir otro. 1 = completo, 0.5 = la mitad")]
    [Range(0f, 1f)] public float porcentajeAEsperar = 1f;

    Coroutine bucle;
    Material materialAuto;
    float proximoSonido;

    public void Iniciar()
    {
        if (bucle != null) return;
        if (camara == null)
        {
            Debug.LogWarning("[Fuegos_Artificiales] Falta asignar la cámara", this);
            return;
        }
        proximoSonido = 0f;
        bucle = StartCoroutine(Bucle());
    }

    public void Detener()
    {
        StopAllCoroutines();
        bucle = null;
        foreach (Transform hijo in transform) Destroy(hijo.gameObject);
    }

    IEnumerator Bucle()
    {
        while (true)
        {
            StartCoroutine(Lanzar());
            yield return new WaitForSeconds(Random.Range(intervaloMin, intervaloMax));
        }
    }

    IEnumerator Lanzar()
    {
        Vector3 destino = PosicionAleatoria();
        Vector3 origen = destino - Vector3.up * alturaAscenso;

        var cohete = new GameObject("Cohete");
        cohete.transform.SetParent(transform, true);
        cohete.transform.position = origen;
        var estela = CrearEstela(cohete);

        float t = 0f;
        while (t < duracionAscenso)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duracionAscenso);
            float suave = 1f - (1f - k) * (1f - k); // sube rápido y frena al llegar
            cohete.transform.position = Vector3.Lerp(origen, destino, suave);
            yield return null;
        }

        var emision = estela.emission;
        emision.enabled = false;
        Destroy(cohete, 1f); // deja que se apague la estela

        Explotar(destino);
    }

    Vector3 PosicionAleatoria()
    {
        float yaw = camara.eulerAngles.y + Random.Range(-anguloHorizontal, anguloHorizontal);
        float elevacion = Random.Range(elevacionMin, elevacionMax);
        Vector3 dir = Quaternion.Euler(-elevacion, yaw, 0f) * Vector3.forward;
        return camara.position + dir * Random.Range(distanciaMin, distanciaMax);
    }

    ParticleSystem CrearEstela(GameObject go)
    {
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = 0.5f;
        main.startSpeed = 0f;
        main.startSize = tamano * 0.45f;
        main.startColor = new Color(1f, 0.85f, 0.55f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emision = ps.emission;
        emision.rateOverTime = 90f;

        var forma = ps.shape;
        forma.enabled = false;

        var color = ps.colorOverLifetime;
        color.enabled = true;
        color.color = DegradadoDesvanecer();

        var tam = ps.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = MaterialFuegos();

        ps.Play();
        return ps;
    }

    void Explotar(Vector3 pos)
    {
        Color c1 = colores[Random.Range(0, colores.Length)];
        Color c2 = Random.value < 0.5f ? c1 : colores[Random.Range(0, colores.Length)];

        var go = new GameObject("Explosion");
        go.transform.SetParent(transform, true);
        go.transform.position = pos;

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        int cantidad = Random.Range(particulasMin, particulasMax + 1);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(duracion * 0.7f, duracion * 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidad * 0.35f, velocidad);
        main.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.6f, tamano);
        main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
        main.gravityModifier = gravedad;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = cantidad + 20;

        var emision = ps.emission;
        emision.rateOverTime = 0f;
        emision.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)cantidad) });

        var forma = ps.shape;
        forma.enabled = true;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.2f;

        var limite = ps.limitVelocityOverLifetime;
        limite.enabled = true;
        limite.limit = 1000f;
        limite.dampen = 0f;
        limite.drag = frenado;

        var color = ps.colorOverLifetime;
        color.enabled = true;
        color.color = DegradadoDesvanecer();

        var tam = ps.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = MaterialFuegos();
        rend.renderMode = ParticleSystemRenderMode.Billboard;

        ps.Play();
        Destroy(go, duracion * 1.3f + 1f);

        Sonar();
    }

    static Gradient DegradadoDesvanecer()
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    void Sonar()
    {
        if (audioSource == null || sonidosExplosion == null || sonidosExplosion.Length == 0) return;

        // Todavía suena la explosión anterior: esta explota en silencio
        if (esperarFinDelSonido && Time.time < proximoSonido) return;

        var clip = sonidosExplosion[Random.Range(0, sonidosExplosion.Length)];
        if (clip == null) return;

        float pitch = Random.Range(0.9f, 1.1f);
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip, Random.Range(0.6f, 1f));

        // El pitch alarga o acorta la duración real del sonido
        proximoSonido = Time.time + (clip.length / pitch) * porcentajeAEsperar;
    }

    Material MaterialFuegos()
    {
        if (materialParticulas != null) return materialParticulas;
        if (materialAuto != null) return materialAuto;

        var shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogError("[Fuegos_Artificiales] No se encontró el shader Sprites/Default: asigna un Material Particulas", this);
            return null;
        }

        materialAuto = new Material(shader);
        materialAuto.mainTexture = CrearTexturaCirculo(64);
        return materialAuto;
    }

    static Texture2D CrearTexturaCirculo(int tam)
    {
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float centro = (tam - 1) * 0.5f;
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float dx = x - centro;
                float dy = y - centro;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / centro;
                float a = Mathf.Clamp01(1f - d);
                a *= a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }
}