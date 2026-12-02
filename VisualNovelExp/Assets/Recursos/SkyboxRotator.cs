using UnityEngine;

public class SkyboxRotator : MonoBehaviour
{
    [SerializeField] float speed = 1.5f;   // grados por segundo

    Material skyInstance;
    float angle;

    void Start()
    {
        // Copia del material para no modificar el asset original
        skyInstance = new Material(RenderSettings.skybox);
        RenderSettings.skybox = skyInstance;
    }

    void Update()
    {
        // unscaledDeltaTime: sigue girando aunque el menú ponga Time.timeScale = 0
        angle = Mathf.Repeat(angle + speed * Time.unscaledDeltaTime, 360f);
        skyInstance.SetFloat("_Rotation", angle);
    }

    void OnDestroy()
    {
        if (skyInstance != null) Destroy(skyInstance);
    }
}