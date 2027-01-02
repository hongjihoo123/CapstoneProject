using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class PropCompareScene
{
    private const string Dir = "Assets/Members/HJH/05.Data/Theme2/PropCompare/";
    private const string Current = "Assets/Members/HJH/05.Data/Theme2/Retouch/Models/Ruin_PillarBroken.fbx";
    private const string Stone = "Assets/Members/HJH/05.Data/Theme2/Retouch/M_Stone_F.mat";
    private const string ScenePath = "Assets/Members/HJH/Test/Scenes/PropCompare_Pillar.unity";
    private static readonly Vector3 Origin = new Vector3(0f, 500f, 0f);

    [MenuItem("HJH/맵/2테마/프랍 비교 씬 만들기 (기둥)")]
    private static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetSceneByPath(ScenePath).isLoaded) return;
        var tripo = Lit("Pillar_Tripo");
        var varco = Lit("Pillar_Varco");
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            var root = new GameObject("PropCompare");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = Origin;

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.SetParent(root.transform, false);
            floor.transform.localScale = Vector3.one * 4f;
            floor.GetComponent<Renderer>().sharedMaterial = FloorMat();

            var right = Quaternion.Euler(0f, 45f, 0f) * Vector3.right;
            Place(Current, "Current", root.transform, -right * 4.6f, 1.1f, 0f, AssetDatabase.LoadAssetAtPath<Material>(Stone));
            Place(Dir + "Pillar_Tripo.fbx", "Tripo", root.transform, Vector3.zero, 2.5f, 0f, tripo);
            Place(Dir + "Pillar_Varco.fbx", "Varco", root.transform, right * 4.2f, 2.5f, 0f, varco);

            var lamp = new GameObject("Key").AddComponent<Light>();
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = new Vector3(-3f, 6f, -5f);
            lamp.type = LightType.Point;
            lamp.range = 22f;
            lamp.intensity = 45f;
            lamp.color = new Color(0.8f, 0.85f, 1f);
            lamp.shadows = LightShadows.Soft;

            Shot(root.transform, "game", 18f);
            Shot(root.transform, "close", 9.5f);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
            SceneManager.SetActiveScene(previous);
        }
    }

    private static void Place(string path, string name, Transform root, Vector3 local, float scale, float yaw, Material mat)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root);
        go.name = name;
        go.transform.localPosition = local;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one * scale;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
        }
    }

    private static Material Lit(string name)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Dir + name + "_Normal.png");
        if (importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        var m = Asset(Dir + "M_" + name + ".mat");
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + name + "_BaseColor.png"));
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + name + "_Normal.png"));
        m.EnableKeyword("_NORMALMAP");
        m.SetColor("_BaseColor", new Color(0.72f, 0.74f, 0.92f));
        m.SetFloat("_Smoothness", 0.1f);
        return m;
    }

    private static Material FloorMat()
    {
        var m = Asset(Dir + "M_CompareFloor.mat");
        m.SetColor("_BaseColor", new Color(0.2f, 0.2f, 0.3f));
        m.SetFloat("_Smoothness", 0.05f);
        return m;
    }

    private static Material Asset(string path)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static void Shot(Transform root, string name, float distance)
    {
        var cam = new GameObject("Cam_" + name).AddComponent<Camera>();
        cam.transform.SetParent(root, false);
        cam.transform.rotation = Quaternion.Euler(55f, 45f, 0f);
        cam.transform.position = root.position + Vector3.up * 0.9f - cam.transform.forward * distance;
        cam.fieldOfView = 45f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        cam.Render();
        var old = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        RenderTexture.active = old;
        Directory.CreateDirectory("Captures/prop_compare");
        File.WriteAllBytes("Captures/prop_compare/pillar_" + name + ".png", tex.EncodeToPNG());
        cam.targetTexture = null;
        cam.enabled = false;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
