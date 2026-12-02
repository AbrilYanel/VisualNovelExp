// Ubicación: Assets/Editor/PanoramaCapture.cs  (la carpeta DEBE llamarse "Editor")
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class PanoramaCapture
{
    const int FaceSize = 2048;                                   // 2048 -> panorama de 4096 x 2048
    const string OutputPath = "Assets/Skybox/CiudadPanorama.png";

    [MenuItem("Tools/Capturar panorama desde el objeto seleccionado")]
    static void Capture()
    {
        Transform point = Selection.activeTransform;
        if (point == null)
        {
            Debug.LogError("Selecciona en la escena un objeto vacío ubicado donde quieres sacar el panorama.");
            return;
        }

        // Cámara temporal en el punto elegido
        var camGO = new GameObject("TempPanoramaCamera");
        var cam = camGO.AddComponent<Camera>();
        cam.transform.SetPositionAndRotation(point.position, Quaternion.identity);
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 2000f;

        var cube = new RenderTexture(FaceSize, FaceSize, 24, RenderTextureFormat.ARGB32)
        {
            dimension = TextureDimension.Cube
        };
        var equirect = new RenderTexture(FaceSize * 2, FaceSize, 0, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(equirect.width, equirect.height, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;

        try
        {
            cam.RenderToCubemap(cube);        // renderiza las 6 caras
            cube.ConvertToEquirect(equirect); // las pasa a una sola imagen 2:1

            RenderTexture.active = equirect;
            tex.ReadPixels(new Rect(0, 0, equirect.width, equirect.height), 0, 0);
            tex.Apply();

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            File.WriteAllBytes(OutputPath, tex.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(camGO);
            Object.DestroyImmediate(tex);
            cube.Release();
            equirect.Release();
            Object.DestroyImmediate(cube);
            Object.DestroyImmediate(equirect);
        }

        AssetDatabase.Refresh();
        Debug.Log("Panorama guardado en " + OutputPath);
    }
}