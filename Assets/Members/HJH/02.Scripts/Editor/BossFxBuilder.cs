using System.IO;
using HJH.Fx;
using Assets.Members.HJH._02.Scripts.UI;
using UnityEditor;
using UnityEngine;
using Shape = UnityEngine.ParticleSystemShapeType;

namespace HJH.EditorTools
{
    public static class BossFxBuilder
    {
        private const string Folder = "Assets/Members/HJH/05.Data/Fx/Boss";
        private const string Enemy = "Assets/Members/HJH/08.Effects/Enemy";
        private const string PlayerRigPath = "Assets/Members/HJH/05.Data/Prefab/PlayerRig.prefab";

        private static readonly Color White = Color.white;
        private static readonly Color Sap = new(0.45f, 1f, 0.55f);
        private static readonly Color Spirit = new(0.55f, 1f, 0.85f);
        private static readonly Color LeafGreen = new(0.42f, 0.75f, 0.2f);
        private static readonly Color LeafOlive = new(0.75f, 0.72f, 0.22f);
        private static readonly Color Bark = new(0.55f, 0.36f, 0.2f);
        private static readonly Color BarkDark = new(0.28f, 0.19f, 0.12f);
        private static readonly Color DustTint = new(0.55f, 0.5f, 0.4f, 0.75f);
        private static readonly Color Ember = new(1f, 0.32f, 0.12f);
        private static readonly Color Rage = new(1f, 0.12f, 0.1f);
        private static readonly Color Amber = new(1f, 0.7f, 0.25f);

        private static Material _flash, _glow, _ring, _thinRing, _streak, _arc, _burst, _leaf, _chip, _dust, _crack;

        private sealed class Layer
        {
            public string Name = "Layer";
            public Material Material;
            public int Count;
            public float Rate;
            public float Delay;
            public float Duration = 1f;
            public Vector2 Life = new(0.4f, 0.6f);
            public Vector2 Speed = Vector2.zero;
            public Vector2 Size = Vector2.one;
            public Color ColorA = Color.white;
            public Color ColorB = Color.white;
            public Shape Shape = Shape.Sphere;
            public float Radius = 0.1f;
            public float Angle = 30f;
            public float Thickness = 1f;
            public float Gravity;
            public float Drag;
            public float Spin;
            public float Stretch;
            public float Noise;
            public float Rise;
            public float Orbit;
            public Vector3 Offset;
            public bool Flat;
            public bool RandomRotation;
            public AnimationCurve SizeOverLife;
            public bool FadeIn;
            public int Order;
        }

        [MenuItem("HJH/FX/보스 파티클 만들기 (프리팹 + 연결)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[BossFx] 플레이 중에는 만들지 않습니다.");
                return;
            }

            Directory.CreateDirectory(Folder + "/Materials");
            Directory.CreateDirectory(Folder + "/Prefabs");
            AssetDatabase.Refresh();
            BuildMaterials();

            GameObject splinter = Prefab("BossHit_Splinter", new[]
            {
                Flash(Amber, 2.6f),
                Chips(10, Bark, BarkDark, 6f, 12f, 0.18f, 0.42f),
                Leaves(8, LeafGreen, LeafOlive, 3f, 8f, 0.25f, 0.5f),
                Streaks(14, new Color(1f, 0.85f, 0.45f), 9f, 18f),
                Dust(5, 1.2f, 1.5f, 3f),
            });
            GameObject sap = Prefab("BossHit_Sap", new[]
            {
                Flash(Sap, 2.2f),
                Ring(Sap, 3f, 0.28f, false),
                new Layer { Name = "Drops", Material = _glow, Count = 26, Life = new(0.35f, 0.7f), Speed = new(5f, 12f), Size = new(0.12f, 0.34f),
                    ColorA = Sap, ColorB = Spirit, Gravity = 2.4f, Stretch = 0.09f, Radius = 0.25f },
                Motes(16, Spirit, 0.5f, 3f),
            });
            GameObject slash = Prefab("BossHit_Slash", new[]
            {
                new Layer { Name = "Arc", Material = _arc, Count = 2, Life = new(0.14f, 0.2f), Size = new(3.4f, 4.4f), ColorA = White, ColorB = Spirit,
                    RandomRotation = true, Spin = 500f, SizeOverLife = Grow(0.5f, 1.15f), Order = 3 },
                Flash(White, 1.7f),
                Leaves(18, LeafGreen, Sap, 5f, 11f, 0.2f, 0.45f),
                Streaks(10, White, 12f, 22f),
            });
            GameObject critical = Prefab("BossHit_Critical", new[]
            {
                Flash(new Color(1f, 0.9f, 0.6f), 5f),
                Ring(Amber, 6f, 0.35f, false),
                Ring(White, 3.5f, 0.22f, false),
                new Layer { Name = "Star", Material = _burst, Count = 3, Life = new(0.16f, 0.24f), Size = new(3.5f, 5.5f), ColorA = White, ColorB = Amber,
                    RandomRotation = true, SizeOverLife = Grow(0.4f, 1.1f), Order = 4 },
                Streaks(30, new Color(1f, 0.75f, 0.35f), 14f, 28f),
                Chips(18, Bark, BarkDark, 7f, 15f, 0.22f, 0.55f),
                Leaves(14, LeafOlive, LeafGreen, 5f, 10f, 0.3f, 0.55f),
                Dust(8, 1.8f, 2f, 5f),
            });

            GameObject breakBurst = Prefab("Boss_Break", new[]
            {
                Flash(White, 8f),
                Ring(White, 12f, 0.45f, true),
                Ring(Sap, 8f, 0.6f, true),
                Crack(7f),
                Chips(46, Bark, BarkDark, 7f, 17f, 0.3f, 0.85f),
                Leaves(60, LeafGreen, LeafOlive, 5f, 13f, 0.3f, 0.65f),
                GroundDust(34, 2.5f, 9f, 3f),
                Streaks(34, Spirit, 12f, 26f),
                Motes(40, Spirit, 1.5f, 5f),
            });

            GameObject rageBurst = Prefab("Boss_RageBurst", new[]
            {
                Flash(Ember, 10f),
                Ring(Rage, 16f, 0.6f, true),
                Ring(Amber, 10f, 0.45f, true),
                Ring(Rage, 8f, 0.5f, false),
                Crack(10f),
                Pillar(40, Ember, Amber, 3f),
                Leaves(90, Rage, new Color(0.85f, 0.4f, 0.08f), 7f, 17f, 0.3f, 0.7f),
                new Layer { Name = "Embers", Material = _glow, Count = 110, Life = new(0.8f, 1.8f), Speed = new(3f, 14f), Size = new(0.1f, 0.3f),
                    ColorA = Ember, ColorB = Amber, Radius = 1.5f, Gravity = -0.25f, Drag = 0.12f, Noise = 0.8f, Offset = new(0f, 1.5f, 0f) },
                Chips(30, BarkDark, Bark, 8f, 18f, 0.3f, 0.7f),
                GroundDust(30, 3f, 10f, 2.5f, new Color(0.35f, 0.16f, 0.12f, 0.8f)),
            });

            GameObject rageAura = Prefab("Boss_RageAura", new[]
            {
                new Layer { Name = "Embers", Material = _glow, Rate = 45f, Duration = 1f, Life = new(0.9f, 1.7f), Speed = new(0.1f, 0.6f), Size = new(0.1f, 0.28f),
                    ColorA = Ember, ColorB = Amber, Shape = Shape.Circle, Radius = 2.8f, Rise = 2.4f, Noise = 0.5f },
                new Layer { Name = "Smoke", Material = _dust, Rate = 9f, Life = new(1.1f, 1.8f), Size = new(1.4f, 2.8f), ColorA = new(0.3f, 0.04f, 0.04f, 0.55f),
                    ColorB = new(0.12f, 0.02f, 0.02f, 0.45f), Shape = Shape.Circle, Radius = 2.2f, Rise = 1.1f, Spin = 40f, RandomRotation = true, FadeIn = true,
                    SizeOverLife = Grow(0.6f, 1.4f) },
                new Layer { Name = "Orbit", Material = _leaf, Rate = 14f, Life = new(1.4f, 2.2f), Size = new(0.25f, 0.5f), ColorA = Rage, ColorB = Ember,
                    Shape = Shape.Circle, Radius = 3.4f, Thickness = 0.1f, Rise = 1.2f, Orbit = 2.6f, Spin = 220f, RandomRotation = true, FadeIn = true,
                    Offset = new(0f, 0.6f, 0f) },
                new Layer { Name = "Sparks", Material = _streak, Rate = 18f, Life = new(0.25f, 0.5f), Speed = new(4f, 8f), Size = new(0.1f, 0.2f),
                    ColorA = Amber, ColorB = Ember, Radius = 2f, Stretch = 0.12f, Offset = new(0f, 2f, 0f) },
            }, true);

            GameObject popLeaf = Prefab("Boss_DeathPop_Leaf", new[]
            {
                Flash(Sap, 4f), Ring(Sap, 4.5f, 0.3f, false),
                Leaves(30, LeafGreen, LeafOlive, 5f, 12f, 0.3f, 0.65f), Chips(12, Bark, BarkDark, 5f, 11f, 0.2f, 0.5f), Motes(18, Spirit, 0.8f, 4f),
            });
            GameObject popSpirit = Prefab("Boss_DeathPop_Spirit", new[]
            {
                Flash(Spirit, 4.5f),
                new Layer { Name = "Rays", Material = _streak, Count = 16, Life = new(0.2f, 0.35f), Speed = new(10f, 20f), Size = new(0.35f, 0.7f),
                    ColorA = White, ColorB = Spirit, Radius = 0.3f, Stretch = 0.2f, Order = 2 },
                Motes(36, Spirit, 1f, 6f), Dust(6, 2f, 2f, 5f),
            });
            GameObject popWood = Prefab("Boss_DeathPop_Wood", new[]
            {
                Flash(Amber, 3.5f), Ring(Amber, 3.5f, 0.28f, false),
                Chips(28, Bark, BarkDark, 7f, 16f, 0.3f, 0.75f), Dust(10, 2.2f, 2f, 6f), Streaks(16, Amber, 10f, 20f),
            });

            GameObject finale = Prefab("Boss_DeathFinale", new[]
            {
                Flash(White, 18f),
                Ring(White, 14f, 0.5f, true),
                Ring(Sap, 22f, 0.9f, true),
                Ring(Spirit, 30f, 1.4f, true),
                Ring(White, 12f, 0.6f, false),
                Crack(12f),
                Pillar(90, White, Spirit, 4f),
                Chips(80, Bark, BarkDark, 9f, 24f, 0.35f, 1f),
                Leaves(180, LeafGreen, LeafOlive, 6f, 22f, 0.35f, 0.8f),
                Streaks(70, Spirit, 18f, 40f),
                GroundDust(60, 5f, 16f, 4f),
                new Layer { Name = "Spirits", Material = _glow, Count = 160, Life = new(1.8f, 3.5f), Speed = new(0.5f, 6f), Size = new(0.15f, 0.55f),
                    ColorA = Spirit, ColorB = White, Radius = 3f, Gravity = -0.35f, Drag = 0.08f, Noise = 1.2f, Offset = new(0f, 2f, 0f), Order = 3 },
                new Layer { Name = "SlowLeaves", Material = _leaf, Count = 70, Delay = 0.3f, Life = new(2.5f, 4f), Speed = new(0f, 1f), Size = new(0.3f, 0.6f),
                    ColorA = Sap, ColorB = LeafOlive, Radius = 7f, Gravity = 0.18f, Noise = 1.3f, Spin = 180f, RandomRotation = true, FadeIn = true,
                    Offset = new(0f, 6f, 0f) },
            });

            GameObject awaken = Prefab("Boss_AwakenAura", new[]
            {
                new Layer { Name = "Spores", Material = _glow, Rate = 40f, Life = new(2f, 3.4f), Speed = new(0f, 0.3f), Size = new(0.07f, 0.26f),
                    ColorA = Spirit, ColorB = Sap, Shape = Shape.Circle, Radius = 7f, Rise = 1.1f, Noise = 0.6f, FadeIn = true },
                new Layer { Name = "FallingLeaves", Material = _leaf, Rate = 16f, Life = new(2.8f, 4f), Size = new(0.25f, 0.55f), ColorA = LeafGreen,
                    ColorB = LeafOlive, Radius = 8f, Gravity = 0.14f, Noise = 1.1f, Spin = 160f, RandomRotation = true, FadeIn = true, Offset = new(0f, 7f, 0f) },
                new Layer { Name = "Mist", Material = _dust, Rate = 6f, Life = new(2.5f, 3.5f), Size = new(2.5f, 5f), ColorA = new(0.2f, 0.5f, 0.42f, 0.3f),
                    ColorB = new(0.1f, 0.3f, 0.3f, 0.22f), Shape = Shape.Circle, Radius = 6f, Rise = 0.25f, Spin = 20f, RandomRotation = true, FadeIn = true },
            }, true);

            GameObject rumble = Prefab("Boss_Rumble", new[]
            {
                Crack(4f),
                GroundDust(18, 1.5f, 4f, 1.8f),
                Chips(14, BarkDark, Bark, 4f, 10f, 0.2f, 0.55f, 70f),
                Motes(14, Sap, 1f, 3f),
            });
            GameObject charge = Prefab("Boss_RoarCharge", new[]
            {
                new Layer { Name = "Gather", Material = _streak, Rate = 90f, Duration = 0.9f, Life = new(0.4f, 0.55f), Speed = new(-15f, -11f), Size = new(0.12f, 0.3f),
                    ColorA = Spirit, ColorB = Sap, Radius = 7f, Thickness = 0.05f, Stretch = 0.1f, FadeIn = true },
                new Layer { Name = "Core", Material = _glow, Count = 1, Life = new(1f, 1f), Size = new(5f, 5f), ColorA = new(0.4f, 1f, 0.7f, 0.8f),
                    ColorB = new(0.4f, 1f, 0.7f, 0.8f), SizeOverLife = Grow(0.1f, 1.2f), FadeIn = true },
            });
            GameObject roar = Prefab("Boss_Roar", new[]
            {
                Flash(Spirit, 9f),
                Ring(White, 14f, 0.5f, true),
                new Layer { Name = "Waves", Material = _ring, Count = 1, Delay = 0.18f, Life = new(0.7f, 0.7f), Size = new(24f, 24f), ColorA = Sap, ColorB = Sap,
                    Flat = true, RandomRotation = true, SizeOverLife = Grow(0.05f, 1f) },
                new Layer { Name = "Waves2", Material = _ring, Count = 1, Delay = 0.38f, Life = new(0.8f, 0.8f), Size = new(30f, 30f), ColorA = Spirit, ColorB = Spirit,
                    Flat = true, RandomRotation = true, SizeOverLife = Grow(0.05f, 1f) },
                Leaves(75, LeafGreen, LeafOlive, 9f, 22f, 0.3f, 0.65f),
                GroundDust(32, 6f, 18f, 2.4f),
                Streaks(50, Spirit, 16f, 34f),
                Motes(60, Sap, 2f, 9f),
            });

            var vine = AssetDatabase.LoadAssetAtPath<GameObject>(Enemy + "/Prefabs/FX_Boss_VineEruption.prefab");

            string setPath = Folder + "/BossFxSet.asset";
            var set = AssetDatabase.LoadAssetAtPath<BossFxSet>(setPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<BossFxSet>();
                AssetDatabase.CreateAsset(set, setPath);
            }
            set.hits = new[] { splinter, sap, slash };
            set.criticalHit = critical;
            set.breakBurst = breakBurst;
            set.rageBurst = rageBurst;
            set.rageAura = rageAura;
            set.rootEruption = vine;
            set.deathPops = new[] { popLeaf, popSpirit, popWood };
            set.deathFinale = finale;
            set.awakenAura = awaken;
            set.awakenStop = 8.6f;
            set.intro = new[]
            {
                Cue(0.7f, rumble, 1f, 0, 0f, 0.15f),
                Cue(2.2f, rumble, 0.8f, 5, 5f, 0.2f),
                Cue(3.8f, vine, 0.55f, 3, 7.5f, 0.3f),
                Cue(5.2f, rumble, 1.3f, 6, 4f, 0.35f),
                Cue(6.7f, charge, 1f, 0, 0f, 0.1f, 2.5f),
                Cue(7.75f, roar, 1f, 0, 0f, 0.9f),
                Cue(7.8f, vine, 0.7f, 5, 8.5f, 0f),
                Cue(8.5f, breakBurst, 0.55f, 0, 0f, 0.45f),
            };
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();

            Wire(set);
            Debug.Log("[BossFx] DONE");
        }

        private static BossFxSet.Cue Cue(float time, GameObject prefab, float scale, int ring, float radius, float shake, float height = 0f) =>
            new() { time = time, prefab = prefab, scale = scale, ringCount = ring, ringRadius = radius, shake = shake, offset = new Vector3(0f, height, 0f) };

        private static void Wire(BossFxSet set)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerRigPath);
            try
            {
                foreach (Component target in new Component[] { root.GetComponentInChildren<BossFightFx>(true), root.GetComponentInChildren<BossClearOverlay>(true) })
                {
                    var so = new SerializedObject(target);
                    so.FindProperty("effects").objectReferenceValue = set;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, PlayerRigPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildMaterials()
        {
            _flash = Mat("Flash", "T_E_Flash", 3f, 1f);
            _glow = Mat("Glow", "T_E_Glow", 2.6f, 0.9f);
            _ring = Mat("Ring", "T_E_ShockBreak", 2.2f, 0.85f);
            _thinRing = Mat("ThinRing", "T_E_Ring", 2.4f, 0.9f);
            _streak = Mat("Streak", "T_E_Trail", 2.8f, 0.9f);
            _arc = Mat("Arc", "T_E_Arc", 2.8f, 0.85f);
            _burst = Mat("Burst", "T_E_Burst", 2.2f, 0.8f);
            _leaf = Mat("Leaf", "T_E_Leaf", 1.25f, 0f, 0.55f);
            _chip = Mat("Chip", "T_E_Chip", 1.1f, 0f, 0.5f);
            _dust = Mat("Dust", "T_E_Puff", 1f, 0f, 0.6f);
            _crack = Mat("Crack", "T_E_Crack", 1f, 0f, 0.35f);
        }

        private static Material Mat(string name, string texture, float intensity, float additive, float shadow = 1f)
        {
            string path = $"{Folder}/Materials/M_Boss_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("HJH/FX/EnemyParticle"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Enemy}/Textures/{texture}.png"));
            material.SetColor("_Color", new Color(intensity, intensity, intensity, 1f));
            float low = intensity * shadow;
            material.SetColor("_ShadowColor", new Color(low, low, low, 1f));
            material.SetFloat("_Additive", additive);
            material.SetFloat("_SoftDistance", name is "Ring" or "ThinRing" or "Crack" ? 0f : 0.4f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static AnimationCurve Grow(float from, float to) =>
            new(new Keyframe(0f, from, 0f, (to - from) * 2.5f), new Keyframe(1f, to, 0f, 0f));

        private static Layer Flash(Color color, float size) => new()
        {
            Name = "Flash", Material = _flash, Count = 1, Life = new(0.12f, 0.16f), Size = new(size, size), ColorA = color, ColorB = color,
            RandomRotation = true, SizeOverLife = Grow(0.55f, 1.15f), Order = 5,
        };

        private static Layer Ring(Color color, float size, float life, bool flat) => new()
        {
            Name = flat ? "GroundRing" : "Ring", Material = flat ? _ring : _thinRing, Count = 1, Life = new(life, life), Size = new(size, size),
            ColorA = color, ColorB = color, Flat = flat, RandomRotation = true, SizeOverLife = Grow(0.08f, 1f),
            Offset = flat ? new Vector3(0f, 0.08f, 0f) : Vector3.zero,
        };

        private static Layer Crack(float size) => new()
        {
            Name = "Crack", Material = _crack, Count = 1, Life = new(2.2f, 2.2f), Size = new(size, size), ColorA = new(0.08f, 0.07f, 0.05f, 0.9f),
            ColorB = new(0.08f, 0.07f, 0.05f, 0.9f), Flat = true, RandomRotation = true, SizeOverLife = Grow(0.75f, 1f), Offset = new(0f, 0.05f, 0f),
            Order = -2,
        };

        private static Layer Chips(int count, Color a, Color b, float speedMin, float speedMax, float sizeMin, float sizeMax, float angle = -1f) => new()
        {
            Name = "Chips", Material = _chip, Count = count, Life = new(0.6f, 1.2f), Speed = new(speedMin, speedMax), Size = new(sizeMin, sizeMax),
            ColorA = a, ColorB = b, Radius = 0.3f, Gravity = 2.6f, Drag = 0.06f, Spin = 560f, RandomRotation = true,
            Shape = angle > 0f ? Shape.Cone : Shape.Sphere, Angle = angle,
        };

        private static Layer Leaves(int count, Color a, Color b, float speedMin, float speedMax, float sizeMin, float sizeMax) => new()
        {
            Name = "Leaves", Material = _leaf, Count = count, Life = new(0.9f, 1.9f), Speed = new(speedMin, speedMax), Size = new(sizeMin, sizeMax),
            ColorA = a, ColorB = b, Radius = 0.6f, Gravity = 0.55f, Drag = 0.16f, Spin = 420f, Noise = 0.9f, RandomRotation = true, Order = 1,
        };

        private static Layer Streaks(int count, Color color, float speedMin, float speedMax) => new()
        {
            Name = "Streaks", Material = _streak, Count = count, Life = new(0.14f, 0.34f), Speed = new(speedMin, speedMax), Size = new(0.1f, 0.26f),
            ColorA = color, ColorB = Color.white, Radius = 0.35f, Stretch = 0.12f, Drag = 0.08f, Order = 2,
        };

        private static Layer Motes(int count, Color color, float speedMin, float speedMax) => new()
        {
            Name = "Motes", Material = _glow, Count = count, Life = new(0.5f, 1.3f), Speed = new(speedMin, speedMax), Size = new(0.08f, 0.24f),
            ColorA = color, ColorB = Color.white, Radius = 0.5f, Gravity = -0.15f, Drag = 0.1f, Noise = 0.7f, Order = 2,
        };

        private static Layer Dust(int count, float size, float speedMin, float speedMax) => new()
        {
            Name = "Dust", Material = _dust, Count = count, Life = new(0.45f, 0.9f), Speed = new(speedMin, speedMax), Size = new(size * 0.6f, size),
            ColorA = DustTint, ColorB = new(0.35f, 0.32f, 0.26f, 0.6f), Radius = 0.4f, Drag = 0.2f, Spin = 60f, RandomRotation = true,
            SizeOverLife = Grow(0.5f, 1.3f), Order = -1,
        };

        private static Layer GroundDust(int count, float speedMin, float speedMax, float size, Color? tint = null) => new()
        {
            Name = "GroundDust", Material = _dust, Count = count, Life = new(0.6f, 1.2f), Speed = new(speedMin, speedMax), Size = new(size * 0.6f, size),
            ColorA = tint ?? DustTint, ColorB = tint ?? new Color(0.3f, 0.34f, 0.28f, 0.55f), Shape = Shape.Circle, Radius = 1.2f, Thickness = 0.2f,
            Drag = 0.2f, Spin = 50f, RandomRotation = true, SizeOverLife = Grow(0.4f, 1.4f), Offset = new(0f, 0.4f, 0f), Order = -1,
        };

        private static Layer Pillar(int count, Color a, Color b, float radius) => new()
        {
            Name = "Pillar", Material = _streak, Count = count, Life = new(0.35f, 0.8f), Speed = new(10f, 30f), Size = new(0.25f, 0.7f),
            ColorA = a, ColorB = b, Shape = Shape.Cone, Angle = 4f, Radius = radius, Stretch = 0.14f, Drag = 0.06f, Order = 2,
        };

        private static GameObject Prefab(string name, Layer[] layers, bool loop = false)
        {
            var root = new GameObject(name);
            try
            {
                foreach (Layer layer in layers)
                    Add(root.transform, layer, loop);
                return PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/Prefabs/{name}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void Add(Transform root, Layer layer, bool loop)
        {
            var go = new GameObject(layer.Name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = layer.Offset;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            bool continuous = layer.Rate > 0f;
            ParticleSystem.MainModule main = system.main;
            main.duration = Mathf.Max(0.05f, layer.Duration);
            main.loop = loop && continuous;
            main.startDelay = layer.Delay;
            main.startLifetime = new ParticleSystem.MinMaxCurve(layer.Life.x, layer.Life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(layer.Speed.x, layer.Speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(layer.Size.x, layer.Size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(layer.ColorA, layer.ColorB);
            main.gravityModifier = layer.Gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 600;
            if (layer.RandomRotation)
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = layer.Rate;
            if (layer.Count > 0)
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)layer.Count) });

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = layer.Shape;
            shape.radius = Mathf.Max(0.01f, layer.Radius);
            shape.radiusThickness = layer.Thickness;
            if (layer.Shape == Shape.Cone)
            {
                shape.angle = layer.Angle;
                shape.rotation = new Vector3(-90f, 0f, 0f);
            }
            else if (layer.Shape == Shape.Circle)
            {
                shape.rotation = new Vector3(-90f, 0f, 0f);
            }

            if (layer.Drag > 0f)
            {
                ParticleSystem.LimitVelocityOverLifetimeModule limit = system.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.limit = 0.5f;
                limit.dampen = layer.Drag;
            }

            if (layer.Rise != 0f || layer.Orbit != 0f)
            {
                ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                velocity.y = new ParticleSystem.MinMaxCurve(layer.Rise * 0.7f, layer.Rise * 1.3f);
                velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                velocity.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                velocity.orbitalY = new ParticleSystem.MinMaxCurve(layer.Orbit * 0.7f, layer.Orbit * 1.2f);
                velocity.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            }

            if (layer.Noise > 0f)
            {
                ParticleSystem.NoiseModule noise = system.noise;
                noise.enabled = true;
                noise.strength = layer.Noise;
                noise.frequency = 0.45f;
                noise.scrollSpeed = 0.3f;
            }

            if (layer.Spin > 0f)
            {
                ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
                spin.enabled = true;
                spin.z = new ParticleSystem.MinMaxCurve(-layer.Spin * Mathf.Deg2Rad, layer.Spin * Mathf.Deg2Rad);
            }

            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                layer.FadeIn
                    ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) }
                    : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, layer.SizeOverLife ?? new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.85f), new Keyframe(1f, 0.35f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = layer.Material;
            renderer.sortingOrder = layer.Order;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = 3f;
            if (layer.Flat)
            {
                renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            }
            else if (layer.Stretch > 0f)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = layer.Stretch;
                renderer.lengthScale = 1.6f;
            }
        }
    }
}
