using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using Assets.Members.HJH._02.Scripts.UI;
using UnityEditor;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class SkillTreeLookMenu
    {
        private const string Art = "Assets/Members/HJH/UI/Icons/SkillTree";
        private const string TreePath = "Assets/Members/HJH/05.Data/Enchant/EnchantTree_Gunner.asset";

        private static readonly Dictionary<string, string> Tabs = new()
        {
            { "평타", "pistol" }, { "패시브", "gauge" }, { "대시", "dash" }, { "기본 스킬", "shock" }, { "궁극기", "star" },
        };

        private static readonly string[] Slots = { "entry", "l", "r", "s1", "a1", "a2", "s2", "s3" };

        private static readonly string[] Branches =
        {
            "atk1:crit crit critdmg crit pistol range critdmg crit",
            "atk2:cooldown hourglass cooldown dash speed hourglass speed hourglass",
            "atk3:rapid speed bullet speed rapid double damage speed",
            "pas1:bullet crit critdmg need star gauge critdmg need",
            "pas2:pierce pierce range damage blast chain damage bullet",
            "pas3:gauge dash clock gauge move double shield need",
            "dash1:crit crit clock cooldown bullet dash cooldown critdmg",
            "dash2:hourglass move range hourglass dash shock cooldown shield",
            "dash3:element element cooldown element blast element element cooldown",
            "skill1:shock damage range crit shock range cooldown critdmg",
            "skill2:cooldown hourglass cooldown clock chain rapid cooldown hourglass",
            "skill3:mark clock damage mark crit bullet critdmg cooldown",
            "ult1:shard shard crit shard blast pierce crit critdmg",
            "ult2:need need clock need chain crit crit clock",
            "ult3:chain damage crit critdmg chainblast speed clock cooldown",
        };

        private static readonly Dictionary<string, string> Keys = new()
        {
            { "atk_key", "trigger" }, { "pas_key", "double" }, { "dash_key", "element" }, { "skill_key", "chainblast" }, { "ult_key", "star" },
        };

        private static readonly Vector2[][] Forms =
        {
            new Vector2[] { new(0, 45), new(-122, 45), new(122, 45), new(0, 165), new(-102, 285), new(102, 285), new(0, 405), new(0, 525) },
            new Vector2[] { new(0, 45), new(-112, 140), new(112, 140), new(0, 220), new(-105, 315), new(75, 385), new(0, 482), new(0, 578) },
            new Vector2[] { new(-35, 45), new(-142, 45), new(-142, 155), new(35, 170), new(-65, 295), new(128, 295), new(35, 420), new(35, 545) },
        };

        private static readonly int[][] Order =
        {
            new[] { 1, 2, 3 }, new[] { 3, 1, -3 }, new[] { 2, 3, 1 }, new[] { -3, 2, -2 }, new[] { 1, -3, 2 },
        };

        private static readonly float[] Columns = { 10f, 400f, 790f };

        [MenuItem("HJH/스킬 트리/모양 새로 입히기 (창 다시 굽기)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SkillTreeLook] 플레이 중에는 안 합니다.");
                return;
            }
            ImportArt();
            ArrangeTree();
            SkillTreeScreenMenu.Rebake();
            Debug.Log("[SkillTreeLook] 적용 완료");
        }

        public static Dictionary<string, string> NodeIcons()
        {
            var map = new Dictionary<string, string>(Keys);
            foreach (string line in Branches)
            {
                string[] parts = line.Split(':');
                string[] icons = parts[1].Split(' ');
                for (int i = 0; i < Slots.Length; i++)
                    map[parts[0] + "_" + Slots[i]] = icons[i];
            }
            return map;
        }

        public static void Dress(SkillTreeScreen screen)
        {
            screen.SetIcons(NodeIcons(), Tabs);
        }

        public static List<SkillRoute> Routes()
        {
            var routes = new List<SkillRoute>();
            foreach (string guid in AssetDatabase.FindAssets("t:SkillRoute"))
                routes.Add(AssetDatabase.LoadAssetAtPath<SkillRoute>(AssetDatabase.GUIDToAssetPath(guid)));
            return routes;
        }

        private static void ImportArt()
        {
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                if (importer.assetPath.EndsWith("fill_square.png"))
                    importer.spriteBorder = new Vector4(40f, 40f, 40f, 40f);
                importer.SaveAndReimport();
            }
        }

        private static void ArrangeTree()
        {
            var tree = AssetDatabase.LoadMainAssetAtPath(TreePath);
            var serialized = new SerializedObject(tree);
            SerializedProperty nodes = serialized.FindProperty("nodes");
            var tabNames = new List<string>(Tabs.Keys);
            for (int i = 0; i < nodes.arraySize; i++)
            {
                SerializedProperty node = nodes.GetArrayElementAtIndex(i);
                string id = node.FindPropertyRelative("id").stringValue;
                int tab = tabNames.IndexOf(node.FindPropertyRelative("tab").stringValue);
                if (tab < 0)
                    continue;

                SerializedProperty position = node.FindPropertyRelative("position");
                if (id.EndsWith("_key"))
                {
                    position.vector2Value = new Vector2(400f, 696f);
                    continue;
                }

                int split = id.IndexOf('_');
                int column = id[split - 1] - '1';
                int slot = System.Array.IndexOf(Slots, id.Substring(split + 1));
                if (column < 0 || column > 2 || slot < 0)
                    continue;

                int form = Order[tab][column];
                Vector2 offset = Forms[Mathf.Abs(form) - 1][slot];
                if (form < 0)
                    offset.x = -offset.x;
                position.vector2Value = new Vector2(Columns[column] + offset.x, offset.y);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tree);
            AssetDatabase.SaveAssets();
        }

        private const string ShotKey = "HJH.SkillTreeShots";

        [MenuItem("HJH/스킬 트리/탭별 캡처 준비 (플레이하면 저장)")]
        public static void PrepareShots() => EditorPrefs.SetBool(ShotKey, true);

        [InitializeOnLoadMethod]
        private static void HookShots()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !EditorPrefs.GetBool(ShotKey))
                    return;
                EditorPrefs.DeleteKey(ShotKey);
                System.IO.Directory.CreateDirectory("Captures/skilltree_look");
                double next = EditorApplication.timeSinceStartup + 3d;
                int step = -1;
                string[] tabs = new List<string>(Tabs.Keys).ToArray();
                string[] picks = { "atk1_s2", "pas2_a1", "dash2_entry", "skill_key", "ult1_a1" };
                EditorApplication.CallbackFunction tick = null;
                tick = () =>
                {
                    if (!EditorApplication.isPlaying)
                    {
                        EditorApplication.update -= tick;
                        return;
                    }
                    if (EditorApplication.timeSinceStartup < next)
                        return;
                    next = EditorApplication.timeSinceStartup + 1.5d;
                    var tree = AssetDatabase.LoadAssetAtPath<global::Members.KYR._01.Scripts.Enchant.So.EnchantTree>(TreePath);
                    if (step < 0)
                    {
                        SkillTreeProgress.Grant(400);
                        foreach (string id in new[] { "atk1_entry", "atk1_l", "atk1_l", "atk1_r", "atk1_r", "atk1_r", "atk1_r", "atk1_r", "atk1_s1", "atk1_s1", "atk1_a1", "atk1_s2", "atk2_entry", "atk2_s1", "pas2_entry", "pas2_s1", "pas2_a1", "ult1_entry", "ult1_s1", "ult1_a1" })
                            SkillTreeProgress.TryLearn(tree, tree.FindNode(id));
                        Object.FindFirstObjectByType<CharacterPickScreen>()?.OpenOutUpgrade();
                        step = 0;
                        return;
                    }
                    SkillTreeScreen screen = SkillTreeScreen.Current;
                    int tab = step / 2;
                    if (screen == null || tab >= tabs.Length)
                    {
                        EditorApplication.update -= tick;
                        return;
                    }
                    const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                    if (step % 2 == 0)
                    {
                        typeof(SkillTreeScreen).GetMethod("SelectTab", flags).Invoke(screen, new object[] { tabs[tab] });
                        typeof(SkillTreeScreen).GetMethod("Select", flags).Invoke(screen, new object[] { picks[tab] });
                    }
                    else
                    {
                        ScreenCapture.CaptureScreenshot($"Captures/skilltree_look/{tab + 1}.png");
                    }
                    step++;
                };
                EditorApplication.update += tick;
            };
        }
    }
}
