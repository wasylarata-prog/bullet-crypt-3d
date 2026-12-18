using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Sala completa del kit Fragua (chat 02, lote de 38 piezas): escena de prueba
// SalaKitFragua con la misma disposición del montaje de Blender, materiales
// atlas + emisivo y captura 1920x840. No toca las escenas del juego.
public static class SalaKitFraguaBuilder
{
    const string ArtDir = "Assets/_Project/Art/KitFragua";
    const string ScenePath = "Assets/_Project/Scenes/SalaKitFragua.unity";
    static Dictionary<string, GameObject> modelos;
    static Material matAtlas, matEmisivo;

    public static void Build()
    {
        AssetDatabase.Refresh();
        SetImporter(ArtDir + "/Texturas/atlas-normal.png", TextureImporterType.NormalMap, false);

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        matAtlas = CrearMaterial(shader, "KitFraguaAtlas", false);
        matEmisivo = CrearMaterial(shader, "KitFraguaEmisivo", true);

        modelos = new Dictionary<string, GameObject>();
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ArtDir + "/Modelos" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            modelos[Path.GetFileNameWithoutExtension(path)] =
                AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        Debug.Log("SALA_KIT_MODELOS " + modelos.Count);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        for (int ix = -4; ix <= 4; ix++)
            for (int iy = -3; iy <= 3; iy++)
            {
                float x = ix * 2, y = iy * 2;
                if (ix >= 2 && iy >= 1)
                    Poner((ix + iy) % 2 == 0 ? "KF02_DameroClara" : "KF03_DameroOscura", x, y, 0);
                else if ((ix == -3 && iy == 2) || (ix == 3 && iy == -2))
                    Poner("KF04_AgrietadaBrasa", x, y, 0);
                else Poner("KF01_LosaBase", x, y, 90f * ((ix * 7 + iy * 3) % 4));
            }
        Poner("KF10_EsquinaInterior", -8, 6, 0);
        Poner("KF08_ParedAlta", -6, 6, 0); Poner("KF29_HornoFragua", -4, 6, 0);
        Poner("KF08_ParedAlta", -2, 6, 0); Poner("KF16_MediaColumna", -2, 6, 0);
        Poner("KF35_ParedRota", 0, 6, 0); Poner("KF08_ParedAlta", 2, 6, 0);
        Poner("KF20_PuertaBoss", 5, 6, 0); Poner("KF08_ParedAlta", 8, 6, 0);
        Poner("KF28_FarolPared", -6, 6, 0); Poner("KF37_AntorchaPared", 2, 6, 0);
        Poner("KF33_CrisolColgante", -4, 4, 0);
        for (int iy = -2; iy <= 2; iy++)
        {
            float y = iy * 2;
            if (iy == 0)
            {
                Poner("KF17_MarcoPuerta", 8, y, -90);
                Poner("KF36_RejaHierro", -8, y, 90);
            }
            else
            {
                Poner("KF08_ParedAlta", 8, y, -90);
                Poner("KF08_ParedAlta", -8, y, 90);
            }
        }
        Poner("KF10_EsquinaInterior", 8, 6, -90);
        for (int ix = -4; ix <= 4; ix++) Poner("KF09_ParedBaja", ix * 2, -6, 999);
        Poner("KF21_Brasero", -7, 5, 0); Poner("KF21_Brasero", 7, -5, 0);
        Poner("KF22_Yunque", -6, 4, 45); Poner("KF23_BancoTrabajo", 6, 5, 0);
        Poner("KF32_CrisolSuelo", -2, 4, 0); Poner("KF26_PilaLingotes", 0, 5, 0);
        Poner("KF24_CajaDestructible", -7, -5, 0); Poner("KF25_BarrilDestructible", -6, -5, 0);
        Poner("KF30_EscombroCeniza", 7, 5, 0); Poner("KF38_GrupoVelas", 3, 5, 0);
        Poner("KF31_PedestalSello", 6, 2, 0); Poner("KF15_ColumnaLibre", -6, -2, 0);
        Poner("KF27_CadenaGancho", 2, 6, 0); Poner("KF34_Escaleras", 6, -4, 0);
        Poner("KF38_GrupoVelas", -7, -3, 0);

        Luz("SolCalido", LightType.Directional, new Color(1f, 0.84f, 0.64f), 2.0f,
            Vector3.zero, Quaternion.Euler(52f, -38f, 0f));
        Luz("Horno", LightType.Point, new Color(1f, 0.5f, 0.2f), 22f,
            new Vector3(-4, 2.2f, 4.2f), Quaternion.identity);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.32f, 0.36f, 0.48f);
        RenderSettings.skybox = null;
        RenderSettings.fog = false;

        var camGo = new GameObject("CamaraSala");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6.4f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 90f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.055f, 0.08f);
        camGo.transform.position = new Vector3(0, 16f, -15f);
        camGo.transform.LookAt(new Vector3(0, 0.6f, 0.8f));

        var rends = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        var b = new Bounds(Vector3.zero, Vector3.zero);
        foreach (var r in rends) b.Encapsulate(r.bounds);
        Debug.Log("SALA_KIT_RENDERERS " + rends.Length + " bounds=" + b);
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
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
            "Screenshots", "sala-kit-fragua-unity.png");
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        File.WriteAllBytes(outPath, shot.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        Debug.Log("SALA_KIT_OK captura=" + outPath);
        EditorApplication.Exit(0);
    }

    static Material CrearMaterial(Shader shader, string nombre, bool emisivo)
    {
        var mat = new Material(shader) { name = nombre };
        var color = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + "/Texturas/atlas-color.png");
        mat.SetTexture("_BaseMap", color);
        mat.SetTexture("_BumpMap",
            AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + "/Texturas/atlas-normal.png"));
        mat.EnableKeyword("_NORMALMAP");
        mat.SetFloat("_Smoothness", 0.28f);
        mat.SetFloat("_Metallic", 0.05f);
        if (emisivo)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap", color);
            mat.SetColor("_EmissionColor", new Color(1.4f, 1.4f, 1.4f));
        }
        string path = ArtDir + "/" + nombre + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
            AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // x,y son coordenadas de la rejilla de Blender (y norte). El FBX llega con
    // el norte hacia -Z: rotY = 180 - rotBlender deja el frente a cámara.
    // rotBlender 999 = pared baja sur, que ya mira al norte sin girar.
    static void Poner(string nombre, float x, float y, float rotBlender)
    {
        if (!modelos.TryGetValue(nombre, out var prefab))
        {
            Debug.LogError("SALA_KIT_FALTA " + nombre);
            return;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = nombre;
        go.transform.position = new Vector3(x, 0, y);
        float rotY = rotBlender > 900 ? 0 : 180f - rotBlender;
        go.transform.rotation = Quaternion.Euler(0, rotY, 0);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = mats[i] != null && mats[i].name.Contains("Emisivo")
                    ? matEmisivo : matAtlas;
            r.sharedMaterials = mats;
        }
    }

    static void Luz(string nombre, LightType tipo, Color color, float intensidad,
        Vector3 pos, Quaternion rot)
    {
        var go = new GameObject(nombre);
        var luz = go.AddComponent<Light>();
        luz.type = tipo;
        luz.color = color;
        luz.intensity = intensidad;
        luz.range = 14f;
        if (tipo == LightType.Directional) luz.shadows = LightShadows.Soft;
        go.transform.position = pos;
        go.transform.rotation = rot;
    }

    static void SetImporter(string path, TextureImporterType type, bool srgb)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = type;
        imp.sRGBTexture = srgb;
        imp.SaveAndReimport();
    }
}
