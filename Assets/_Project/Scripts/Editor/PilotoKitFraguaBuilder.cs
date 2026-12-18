using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Montaje piloto del kit Fragua (chat 02): escena de prueba con kf-01/kf-08/kf-10/kf-17,
// material URP con el atlas pintado y captura 1920x840. No toca las escenas del juego.
public static class PilotoKitFraguaBuilder
{
    const string ArtDir = "Assets/_Project/Art/KitFraguaPiloto";
    const string ScenePath = "Assets/_Project/Scenes/PilotoKitFragua.unity";

    public static void Build()
    {
        AssetDatabase.Refresh();
        SetImporter(ArtDir + "/Texturas/atlas-normal.png", TextureImporterType.NormalMap, false);
        SetImporter(ArtDir + "/Texturas/atlas-roughness.png", TextureImporterType.Default, false);
        SetImporter(ArtDir + "/Texturas/atlas-height.png", TextureImporterType.Default, false);

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mat = new Material(shader) { name = "KitFraguaAtlas" };
        mat.SetTexture("_BaseMap", Load<Texture2D>(ArtDir + "/Texturas/atlas-color.png"));
        mat.SetTexture("_BumpMap", Load<Texture2D>(ArtDir + "/Texturas/atlas-normal.png"));
        mat.EnableKeyword("_NORMALMAP");
        mat.SetFloat("_Smoothness", 0.28f);
        mat.SetFloat("_Metallic", 0.05f);
        mat.SetColor("_BaseColor", Color.white);
        string matPath = ArtDir + "/KitFraguaAtlas.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(matPath) != null)
            AssetDatabase.DeleteAsset(matPath);
        AssetDatabase.CreateAsset(mat, matPath);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var losa = Load<GameObject>(ArtDir + "/Modelos/KF01_LosaBase.fbx");
        var pared = Load<GameObject>(ArtDir + "/Modelos/KF08_ParedAlta.fbx");
        var esquina = Load<GameObject>(ArtDir + "/Modelos/KF10_EsquinaInterior.fbx");
        var marco = Load<GameObject>(ArtDir + "/Modelos/KF17_MarcoPuerta.fbx");

        for (int ix = -2; ix <= 2; ix++)
            for (int iz = -1; iz <= 1; iz++)
                Place(losa, mat, new Vector3(ix * 2, 0, iz * 2), 90f * ((ix * 3 + iz * 7) % 4));
        // El FBX llega con el norte de Blender hacia -Z de Unity: girar 180
        // deja el frente de la pared mirando a la cámara (sur).
        Place(pared, mat, new Vector3(-4, 0, 2), 180f);
        Place(pared, mat, new Vector3(-2, 0, 2), 180f);
        Place(marco, mat, new Vector3(0, 0, 2), 180f);
        Place(pared, mat, new Vector3(2, 0, 2), 180f);
        Place(esquina, mat, new Vector3(4, 0, 2), 180f);
        Place(pared, mat, new Vector3(-4, 0, 0), 90f);

        var sunGo = new GameObject("SolCalido");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.84f, 0.64f);
        sun.intensity = 2.3f;
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(52f, -38f, 0f);

        var brasaGo = new GameObject("BrasaFrente");
        var brasa = brasaGo.AddComponent<Light>();
        brasa.type = LightType.Point;
        brasa.color = new Color(1f, 0.45f, 0.16f);
        brasa.intensity = 24f;
        brasa.range = 11f;
        brasaGo.transform.position = new Vector3(0, 1.1f, -3.4f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.34f, 0.38f, 0.5f);
        RenderSettings.skybox = null;
        RenderSettings.fog = false;

        var camGo = new GameObject("CamaraPiloto");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 4.7f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 80f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.055f, 0.08f);
        camGo.transform.position = new Vector3(-10.5f, 10f, -12.5f);
        camGo.transform.LookAt(new Vector3(0.2f, 0.8f, 0.6f));

        EditorSceneManager.SaveScene(scene, ScenePath);

        var rt = new RenderTexture(1920, 840, 24);
        cam.targetTexture = rt;
        cam.aspect = 1920f / 840f;
        cam.Render();
        RenderTexture.active = rt;
        var shot = new Texture2D(1920, 840, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, 1920, 840), 0, 0);
        shot.Apply();
        string outPath = Path.Combine(Directory.GetCurrentDirectory(),
            "Screenshots", "piloto-kit-fragua-unity.png");
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        File.WriteAllBytes(outPath, shot.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        Debug.Log("PILOTO_KIT_OK captura=" + outPath);
        EditorApplication.Exit(0);
    }

    static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) Debug.LogError("PILOTO_KIT_FALTA " + path);
        return asset;
    }

    static void SetImporter(string path, TextureImporterType type, bool srgb)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = type;
        imp.sRGBTexture = srgb;
        imp.SaveAndReimport();
    }

    static void Place(GameObject prefab, Material mat, Vector3 pos, float rotY)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.sharedMaterial = mat;
    }
}
