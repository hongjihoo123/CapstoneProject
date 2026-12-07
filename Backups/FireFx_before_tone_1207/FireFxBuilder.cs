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
            foreach (string path in Directory.GetFiles(TexDir, "T_*.png"))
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
            ApplyToon();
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
            ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard, float fudge = 0f, Vector3 pos = default, Material material = null)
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
            renderer.sharedMaterial = material != null ? material : Mat(tex, additive, heat);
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

        /* ---------- SoD 풍 툰 재료 ---------- */

        private static readonly System.Collections.Generic.Dictionary<string, (string tex, Color[] ramp, float glow, float rim, float additive)> ToonSpecs = new();

        private static readonly Color[] FireRamp =
        {
            new(0.45f, 0.06f, 0.03f, 1f), new(1f, 0.4f, 0.06f, 1f), new(1f, 0.74f, 0.2f, 1f), new(1f, 0.96f, 0.72f, 1f),
        };

        private static readonly Color[] SmokeRamp =
        {
            new(0.07f, 0.05f, 0.05f, 1f), new(0.17f, 0.13f, 0.12f, 1f), new(0.3f, 0.24f, 0.21f, 1f), new(0.42f, 0.35f, 0.3f, 1f),
        };

        private static Material Toon(string name, string tex, Color[] ramp, float glow, float rim = 0.12f, float additive = 0f)
        {
            string path = $"{MatDir}M_Toon_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("HJH/Test/FireToon"));
                AssetDatabase.CreateAsset(mat, path);
            }
            ToonSpecs[path] = (tex, ramp, glow, rim, additive);
            FillToon(mat, tex, ramp, glow, rim, additive);
            return mat;
        }

        private static void FillToon(Material mat, string tex, Color[] ramp, float glow, float rim, float additive)
        {
            mat.shader = Shader.Find("HJH/Test/FireToon");
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}{tex}.png");
            mat.SetColor("_Dark", ramp[0]);
            mat.SetColor("_Mid", ramp[1]);
            mat.SetColor("_Light", ramp[2]);
            mat.SetColor("_Core", ramp[3]);
            mat.SetFloat("_Glow", glow);
            mat.SetFloat("_Rim", rim);
            mat.SetFloat("_Additive", additive);
            EditorUtility.SetDirty(mat);
        }

        private static void ApplyToon()
        {
            foreach (var pair in ToonSpecs)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(pair.Key);
                if (mat == null || AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}{pair.Value.tex}.png") == null)
                {
                    Debug.LogError("[FireFx] 툰 재료 마무리 실패: " + pair.Key);
                    continue;
                }
                FillToon(mat, pair.Value.tex, pair.Value.ramp, pair.Value.glow, pair.Value.rim, pair.Value.additive);
            }
            ToonSpecs.Clear();
        }

        private static Material FirePuffMat => Toon("FirePuff", "T_ToonPuff", FireRamp, 1.5f);
        private static Material SmokePuffMat => Toon("SmokePuff", "T_ToonPuff", SmokeRamp, 1f, 0.08f);
        private static Material FlameMat => Toon("Flame", "T_ToonFlame", FireRamp, 1.45f, 0.1f);

        private static void Drag(ParticleSystem ps, float drag)
        {
            var lv = ps.limitVelocityOverLifetime;
            lv.enabled = true;
            lv.limit = new ParticleSystem.MinMaxCurve(100f);
            lv.drag = new ParticleSystem.MinMaxCurve(drag);
            lv.multiplyDragByParticleSize = false;
            lv.multiplyDragByParticleVelocity = true;
        }

        private static ParticleSystem Puffs(Transform parent, string name, Material mat, int count, float sizeA, float sizeB,
            float lifeA, float lifeB, float speedA, float speedB, Vector3 pos, float radius, float delay = 0f, float fudge = 0f)
        {
            ParticleSystem ps = Ps(parent, name, "T_ToonPuff", 0f, 0f, fudge: fudge, pos: pos, material: mat);
            Sheet(ps, 2, false);
            var main = ps.main;
            main.startDelay = delay;
            main.startLifetime = R(lifeA, lifeB);
            main.startSize = R(sizeA, sizeB);
            main.startSpeed = R(speedA, speedB);
            main.startRotation = R(0f, 6.28f);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            Burst(ps, 0f, count);
            Drag(ps, 0.9f);
            Spin(ps, -1.2f, 1.2f);
            Grow(ps, 0f, 0.45f, 0.25f, 1f, 1f, 1.12f);
            Erode(ps, 0.3f);
            return ps;
        }

        private static void Erode(ParticleSystem ps, float hold)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.35f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, hold), new GradientAlphaKey(0f, 1f) });
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = g;
        }

        private static ParticleSystem ToonFlames(Transform parent, string name, Vector3 pos, float fudge = 0f)
        {
            ParticleSystem ps = Ps(parent, name, "T_ToonPuff", 0f, 0f, fudge: fudge, pos: pos, material: FirePuffMat);
            Sheet(ps, 2, false);
            var main = ps.main;
            main.startRotation = R(0f, 6.28f);
            Drift(ps, 0.35f, 1.2f);
            Spin(ps, -1.5f, 1.5f);
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.8f, 0.75f), 1f) },
                new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) });
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = g;
            return ps;
        }

        /* ---------- SoD 풍 불 회오리 ---------- */

        private static ParticleSystem Swirls(Transform parent, string name, int count, float sizeA, float sizeB, float life,
            Vector3 pos, bool flat, float peak, float spin = 7f, float fudge = -1f)
        {
            ParticleSystem ps = Ps(parent, name, "T_FireSwirl", 0.55f, 0.35f,
                flat ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard, fudge, pos);
            Sheet(ps, 2, false);
            var main = ps.main;
            main.startLifetime = R(life * 0.8f, life * 1.15f);
            main.startSize = R(sizeA, sizeB);
            main.startRotation = R(0f, 6.28f);
            if (count > 0)
                Burst(ps, 0f, count);
            Spin(ps, spin * 0.7f, spin * 1.2f);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.flip = new Vector3(0.5f, 0f, 0f);
            Grow(ps, 0f, 0.35f, 0.3f, 0.95f, 1f, 1.15f);
            Fade(ps, 0.4f, peak, Cool);
            return ps;
        }

        private static ParticleSystem Loop(ParticleSystem ps, float rate)
        {
            var main = ps.main;
            main.loop = true;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            return ps;
        }

        /* ---------- 폭발 (반지름 1 기준, 크기로 키움) ---------- */

        private static GameObject Explosion()
        {
            var root = new GameObject("FX_FireExplosion");
            Transform t = root.transform;
            Vector3 air = Vector3.up * 0.8f;

            Flash(t, 1.8f, 0.1f, 0.6f, air);
            Swirls(t, "SwirlFlat", 2, 2.4f, 3f, 0.5f, new Vector3(0f, 0.15f, 0f), true, 0.9f, 8f);
            Swirls(t, "SwirlUp", 2, 1.6f, 2.1f, 0.45f, air, false, 0.85f, -9f, -2f);
            Streaks(t, "Embers", 8, 5f, 10f, air);
            GroundGlow(t, "Glow", 2.8f, 0.5f, 0.35f);
            AddLight(t, new Color(1f, 0.55f, 0.18f), 2.6f, 2f, 0.4f, 1f);
            return root;
        }

        private static GameObject BlastMini()
        {
            var root = new GameObject("FX_FireBlastMini");
            Transform t = root.transform;
            Vector3 air = Vector3.up * 0.7f;
            Swirls(t, "SwirlFlat", 1, 2f, 2.4f, 0.4f, new Vector3(0f, 0.15f, 0f), true, 0.85f, 9f);
            Swirls(t, "SwirlUp", 1, 1.3f, 1.6f, 0.35f, air, false, 0.8f, -10f, -2f);
            Streaks(t, "Embers", 4, 3f, 7f, air);
            return root;
        }

        /* ---------- SoD 영상 레퍼런스: 불꽃 한 방 → 검은 그을음 → 빨간 불씨 ---------- */

        private const string SodDir = "Assets/Members/HJH/05.Data/Resources/HJH/SodFire/";

        private static readonly Color[] SootRamp =
        {
            new(0.02f, 0.015f, 0.015f, 1f), new(0.06f, 0.045f, 0.04f, 1f), new(0.12f, 0.09f, 0.08f, 1f), new(0.2f, 0.14f, 0.12f, 1f),
        };

        private static readonly Color[] SodRamp =
        {
            new(0.5f, 0.07f, 0.02f, 1f), new(1f, 0.3f, 0.04f, 1f), new(1f, 0.62f, 0.08f, 1f), new(1f, 0.92f, 0.4f, 1f),
        };

        private static readonly Color[] SodSmokeRamp =
        {
            new(0.03f, 0.025f, 0.025f, 1f), new(0.08f, 0.06f, 0.05f, 1f), new(0.16f, 0.12f, 0.1f, 1f), new(0.26f, 0.2f, 0.16f, 1f),
        };

        private static void TuneSod()
        {
            foreach (string name in new[] { "SodFlame", "SodSmoke" })
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}M_Toon_{name}.mat");
                if (mat == null)
                    continue;
                mat.SetFloat("_Soft", 0.11f);
                mat.SetFloat("_Edge", 0.07f);
                mat.SetVector("_Steps", new Vector4(0.2f, 0.46f, 0.78f, 0f));
                EditorUtility.SetDirty(mat);
            }
        }

        private static void SaveMuzzle()
        {
            var root = new GameObject("FX_SodFire_Muzzle");
            Transform t = root.transform;
            Material flame = Toon("SodFlame", "T_SodFlame", SodRamp, 1.5f, 0.05f);

            ParticleSystem body = Ps(t, "Flame", "T_ToonPuff", 0f, 0f, fudge: -2f, material: flame);
            Sheet(body, 2, false);
            var main = body.main;
            main.startLifetime = R(0.07f, 0.12f);
            main.startSize = R(0.3f, 0.5f);
            main.startSpeed = R(3f, 6f);
            main.startRotation = R(0f, 6.28f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            Burst(body, 0f, 5);
            var shape = body.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.03f;
            Grow(body, 0f, 0.6f, 0.4f, 1f, 1f, 0.7f);
            Erode(body, 0.4f);

            ParticleSystem sparks = Ps(t, "Sparks", "T_FireStreak", 1f, 0.2f, ParticleSystemRenderMode.Stretch, -3f);
            var sm = sparks.main;
            sm.startLifetime = R(0.12f, 0.22f);
            sm.startSpeed = R(8f, 14f);
            sm.startSize = R(0.05f, 0.09f);
            sm.startColor = new Color(1f, 0.65f, 0.2f, 1f);
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            Burst(sparks, 0f, 4);
            var ss = sparks.shape;
            ss.enabled = true;
            ss.shapeType = ParticleSystemShapeType.Cone;
            ss.angle = 16f;
            ss.radius = 0.02f;
            Fade(sparks, 0.5f);

            PrefabUtility.SaveAsPrefabAsset(root, SodDir + root.name + ".prefab");
            Object.DestroyImmediate(root);
        }

        private static void SaveTrail(string name, float size, float rate, float life, int sparkRate)
        {
            var root = new GameObject(name);
            Transform t = root.transform;
            Material flame = Toon("SodFlame", "T_SodFlame", SodRamp, 1.5f, 0.05f);

            ParticleSystem body = Ps(t, "Body", "T_ToonPuff", 0f, 0f, fudge: -2f, material: flame);
            Sheet(body, 2, false);
            var main = body.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = R(life * 0.8f, life * 1.2f);
            main.startSize = R(size * 0.8f, size * 1.2f);
            main.startSpeed = R(0f, 0.3f);
            main.startRotation = R(0f, 6.28f);
            var emission = body.emission;
            emission.rateOverTime = rate;
            Spin(body, -1.5f, 1.5f);
            Grow(body, 0f, 0.7f, 0.3f, 1f, 1f, 0.5f);
            Erode(body, 0.15f);

            ParticleSystem sparks = Ps(t, "Sparks", "T_FireStreak", 1f, 0.2f, ParticleSystemRenderMode.Stretch, -3f);
            var sm = sparks.main;
            sm.loop = true;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.startLifetime = R(0.15f, 0.35f);
            sm.startSpeed = R(0.5f, 2f);
            sm.startSize = R(size * 0.15f, size * 0.3f);
            sm.startColor = new Color(1f, 0.6f, 0.15f, 1f);
            var se = sparks.emission;
            se.rateOverTime = sparkRate;
            var ss = sparks.shape;
            ss.enabled = true;
            ss.shapeType = ParticleSystemShapeType.Sphere;
            ss.radius = size * 0.3f;
            Fade(sparks, 0.5f);

            PrefabUtility.SaveAsPrefabAsset(root, SodDir + name + ".prefab");
            Object.DestroyImmediate(root);
        }

        [MenuItem("HJH/TEST/SoD 불 폭발 만들기")]
        public static void BuildSod()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            Directory.CreateDirectory(SodDir);
            Directory.CreateDirectory(MatDir);
            ImportTextures();

            var root = new GameObject("FX_SodFire_Blast");
            Transform t = root.transform;
            Vector3 air = Vector3.up * 0.6f;

            Material flame = Toon("SodFlame", "T_SodFlame", SodRamp, 1.5f, 0.05f);
            Material smoke = Toon("SodSmoke", "T_ToonPuff", SodSmokeRamp, 0.4f, 0.03f);

            ParticleSystem core = Puffs(t, "Core", flame, 2, 1.8f, 2.4f, 0.1f, 0.14f, 0f, 0.4f, air, 0.15f, 0f, -3f);
            Puffs(t, "Body", flame, 7, 1.3f, 2.1f, 0.15f, 0.25f, 0.6f, 2.2f, air, 0.4f, 0f, -2f);
            Puffs(t, "Lick", flame, 5, 0.9f, 1.5f, 0.15f, 0.27f, 1.8f, 3.8f, air + Vector3.up * 0.2f, 0.35f, 0.04f, -1f);

            ParticleSystem soot = Puffs(t, "Soot", smoke, 4, 0.8f, 1.3f, 0.35f, 0.6f, 0.5f, 1.4f, air + Vector3.up * 0.3f, 0.4f, 0.12f, 3f);
            var sootMain = soot.main;
            sootMain.startColor = new Color(1f, 1f, 1f, 0.5f);
            Rise(soot, 0.3f, 0.8f);

            ParticleSystem sparks = Streaks(t, "Sparks", 10, 4f, 9f, air, 1.6f);
            var sparkShape = sparks.shape;
            sparkShape.shapeType = ParticleSystemShapeType.Cone;
            sparkShape.angle = 40f;
            sparkShape.rotation = new Vector3(-90f, 0f, 0f);
            var sparkMain = sparks.main;
            sparkMain.startColor = new Color(1f, 0.55f, 0.12f, 1f);
            sparkMain.startLifetime = R(0.35f, 0.7f);
            sparkMain.startDelay = 0.03f;

            ParticleSystem embers = Dots(t, "Embers", 14, 1.2f, 3.6f, air, 0.5f);
            var emberMain = embers.main;
            emberMain.startColor = new Color(1f, 0.4f, 0.1f, 1f);
            emberMain.startLifetime = R(0.7f, 1.3f);

            AddLight(t, new Color(1f, 0.5f, 0.15f), 3.5f, 2.4f, 0.3f, 1f);

            PrefabUtility.SaveAsPrefabAsset(root, SodDir + root.name + ".prefab");
            Object.DestroyImmediate(root);
            SaveMuzzle();
            SaveTrail("FX_SodFire_Shell", 1.1f, 45f, 0.28f, 30);
            SaveTrail("FX_SodFire_Shard", 0.4f, 60f, 0.16f, 20);
            AssetDatabase.SaveAssets();
            ApplyMaterials();
            AssetDatabase.SaveAssets();
            TuneSod();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FireFx] SoD 불 폭발 프리팹 완료: " + SodDir);
        }

        /* ---------- 몸에 붙는 불 ---------- */

        private static GameObject Aura()
        {
            var root = new GameObject("FX_FireAura");
            Transform t = root.transform;

            ParticleSystem swirl = Loop(Swirls(t, "Swirl", 0, 1.1f, 1.4f, 0.7f, Vector3.zero, false, 0.85f, 5f), 3f);
            var main = swirl.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            ParticleSystem ground = Loop(Swirls(t, "SwirlFlat", 0, 1.3f, 1.6f, 0.8f, new Vector3(0f, -1f, 0f), true, 0.7f, -4f, 0f), 1.6f);
            main = ground.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            ParticleSystem embers = Ps(t, "Embers", "T_FireEmber", 1f, 0.2f, fudge: -2f);
            main = embers.main;
            main.loop = true;
            main.startLifetime = R(0.6f, 1.1f);
            main.startSize = R(0.05f, 0.09f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = embers.emission;
            emission.rateOverTime = 2.5f;
            var shape = embers.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;
            Rise(embers, 0.7f, 1.6f);
            Grow(embers, 0f, 1f, 1f, 0f);
            Fade(embers, 0.5f);
            return root;
        }

        private static GameObject StackPop()
        {
            var root = new GameObject("FX_FireStackPop");
            Transform t = root.transform;
            Swirls(t, "Swirl", 1, 0.9f, 1.1f, 0.3f, Vector3.zero, false, 0.8f, 10f);
            Streaks(t, "Embers", 3, 2f, 4f, Vector3.zero, 0.8f);
            return root;
        }

        private static GameObject Crack()
        {
            var root = new GameObject("FX_FireCrack");
            Transform t = root.transform;
            Flash(t, 1.2f, 0.08f, 0.6f, Vector3.zero);
            Swirls(t, "Swirl", 1, 1.2f, 1.4f, 0.28f, Vector3.zero, false, 0.9f, -12f);
            Streaks(t, "Embers", 6, 3f, 7f, Vector3.zero, 0.8f);
            return root;
        }

        private static GameObject Reflux()
        {
            var root = new GameObject("FX_FireReflux");
            Transform t = root.transform;
            Swirls(t, "SwirlFlat", 2, 2f, 2.6f, 0.55f, new Vector3(0f, 0.1f, 0f), true, 0.85f, 7f);
            ParticleSystem up = Swirls(t, "SwirlUp", 2, 1.2f, 1.5f, 0.5f, Vector3.up * 0.6f, false, 0.8f, -8f);
            Rise(up, 1.2f, 2f);
            Dots(t, "Dots", 5, 0.3f, 1.4f, Vector3.up * 0.2f, 0.6f);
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
            main.startLifetime = 0.16f;
            main.startSize = 0.8f;
            main.startColor = new Color(1f, 0.6f, 0.25f, 1f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = head.emission;
            emission.rateOverTime = 20f;
            Fade(head, 0.2f, 0.9f);

            ParticleSystem swirl = Loop(Swirls(t, "Swirl", 0, 0.7f, 0.9f, 0.25f, Vector3.zero, false, 0.8f, 14f), 10f);
            main = swirl.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var ribbon = root.AddComponent<TrailRenderer>();
            ribbon.time = 0.25f;
            ribbon.minVertexDistance = 0.04f;
            ribbon.widthMultiplier = 0.4f;
            ribbon.widthCurve = Curve(0f, 1f, 0.35f, 0.7f, 1f, 0f);
            var trailColors = new Gradient();
            trailColors.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.8f, 0.35f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.08f), 0.4f), new GradientColorKey(new Color(0.6f, 0.1f, 0.04f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
            ribbon.colorGradient = trailColors;
            ribbon.sharedMaterial = Mat("T_FireCore", 0.9f, 0.2f);
            ribbon.alignment = LineAlignment.View;
            ribbon.numCapVertices = 4;
            ribbon.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ribbon.receiveShadows = false;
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
            main.startSize = 2.2f;
            main.startColor = new Color(1f, 0.45f, 0.12f, 1f);
            var emission = floorGlow.emission;
            emission.rateOverTime = 1.1f;
            Grow(floorGlow, 0f, 0.9f, 0.5f, 1f, 1f, 1f);
            Fade(floorGlow, 0.5f, 0.4f);

            ParticleSystem vortex = Loop(Swirls(t, "Vortex", 0, 1.6f, 2.2f, 0.9f, new Vector3(0f, 0.5f, 0f), false, 0.85f, 6f), 1.6f);
            main = vortex.main;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var shape = vortex.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.7f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Rise(vortex, 0.3f, 0.7f);

            ParticleSystem flat = Loop(Swirls(t, "SwirlFlat", 0, 1.8f, 2.4f, 1f, new Vector3(0f, 0.1f, 0f), true, 0.7f, -4f, 0f), 1f);
            main = flat.main;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            shape = flat.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.6f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystem embers = Ps(t, "Embers", "T_FireEmber", 1f, 0.2f, fudge: -3f);
            main = embers.main;
            main.loop = true;
            main.startLifetime = R(0.9f, 1.6f);
            main.startSize = R(0.06f, 0.11f);
            main.startSpeed = R(0.2f, 0.6f);
            main.scalingMode = ParticleSystemScalingMode.Shape;
            emission = embers.emission;
            emission.rateOverTime = 3f;
            shape = embers.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.9f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Rise(embers, 0.8f, 2.2f);
            Grow(embers, 0f, 1f, 1f, 0f);
            Fade(embers, 0.5f);
            return root;
        }
    }
}
