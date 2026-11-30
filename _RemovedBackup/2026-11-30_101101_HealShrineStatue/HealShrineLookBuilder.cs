using System.IO;
using Assets.Members.HJH._02.Scripts.Quest;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HJH.EditorTools
{
    public static class HealShrineLookBuilder
    {
        private const string PrefabPath = "Assets/Members/HJH/05.Data/Prefab/HealShrine.prefab";
        private const string MatDir = "Assets/Members/HJH/05.Data/Materials/HealShrine/";
        private const string RockMesh = "Assets/Members/HJH/08.Effects/PBR/Meshes/SM_FX_RockDetail1.asset";
        private static readonly string[] OldParts = { "Model", "Top", "Icon", "Label", "Look" };

        [MenuItem("HJH/맵/회복 재단 외형 A (생명수 샘 석상) 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Directory.CreateDirectory(MatDir);
            Material stone = ToonMat("Heal_Stone", new Color(0.78f, 0.84f, 0.8f));
            Material stoneDark = ToonMat("Heal_StoneDark", new Color(0.6f, 0.66f, 0.63f));
            Material moss = ToonMat("Heal_Moss", new Color(0.42f, 0.78f, 0.36f));
            Material water = WaterMat();
            Material mote = MoteMat();

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                foreach (string part in OldParts)
                {
                    Transform old = root.transform.Find(part);
                    if (old != null)
                        Object.DestroyImmediate(old.gameObject);
                }
                foreach (Collider c in root.GetComponents<Collider>())
                    Object.DestroyImmediate(c);

                var look = new GameObject("Look").transform;
                look.SetParent(root.transform, false);

                Part(PrimitiveType.Cylinder, "Base", look, new Vector3(0f, 0.18f, 0f), new Vector3(2.1f, 0.18f, 2.1f), stoneDark);
                Part(PrimitiveType.Cylinder, "Plinth", look, new Vector3(0f, 0.5f, 0f), new Vector3(1.5f, 0.16f, 1.5f), stone);
                Part(PrimitiveType.Sphere, "MossBase", look, new Vector3(0.55f, 0.42f, 0.45f), new Vector3(0.7f, 0.18f, 0.5f), moss);
                Part(PrimitiveType.Sphere, "MossBase2", look, new Vector3(-0.6f, 0.4f, -0.3f), new Vector3(0.55f, 0.16f, 0.6f), moss);

                Part(PrimitiveType.Capsule, "Body", look, new Vector3(0f, 1.35f, -0.35f), new Vector3(0.75f, 0.75f, 0.6f), stone);
                Part(PrimitiveType.Sphere, "Head", look, new Vector3(0f, 2.25f, -0.38f), new Vector3(0.55f, 0.55f, 0.55f), stone);
                Part(PrimitiveType.Sphere, "Hood", look, new Vector3(0f, 2.34f, -0.45f), new Vector3(0.64f, 0.5f, 0.6f), moss);
                Part(PrimitiveType.Sphere, "EyeL", look, new Vector3(-0.1f, 2.24f, -0.12f), new Vector3(0.07f, 0.07f, 0.04f), water);
                Part(PrimitiveType.Sphere, "EyeR", look, new Vector3(0.1f, 2.24f, -0.12f), new Vector3(0.07f, 0.07f, 0.04f), water);

                var armL = Part(PrimitiveType.Capsule, "ArmL", look, new Vector3(-0.42f, 1.5f, -0.05f), new Vector3(0.22f, 0.42f, 0.22f), stone);
                armL.localRotation = Quaternion.Euler(55f, 0f, -25f);
                var armR = Part(PrimitiveType.Capsule, "ArmR", look, new Vector3(0.42f, 1.5f, -0.05f), new Vector3(0.22f, 0.42f, 0.22f), stone);
                armR.localRotation = Quaternion.Euler(55f, 0f, 25f);

                Part(PrimitiveType.Cylinder, "Bowl", look, new Vector3(0f, 1.55f, 0.32f), new Vector3(0.95f, 0.1f, 0.95f), stoneDark);
                Part(PrimitiveType.Cylinder, "BowlRim", look, new Vector3(0f, 1.64f, 0.32f), new Vector3(1.02f, 0.03f, 1.02f), stone);
                Transform surface = Part(PrimitiveType.Cylinder, "Water", look, new Vector3(0f, 1.67f, 0.32f), new Vector3(0.86f, 0.012f, 0.86f), water);
                Part(PrimitiveType.Sphere, "MossBowl", look, new Vector3(-0.42f, 1.6f, 0.4f), new Vector3(0.3f, 0.12f, 0.3f), moss);

                var rockMesh = AssetDatabase.LoadAssetAtPath<Mesh>(RockMesh);
                if (rockMesh != null)
                {
                    Rock(look, rockMesh, stoneDark, new Vector3(0.95f, 0.25f, -0.55f), 0.45f, 20f);
                    Rock(look, rockMesh, stoneDark, new Vector3(-0.9f, 0.22f, 0.6f), 0.38f, 140f);
                }

                var lightGo = new GameObject("Glow");
                lightGo.transform.SetParent(look, false);
                lightGo.transform.localPosition = new Vector3(0f, 2.1f, 0.35f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.45f, 1f, 0.7f);
                light.range = 6f;
                light.intensity = 3f;
                light.shadows = LightShadows.None;

                ParticleSystem motes = Motes(look, mote, surface.localPosition);

                var block = root.AddComponent<CapsuleCollider>();
                block.center = new Vector3(0f, 1f, 0f);
                block.radius = 0.9f;
                block.height = 2.2f;

                HealShrine shrine = root.GetComponent<HealShrine>();
                var so = new SerializedObject(shrine);
                so.FindProperty("water").objectReferenceValue = surface.GetComponent<Renderer>();
                so.FindProperty("glow").objectReferenceValue = light;
                so.FindProperty("motes").objectReferenceValue = motes;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("[HealShrineLook] 생명수 샘 석상 외형 저장: " + PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static void Rock(Transform parent, Mesh mesh, Material mat, Vector3 pos, float size, float yaw)
        {
            var go = new GameObject("Rock");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            float s = size / Mathf.Max(0.01f, mesh.bounds.size.magnitude * 0.5f);
            go.transform.localScale = Vector3.one * s;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static ParticleSystem Motes(Transform parent, Material mat, Vector3 at)
        {
            var go = new GameObject("Motes");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = new Color(0.6f, 1f, 0.82f, 1f);
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 9f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.4f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(new Color(0.7f, 1f, 0.85f), 0f), new GradientColorKey(new Color(0.3f, 1f, 0.6f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        private static Material ToonMat(string name, Color color)
        {
            Material m = LoadOrCreate(name, Shader.Find("HJH/Map/Toon") ?? Shader.Find("Universal Render Pipeline/Lit"));
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0.0006f);
            if (m.HasProperty("_Brightness")) m.SetFloat("_Brightness", 1.35f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material WaterMat()
        {
            Material m = LoadOrCreate("Heal_Water", Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", new Color(0.35f, 0.95f, 0.75f, 1f));
            m.SetFloat("_Smoothness", 0.85f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", new Color(0.25f, 2.2f, 1.3f, 1f));
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material MoteMat()
        {
            Material m = LoadOrCreate("Heal_Mote", Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetColor("_BaseColor", new Color(0.7f, 1f, 0.85f, 1f));
            m.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material LoadOrCreate(string name, Shader shader)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null)
                return m;
            m = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
