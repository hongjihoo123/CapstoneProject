using Members.HJH.Test;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HJH.EditorTools
{
    public static class SodFireDemoMenu
    {
        private const string ScenePath = "Assets/Members/HJH/Test/Scenes/SodFire_Test.unity";
        private const string VolumePath = "Assets/Members/HJH/05.Data/Map/VP_Dusk.asset";

        [MenuItem("HJH/TEST/SoD 불 데모 씬 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            Scene active = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.13f, 0.17f, 0.26f) };
            AssetDatabase.CreateAsset(mat, "Assets/Members/HJH/Test/Scenes/M_SodFireDemoGround.mat");
            ground.GetComponent<Renderer>().sharedMaterial = mat;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.5f;
            sun.color = new Color(0.6f, 0.7f, 1f);
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.12f);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 11f, -9f), Quaternion.Euler(50f, 0f, 0f));
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile != null)
            {
                var volume = new GameObject("Volume").AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = profile;
            }
            new GameObject("SodFireDemo").AddComponent<SodFireDemo>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            if (active.IsValid())
                SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(scene, true);
            Debug.Log("[SodFire] 데모 씬 → " + ScenePath);
        }
    }
}
