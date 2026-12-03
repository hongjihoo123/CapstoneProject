using System.IO;
using UnityEditor;
using UnityEngine;

namespace Assets.Members.HJH.TEST.FireElement.Editor
{
    public static class FireFxBuilder
    {
        private const string Root = "Assets/Members/HJH/Test/FireElement";
        private const string TexDir = Root + "/Textures/";
        private const string MatDir = Root + "/Materials/";
        private const string PrefabDir = Root + "/Prefabs/";

        private static readonly Color Warm = new(1f, 0.55f, 0.16f, 1f);
        private static readonly Color Hot = new(1f, 0.75f, 0.35f, 1f);
        private static readonly Color Cool = new(0.9f, 0.45f, 0.3f, 1f);

        [MenuItem("HJH/TEST/불 이펙트 프리팹 만들기")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);
            foreach (string old in Directory.GetFiles(MatDir, "*.mat"))
                AssetDatabase.DeleteAsset(old.Replace('\\', '/'));
            ImportTextures();

            Save(Explosion());
            Save(BlastMini());
            Save(Aura());
            Save(StackPop());
            Save(Crack());
            Save(Reflux());
            Save(SparkBody());
            Save(Zone());

            AssetDatabase.SaveAssets();
            ApplyMaterials();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FireFx] 불 이펙트 프리팹 완료: " + PrefabDir);
        }

        /* ---------- 재료 ---------- */

        private static void ImportTextures()
        {
            foreach (string path in Directory.GetFiles(TexDir, "T_Fire*.png"))
            {
                string asset = path.Replace('\\', '/');
                if (AssetImporter.GetAtPath(asset) is not TextureImporter importer)
                    continue;
                bool changed = !importer.alphaIsTransparency || importer.wrapMode != TextureWrapMode.Clamp
                    || !importer.mipmapEnabled || importer.maxTextureSize != 1024
                    || importer.textureCompression != TextureImporterCompression.CompressedHQ;
                if (!changed)
                    continue;
                importer.textureType = TextureImporterType.Default;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        private static readonly System.Collections.Generic.Dictionary<string, (string tex, float additive, float heat)> Specs = new();

        private static void ApplyMaterials()
        {
            foreach (var pair in Specs)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(pair.Key);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}{pair.Value.tex}.png");
                if (mat == null || texture == null)
                {
                    Debug.LogError("[FireFx] 재료 마무리 실패: " + pair.Key);
                    continue;
                }
                mat.shader = Shader.Find("HJH/Test/FireSprite");
                mat.mainTexture = texture;
                mat.SetColor("_Tint", Color.white);
                mat.SetFloat("_Additive", pair.Value.additive);
                mat.SetFloat("_Heat", Mathf.Min(pair.Value.heat, 0.45f));
                EditorUtility.SetDirty(mat);
            }
            Specs.Clear();
        }

        private static Material Mat(string tex, float additive, float heat)
        {
            string path = $"{MatDir}M_Fire_{tex}_{Mathf.RoundToInt(additive * 100)}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("HJH/Test/FireSprite"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find("HJH/Test/FireSprite");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}{tex}.png");
            if (texture == null)
            {
                AssetDatabase.ImportAsset($"{TexDir}{tex}.png", ImportAssetOptions.ForceSynchronousImport);
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}{tex}.png");
            }
            if (texture == null)
                Debug.LogError("[FireFx] 텍스처를 읽지 못했습니다: " + tex);
            mat.mainTexture = texture;
            mat.SetColor("_Tint", Color.white);
            mat.SetFloat("_Additive", additive);
            mat.SetFloat("_Heat", Mathf.Min(heat, 0.45f));
            EditorUtility.SetDirty(mat);
            Specs[path] = (tex, additive, heat);
            return mat;
        }

        private static void Save(GameObject root)
        {
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}{root.name}.prefab");
            Object.DestroyImmediate(root);
        }

        /* ---------- 파티클 조립 ---------- */

        private static ParticleSystem Ps(Transform parent, string name, string tex, float additive, float heat = 0.3f,
            ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard, float fudge = 0f, Vector3 pos = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.duration = 1f;
            main.playOnAwake = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 600;
            main.startLifetime = 0.5f;
            main.startSpeed = 0f;
            main.startSize = 1f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.enabled = false;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Mat(tex, additive, heat);
            renderer.renderMode = mode;
            renderer.sortingFudge = fudge;
            renderer.minParticleSize = 0f;
            renderer.maxParticleSize = 8f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (mode == ParticleSystemRenderMode.Stretch)
            {
                renderer.lengthScale = 2.2f;
                renderer.velocityScale = 0.05f;
            }
            return ps;
        }

        private static ParticleSystem.MinMaxCurve R(float a, float b) => new(a, b);

        private static AnimationCurve Curve(params float[] tv)
        {
            var c = new AnimationCurve();
            for (int i = 0; i < tv.Length; i += 2)
                c.AddKey(tv[i], tv[i + 1]);
            for (int i = 0; i < c.length; i++)
                c.SmoothTangents(i, 0f);
            return c;
        }

        private static void Grow(ParticleSystem ps, params float[] tv)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, Curve(tv));
        }

        private static void Fade(ParticleSystem ps, float hold, float peak, Color end)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, 0.08f), new GradientAlphaKey(peak, hold), new GradientAlphaKey(0f, 1f) });
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = g;
        }

        private static void Fade(ParticleSystem ps, float hold, float peak = 1f) => Fade(ps, hold, peak, Color.white);

        private static void Burst(ParticleSystem ps, float time, int count)
        {
            var emission = ps.emission;
            var existing = new ParticleSystem.Burst[emission.burstCount];
            emission.GetBursts(existing);
            var list = new System.Collections.Generic.List<ParticleSystem.Burst>(existing) { new(time, (short)count) };
            emission.SetBursts(list.ToArray());
        }

        private static void Sheet(ParticleSystem ps, int tiles, bool play)
        {
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = tiles;
            tsa.numTilesY = tiles;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.cycleCount = 1;
            if (play)
            {
                tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
                tsa.startFrame = new ParticleSystem.MinMaxCurve(0f);
            }
            else
            {
                tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
            }
        }

        private static void Rise(ParticleSystem ps, float a, float b, ParticleSystemSimulationSpace space = ParticleSystemSimulationSpace.World)
        {
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = space;
            v.x = R(0f, 0f);
            v.z = R(0f, 0f);
            v.y = R(a, b);
        }

        private static void Spin(ParticleSystem ps, float a, float b)
        {
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = R(a, b);
        }

        private static void Drift(ParticleSystem ps, float strength, float frequency)
        {
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
            noise.quality = ParticleSystemNoiseQuality.Low;
        }

        private static void AddLight(Transform parent, Color color, float range, float intensity, float duration, float height)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * height;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            go.AddComponent<FireLightFade>().Duration = duration;
        }

        /* ---------- 자주 쓰는 조각 ---------- */

        private static ParticleSystem FireBall(Transform parent, string name, float size, float life, Vector3 pos, float fudge = -2f)
        {
            ParticleSystem ps = Ps(parent, name, "T_FireBall", 0.88f, 0.3f, fudge: fudge, pos: pos);
            var main = ps.main;
            main.startLifetime = life;
            main.startSize = size;
            main.startRotation = R(0f, 6.28f);
            Sheet(ps, 8, true);
            Burst(ps, 0f, 1);
            return ps;
        }

        private static ParticleSystem Flash(Transform parent, float size, float life, float peak, Vector3 pos)
        {
            ParticleSystem ps = Ps(parent, "Flash", "T_FireCore", 1f, 0.2f, fudge: -3f, pos: pos);
            var main = ps.main;
            main.startLifetime = life;
            main.startSize = size;
            Burst(ps, 0f, 1);
            Grow(ps, 0f, 0.4f, 0.3f, 1f, 1f, 1.1f);
            Fade(ps, 0.2f, peak);
            return ps;
        }

        private static ParticleSystem Flames(Transform parent, string name, string tex, Vector3 pos, float fudge = 0f)
        {
            ParticleSystem ps = Ps(parent, name, tex, 0.85f, 0.3f, fudge: fudge, pos: pos);
            Sheet(ps, 8, true);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.pivot = new Vector3(0f, 0.5f, 0f);
            renderer.flip = new Vector3(0.5f, 0f, 0f);
            return ps;
        }

        private static ParticleSystem Streaks(Transform parent, string name, int count, float speedA, float speedB, Vector3 pos, float gravity = 1.1f)
        {
            ParticleSystem ps = Ps(parent, name, "T_FireStreak", 1f, 0.2f, ParticleSystemRenderMode.Stretch, -3f, pos);
            var main = ps.main;
            main.startLifetime = R(0.45f, 1.1f);
            main.startSpeed = R(speedA, speedB);
            main.startSize = R(0.14f, 0.28f);
            main.gravityModifier = gravity;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;
            Burst(ps, 0f, count);
            Grow(ps, 0f, 1f, 0.6f, 0.8f, 1f, 0f);
            Fade(ps, 0.5f);
            return ps;
        }

        private static ParticleSystem Dots(Transform parent, string name, int count, float speedA, float speedB, Vector3 pos, float radius)
        {
            ParticleSystem ps = Ps(parent, name, "T_FireEmber", 1f, 0.2f, fudge: -4f, pos: pos);
            var main = ps.main;
            main.startLifetime = R(0.9f, 1.8f);
            main.startSpeed = R(speedA, speedB);
            main.startSize = R(0.07f, 0.16f);
            main.gravityModifier = -0.12f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            Burst(ps, 0.02f, count);
            Drift(ps, 0.6f, 0.8f);
            Grow(ps, 0f, 1f, 0.7f, 0.8f, 1f, 0f);
            Fade(ps, 0.6f);
            return ps;
        }

        private static ParticleSystem Smoke(Transform parent, string name, Vector3 pos, float delay, int count, float sizeA, float sizeB, float peak)
        {
            ParticleSystem ps = Ps(parent, name, "T_FireSmoke", 0f, 0f, fudge: 3f, pos: pos);
            Sheet(ps, 2, false);
            var main = ps.main;
            main.startDelay = delay;
            main.startLifetime = R(1.5f, 2.3f);
            main.startSpeed = R(0.3f, 0.9f);
            main.startSize = R(sizeA, sizeB);
            main.startRotation = R(0f, 6.28f);
            main.gravityModifier = -0.1f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.5f;
            Burst(ps, 0f, count);
            Spin(ps, -0.25f, 0.25f);
            Grow(ps, 0f, 0.55f, 1f, 1.5f);
            Fade(ps, 0.3f, peak);
            return ps;
        }

        private static ParticleSystem GroundRing(Transform parent, string name, float size, float life, float peak, float height = 0.09f)
        {
            ParticleSystem ps = Ps(parent, name, "T_FireRingSoft", 0.75f, 0.2f, ParticleSystemRenderMode.HorizontalBillboard, 0f, new Vector3(0f, height, 0f));
            var main = ps.main;
            main.startLifetime = life;
            main.startSize = size;
            main.startColor = Warm;
            Burst(ps, 0f, 1);
            Grow(ps, 0f, 0.1f, 0.2f, 0.85f, 1f, 1.12f);
            Fade(ps, 0.3f, peak);
            return ps;
        }

        private static ParticleSystem GroundGlow(Transform parent, string name, float size, float life, float peak)
        {
            ParticleSystem ps = Ps(parent, name, "T_FireCore", 1f, 0.2f, ParticleSystemRenderMode.HorizontalBillboard, 2f, new Vector3(0f, 0.06f, 0f));
            var main = ps.main;
            main.startLifetime = life;
            main.startSize = size;
            main.startColor = new Color(1f, 0.45f, 0.12f, 1f);
            Burst(ps, 0f, 1);
            Grow(ps, 0f, 0.5f, 0.3f, 1f, 1f, 1.05f);
            Fade(ps, 0.4f, peak);
            return ps;
        }

        /* ---------- 폭발 (반지름 1 기준, 크기로 키움) ---------- */

        private static GameObject Explosion()
        {
            var root = new GameObject("FX_FireExplosion");
            Transform t = root.transform;
            Vector3 air = Vector3.up * 0.85f;

            Flash(t, 3.4f, 0.16f, 0.7f, air);
            ParticleSystem ball = FireBall(t, "Ball", 3.4f, 0.8f, air);
            ParticleSystem ball2 = FireBall(t, "BallSmall", 2.4f, 0.7f, air + new Vector3(0.1f, 0.15f, 0f), -1f);
            var ball2Main = ball2.main;
            ball2Main.startDelay = 0.06f;

            ParticleSystem a = Flames(t, "FlamesA", "T_FireFlipA", new Vector3(0f, 0.04f, 0f), -0.5f);
            var main = a.main;
            main.startLifetime = R(0.8f, 1.2f);
            main.startSize = R(2.4f, 3.6f);
            main.startRotation = R(-0.15f, 0.15f);
            var shape = a.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.85f;
            shape.radiusThickness = 0.6f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Burst(a, 0.02f, 3);
            Burst(a, 0.18f, 2);
            Rise(a, 0.3f, 0.9f);
            Grow(a, 0f, 0.4f, 0.25f, 1f, 0.7f, 0.85f, 1f, 0.4f);
            Fade(a, 0.55f, 1f, Cool);

            ParticleSystem b = Flames(t, "FlamesB", "T_FireFlipB", new Vector3(0f, 0.04f, 0f), -0.4f);
            main = b.main;
            main.startLifetime = R(0.7f, 1.1f);
            main.startSize = R(2f, 3f);
            main.startRotation = R(-0.2f, 0.2f);
            shape = b.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.7f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Burst(b, 0.06f, 3);
            Rise(b, 0.4f, 1.1f);
            Grow(b, 0f, 0.4f, 0.25f, 1f, 0.7f, 0.85f, 1f, 0.4f);
            Fade(b, 0.5f, 0.9f, Cool);

            GroundRing(t, "Ring", 3.6f, 0.5f, 0.85f);
            GroundGlow(t, "Glow", 4.4f, 1.0f, 0.5f);

            Streaks(t, "Embers", 16, 4f, 11f, Vector3.up * 0.4f);
            Dots(t, "Dots", 10, 0.6f, 3.4f, Vector3.up * 0.5f, 0.35f);

            ParticleSystem chunks = Ps(t, "Chunks", "T_FireChunk", 0f, 0f, fudge: 0.5f, pos: Vector3.up * 0.3f);
            Sheet(chunks, 2, false);
            main = chunks.main;
            main.startLifetime = R(0.8f, 1.1f);
            main.startSpeed = R(3.5f, 7f);
            main.startSize = R(0.09f, 0.16f);
            main.gravityModifier = 2.2f;
            main.startRotation = R(0f, 6.28f);
            shape = chunks.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 40f;
            shape.radius = 0.35f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Burst(chunks, 0f, 4);
            Spin(chunks, -9f, 9f);
            Fade(chunks, 0.75f);

            Smoke(t, "Smoke", Vector3.up * 0.6f, 0.2f, 3, 1.8f, 3f, 0.5f);

            AddLight(t, new Color(1f, 0.55f, 0.18f), 2.8f, 2.4f, 0.55f, 1f);
            return root;
        }

        private static GameObject BlastMini()
        {
            var root = new GameObject("FX_FireBlastMini");
            Transform t = root.transform;
            Vector3 air = Vector3.up * 0.8f;

            Flash(t, 2.6f, 0.14f, 0.6f, air);
            FireBall(t, "Ball", 2.6f, 0.55f, air);

            ParticleSystem b = Flames(t, "Flames", "T_FireFlipB", new Vector3(0f, 0.04f, 0f), -0.4f);
            var main = b.main;
            main.startLifetime = R(0.6f, 0.9f);
            main.startSize = R(1.8f, 2.6f);
            main.startRotation = R(-0.2f, 0.2f);
            var shape = b.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.5f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Burst(b, 0.04f, 3);
            Rise(b, 0.3f, 0.8f);
            Grow(b, 0f, 0.4f, 0.25f, 1f, 0.7f, 0.85f, 1f, 0.4f);
            Fade(b, 0.5f, 0.9f, Cool);

            GroundRing(t, "Ring", 2.8f, 0.4f, 0.7f);
            Streaks(t, "Embers", 8, 2.5f, 7f, Vector3.up * 0.4f);
            Dots(t, "Dots", 4, 0.4f, 2f, Vector3.up * 0.5f, 0.2f);
            AddLight(t, new Color(1f, 0.55f, 0.18f), 3f, 1.2f, 0.3f, 0.9f);
            return root;
        }

        /* ---------- 몸에 붙는 불 ---------- */

        private static GameObject Aura()
        {
            var root = new GameObject("FX_FireAura");
            Transform t = root.transform;

            ParticleSystem glow = Ps(t, "Glow", "T_FireCore", 1f, 0.2f, fudge: 2f);
            var main = glow.main;
            main.loop = true;
            main.startLifetime = 0.9f;
            main.startSize = 2.4f;
            main.startColor = new Color(1f, 0.5f, 0.15f, 0.5f);
            var emission = glow.emission;
            emission.rateOverTime = 2.2f;
            Grow(glow, 0f, 0.6f, 0.4f, 1f, 1f, 0.8f);
            Fade(glow, 0.4f, 1f);

            ParticleSystem flames = Flames(t, "Flames", "T_FireFlipA", Vector3.zero);
            main = flames.main;
            main.loop = true;
            main.startLifetime = R(0.7f, 1f);
            main.startSize = R(1.3f, 1.9f);
            main.startRotation = R(-0.15f, 0.15f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            emission = flames.emission;
            emission.rateOverTime = 6f;
            var shape = flames.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            shape.position = new Vector3(0f, -0.45f, 0f);
            Rise(flames, 0.3f, 0.8f);
            Grow(flames, 0f, 0.5f, 0.2f, 1f, 0.7f, 0.85f, 1f, 0.45f);
            Fade(flames, 0.55f, 0.9f, Cool);

            ParticleSystem embers = Ps(t, "Embers", "T_FireEmber", 1f, 0.2f, fudge: -2f);
            main = embers.main;
            main.loop = true;
            main.startLifetime = R(0.7f, 1.3f);
            main.startSize = R(0.05f, 0.11f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            emission = embers.emission;
            emission.rateOverTime = 4f;
            shape = embers.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.45f;
            Rise(embers, 0.7f, 1.8f);
            Drift(embers, 0.35f, 1f);
            Grow(embers, 0f, 1f, 1f, 0f);
            Fade(embers, 0.5f);

            ParticleSystem smoke = Ps(t, "Smoke", "T_FireSmoke", 0f, 0f, fudge: 3f, pos: Vector3.up * 0.2f);
            Sheet(smoke, 2, false);
            main = smoke.main;
            main.loop = true;
            main.startLifetime = R(1.2f, 1.8f);
            main.startSize = R(0.7f, 1.1f);
            main.startRotation = R(0f, 6.28f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            emission = smoke.emission;
            emission.rateOverTime = 0.8f;
            Rise(smoke, 0.6f, 1.1f);
            Grow(smoke, 0f, 0.5f, 1f, 1.4f);
            Fade(smoke, 0.3f, 0.3f);
            return root;
        }

        private static GameObject StackPop()
        {
            var root = new GameObject("FX_FireStackPop");
            Transform t = root.transform;
            Flash(t, 1.8f, 0.14f, 0.5f, Vector3.zero);
            FireBall(t, "Ball", 1.5f, 0.45f, Vector3.zero);
            Streaks(t, "Embers", 5, 1.8f, 4.5f, Vector3.zero, 0.8f);
            return root;
        }

        private static GameObject Crack()
        {
            var root = new GameObject("FX_FireCrack");
            Transform t = root.transform;
            Flash(t, 2.2f, 0.14f, 0.7f, Vector3.zero);
            FireBall(t, "Ball", 1.4f, 0.4f, Vector3.zero);
            Streaks(t, "Embers", 10, 3f, 8f, Vector3.zero, 0.8f);
            return root;
        }

        private static GameObject Reflux()
        {
            var root = new GameObject("FX_FireReflux");
            Transform t = root.transform;
            GroundRing(t, "Ring", 3f, 0.55f, 0.8f, 0.1f);

            ParticleSystem b = Flames(t, "Flames", "T_FireFlipB", new Vector3(0f, 0.05f, 0f), -0.4f);
            var main = b.main;
            main.startLifetime = R(0.6f, 0.9f);
            main.startSize = R(1f, 1.5f);
            main.startRotation = R(-0.15f, 0.15f);
            var shape = b.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.7f;
            shape.radiusThickness = 0f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Burst(b, 0.04f, 6);
            Rise(b, 1f, 2.2f);
            Grow(b, 0f, 0.4f, 0.3f, 1f, 1f, 0.35f);
            Fade(b, 0.5f, 0.9f, Cool);

            Dots(t, "Dots", 8, 0.3f, 1.4f, Vector3.up * 0.2f, 0.7f);
            return root;
        }

        /* ---------- 날아가는 불티 ---------- */

        private static GameObject SparkBody()
        {
            var root = new GameObject("FX_FireSparkBody");
            Transform t = root.transform;

            ParticleSystem head = Ps(t, "Head", "T_FireCore", 1f, 0.2f, fudge: -2f);
            var main = head.main;
            main.loop = true;
            main.startLifetime = 0.18f;
            main.startSize = 1f;
            main.startColor = new Color(1f, 0.6f, 0.25f, 1f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = head.emission;
            emission.rateOverTime = 24f;
            Fade(head, 0.2f, 0.9f);

            ParticleSystem tail = Flames(t, "Tail", "T_FireFlipB", Vector3.zero, -1f);
            main = tail.main;
            main.loop = true;
            main.startLifetime = R(0.3f, 0.45f);
            main.startSize = R(0.9f, 1.3f);
            main.startRotation = R(-0.2f, 0.2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            emission = tail.emission;
            emission.rateOverTime = 30f;
            Rise(tail, 0.2f, 0.7f);
            Grow(tail, 0f, 0.8f, 0.2f, 1f, 1f, 0.3f);
            Fade(tail, 0.45f, 0.9f, Cool);

            var ribbon = root.AddComponent<TrailRenderer>();
            ribbon.time = 0.3f;
            ribbon.minVertexDistance = 0.04f;
            ribbon.widthMultiplier = 0.55f;
            ribbon.widthCurve = Curve(0f, 1f, 0.35f, 0.7f, 1f, 0f);
            var trailColors = new Gradient();
            trailColors.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.8f, 0.35f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.08f), 0.4f), new GradientColorKey(new Color(0.6f, 0.1f, 0.04f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            ribbon.colorGradient = trailColors;
            ribbon.sharedMaterial = Mat("T_FireCore", 0.9f, 0.2f);
            ribbon.alignment = LineAlignment.View;
            ribbon.numCapVertices = 4;
            ribbon.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ribbon.receiveShadows = false;

            ParticleSystem embers = Ps(t, "Embers", "T_FireEmber", 1f, 0.2f, fudge: -3f);
            main = embers.main;
            main.loop = true;
            main.startLifetime = R(0.3f, 0.6f);
            main.startSize = R(0.05f, 0.1f);
            main.startSpeed = R(0f, 0.8f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            emission = embers.emission;
            emission.rateOverTime = 15f;
            var shape = embers.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;
            Grow(embers, 0f, 1f, 1f, 0f);
            Fade(embers, 0.5f);
            return root;
        }

        /* ---------- 불바다 (반지름 1 기준, 모양만 키움) ---------- */

        private static GameObject Zone()
        {
            var root = new GameObject("FX_FireZone");
            Transform t = root.transform;

            var scorch = GameObject.CreatePrimitive(PrimitiveType.Quad);
            scorch.name = "Scorch";
            Object.DestroyImmediate(scorch.GetComponent<Collider>());
            scorch.transform.SetParent(t, false);
            scorch.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            scorch.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            scorch.transform.localScale = Vector3.one * 2f;
            var scorchRenderer = scorch.GetComponent<MeshRenderer>();
            scorchRenderer.sharedMaterial = Mat("T_FireScorch", 0f, 0f);
            scorchRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            scorchRenderer.receiveShadows = false;

            ParticleSystem floorGlow = Ps(t, "FloorGlow", "T_FireCore", 1f, 0.2f, ParticleSystemRenderMode.HorizontalBillboard, 2f, new Vector3(0f, 0.06f, 0f));
            var main = floorGlow.main;
            main.loop = true;
            main.startLifetime = 1.4f;
            main.startSize = 2.3f;
            main.startColor = new Color(1f, 0.45f, 0.12f, 1f);
            var emission = floorGlow.emission;
            emission.rateOverTime = 1.1f;
            Grow(floorGlow, 0f, 0.9f, 0.5f, 1f, 1f, 1f);
            Fade(floorGlow, 0.5f, 0.55f);

            ParticleSystem pulse = Ps(t, "Pulse", "T_FireRingSoft", 0.75f, 0.2f, ParticleSystemRenderMode.HorizontalBillboard, 0f, new Vector3(0f, 0.08f, 0f));
            main = pulse.main;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSize = 2.1f;
            main.startColor = Warm;
            emission = pulse.emission;
            emission.rateOverTime = 0.9f;
            Grow(pulse, 0f, 0.94f, 1f, 1.06f);
            Fade(pulse, 0.25f, 0.6f);

            ParticleSystem a = Flames(t, "Flames", "T_FireFlipA", new Vector3(0f, 0.05f, 0f));
            main = a.main;
            main.loop = true;
            main.startLifetime = R(1f, 1.5f);
            main.startSize = R(2.8f, 4f);
            main.startRotation = R(-0.12f, 0.12f);
            main.scalingMode = ParticleSystemScalingMode.Shape;
            emission = a.emission;
            emission.rateOverTime = 1.2f;
            var shape = a.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.86f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Rise(a, 0.2f, 0.5f);
            Grow(a, 0f, 0.45f, 0.25f, 1f, 0.7f, 0.9f, 1f, 0.5f);
            Fade(a, 0.55f, 0.85f, Cool);

            ParticleSystem rim = Flames(t, "Rim", "T_FireFlipB", new Vector3(0f, 0.05f, 0f), -0.5f);
            main = rim.main;
            main.loop = true;
            main.startLifetime = R(1f, 1.5f);
            main.startSize = R(3.2f, 4.4f);
            main.startRotation = R(-0.15f, 0.15f);
            main.scalingMode = ParticleSystemScalingMode.Shape;
            emission = rim.emission;
            emission.rateOverTime = 1.6f;
            shape = rim.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.95f;
            shape.radiusThickness = 0.05f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Rise(rim, 0.3f, 0.7f);
            Grow(rim, 0f, 0.45f, 0.25f, 1f, 0.7f, 0.9f, 1f, 0.5f);
            Fade(rim, 0.55f, 0.9f, Cool);

            ParticleSystem embers = Ps(t, "Embers", "T_FireEmber", 1f, 0.2f, fudge: -3f);
            main = embers.main;
            main.loop = true;
            main.startLifetime = R(0.9f, 1.8f);
            main.startSize = R(0.06f, 0.13f);
            main.startSpeed = R(0.2f, 0.6f);
            main.scalingMode = ParticleSystemScalingMode.Shape;
            emission = embers.emission;
            emission.rateOverTime = 6f;
            shape = embers.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.9f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Rise(embers, 0.8f, 2.4f);
            Drift(embers, 0.4f, 0.8f);
            Grow(embers, 0f, 1f, 1f, 0f);
            Fade(embers, 0.5f);

            ParticleSystem smoke = Ps(t, "Smoke", "T_FireSmoke", 0f, 0f, fudge: 3f, pos: Vector3.up * 0.5f);
            Sheet(smoke, 2, false);
            main = smoke.main;
            main.loop = true;
            main.startLifetime = R(1.6f, 2.4f);
            main.startSize = R(1.6f, 2.4f);
            main.startRotation = R(0f, 6.28f);
            main.scalingMode = ParticleSystemScalingMode.Shape;
            emission = smoke.emission;
            emission.rateOverTime = 0.4f;
            shape = smoke.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.7f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Rise(smoke, 0.6f, 1.2f);
            Grow(smoke, 0f, 0.6f, 1f, 1.4f);
            Fade(smoke, 0.3f, 0.35f);
            return root;
        }
    }
}
