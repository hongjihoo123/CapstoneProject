using System.IO;
using Assets.Members.HJH._02.Scripts.UI.HealthBar;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HJH.EditorTools
{
    public static class HealthBarStyleMenu
    {
        private const string HeadBarPath = "Assets/Members/KYR/02.Prefabs/HPBar.prefab";
        private const string BossUiPath = "Assets/Members/JJH/03_Datas/02_Prefabs/UI/Boss_Health_UI_Canvas.prefab";
        private const string SpriteFolder = "Assets/Members/HJH/UI/HealthBar";
        private const string BackupFolder = "Assets/Members/HJH/Backups";

        private static readonly Color Gold = new(0.79f, 0.65f, 0.35f, 1f);
        private static readonly Color NameGold = new(0.95f, 0.87f, 0.64f, 1f);

        [MenuItem("HJH/UI/체력바 룬 프레임 적용 (머리 위 + 보스)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[HealthBarStyle] 플레이 중에는 적용하지 않습니다.");
                return;
            }

            Directory.CreateDirectory(SpriteFolder);
            Directory.CreateDirectory(BackupFolder);
            string stamp = System.DateTime.Now.ToString("MMdd_HHmm");
            File.Copy(HeadBarPath, $"{BackupFolder}/HPBar_before_rune_{stamp}.prefab.bak", true);
            File.Copy(BossUiPath, $"{BackupFolder}/Boss_Health_UI_before_rune_{stamp}.prefab.bak", true);

            Sprite frame = MakeSprite("hp_frame", 16, 16, FramePixel, new Vector4(4, 4, 4, 4));
            Sprite fill = MakeSprite("hp_fill", 4, 16, FillPixel, Vector4.zero);
            Sprite diamond = MakeSprite("hp_diamond", 32, 32, DiamondPixel, Vector4.zero);

            Edit(HeadBarPath, root => StyleHeadBar(root, frame, fill, diamond));
            Edit(BossUiPath, root => StyleBossBar(root, frame, fill, diamond));

            AssetDatabase.SaveAssets();
            Debug.Log("[HealthBarStyle] DONE");
        }

        private static void StyleHeadBar(GameObject root, Sprite frame, Sprite fill, Sprite diamond)
        {
            Transform t = root.transform;
            Image back = t.Find("Back").GetComponent<Image>();
            back.sprite = frame;
            back.type = Image.Type.Sliced;
            back.color = Color.white;
            back.pixelsPerUnitMultiplier = 1f;

            foreach (string name in new[] { "Trail", "Shield", "Fill", "HealGhost" })
            {
                Image image = t.Find(name).GetComponent<Image>();
                image.sprite = fill;
                ((RectTransform)image.transform).sizeDelta = new Vector2(-6f, -6f);
            }

            Image cap = GetOrAddImage(t, "Cap");
            cap.sprite = diamond;
            cap.color = Gold;
            Place(cap.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0f), new Vector2(15f, 15f));
            cap.transform.SetAsLastSibling();

            var view = root.GetComponent<DelayedHealthBarView>();
            var so = new SerializedObject(view);
            so.FindProperty("cap").objectReferenceValue = cap;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void StyleBossBar(GameObject root, Sprite frame, Sprite fill, Sprite diamond)
        {
            Transform panel = FindDeep(root.transform, "BossHealthUI");
            Transform bar = panel.Find("Health_Bar");
            Transform delayed = bar.Find("Delayed_Health_Slider");
            Transform health = bar.Find("Health_Slider");

            foreach (Transform slider in new[] { delayed, health })
            {
                var rect = (RectTransform)slider;
                rect.sizeDelta = new Vector2(720f, 24f);
                var area = (RectTransform)slider.Find("Fill Area");
                area.anchorMin = Vector2.zero;
                area.anchorMax = Vector2.one;
                area.offsetMin = new Vector2(4f, 4f);
                area.offsetMax = new Vector2(-4f, -4f);
                Image image = area.Find("Fill").GetComponent<Image>();
                image.sprite = fill;
                image.type = Image.Type.Simple;
            }

            delayed.Find("Fill Area/Fill").GetComponent<Image>().color = new Color(1f, 0.94f, 0.74f, 1f);
            health.Find("Fill Area/Fill").GetComponent<Image>().color = new Color(0.74f, 0.14f, 0.17f, 1f);

            var background = (RectTransform)delayed.Find("Background");
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            Image backImage = background.GetComponent<Image>();
            backImage.sprite = frame;
            backImage.type = Image.Type.Sliced;
            backImage.color = Color.white;
            backImage.pixelsPerUnitMultiplier = 0.7f;

            Image capL = GetOrAddImage(health, "CapL");
            Image capR = GetOrAddImage(health, "CapR");
            foreach ((Image cap, float x) in new[] { (capL, 0f), (capR, 1f) })
            {
                cap.sprite = diamond;
                cap.color = Gold;
                Place(cap.rectTransform, new Vector2(x, 0.5f), Vector2.zero, new Vector2(26f, 26f));
                cap.transform.SetAsLastSibling();
            }

            var name = panel.Find("Boss_Name_Text").GetComponent<TextMeshProUGUI>();
            name.color = NameGold;
            name.characterSpacing = 14f;
            name.fontSize = 34f;
            name.alignment = TextAlignmentOptions.Center;
            name.rectTransform.sizeDelta = new Vector2(400f, 50f);
            name.rectTransform.anchoredPosition = new Vector2(0f, 40f);

            foreach ((string id, float sign) in new[] { ("L", -1f), ("R", 1f) })
            {
                Image line = GetOrAddImage(panel, "NameLine" + id);
                line.sprite = null;
                line.color = new Color(Gold.r, Gold.g, Gold.b, 0.85f);
                Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(sign * 175f, 40f), new Vector2(130f, 2f));

                Image dia = GetOrAddImage(panel, "NameDia" + id);
                dia.sprite = diamond;
                dia.color = Gold;
                Place(dia.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(sign * 98f, 40f), new Vector2(13f, 13f));
            }

            Transform numberT = panel.Find("HpNumber");
            if (numberT == null)
            {
                numberT = new GameObject("HpNumber", typeof(RectTransform)).transform;
                numberT.SetParent(panel, false);
            }

            if (!numberT.TryGetComponent(out TextMeshProUGUI number))
                number = numberT.gameObject.AddComponent<TextMeshProUGUI>();
            number.font = name.font;
            number.fontSize = 18f;
            number.color = new Color(0.8f, 0.85f, 0.9f, 1f);
            number.alignment = TextAlignmentOptions.Center;
            number.raycastTarget = false;
            number.text = "0 / 0";
            Place(number.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(300f, 24f));

            if (!numberT.TryGetComponent(out BossHpNumber hp))
                hp = numberT.gameObject.AddComponent<BossHpNumber>();
            var so = new SerializedObject(hp);
            so.FindProperty("source").objectReferenceValue = health.GetComponent<Slider>();
            so.FindProperty("label").objectReferenceValue = number;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Color FramePixel(int x, int y, int w, int h)
        {
            int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(w - 1 - x, h - 1 - y));
            return d switch
            {
                0 => new Color(0.52f, 0.40f, 0.19f, 1f),
                1 => new Color(0.93f, 0.80f, 0.50f, 1f),
                2 => new Color(0.02f, 0.03f, 0.05f, 1f),
                _ => new Color(0.04f, 0.06f, 0.10f, 0.9f),
            };
        }

        private static Color FillPixel(int x, int y, int w, int h)
        {
            float v = y >= h - 4 ? 1f : y >= h - 6 ? 0.9f : y == 0 ? 0.6f : 0.8f;
            return new Color(v, v, v, 1f);
        }

        private static Color DiamondPixel(int x, int y, int w, int h)
        {
            float c = (w - 1) * 0.5f;
            float dist = Mathf.Abs(x - c) + Mathf.Abs(y - c);
            float alpha = Mathf.Clamp01(c - dist + 0.5f);
            float v = dist > c - 4f ? 1f : dist > c - 6f ? 0.45f : 0.85f;
            return new Color(v, v, v, alpha);
        }

        private static Sprite MakeSprite(string name, int w, int h, System.Func<int, int, int, int, Color> pixel, Vector4 border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, pixel(x, y, w, h));
            tex.Apply();

            string path = $"{SpriteFolder}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Image GetOrAddImage(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).transform;
                child.SetParent(parent, false);
                child.gameObject.layer = parent.gameObject.layer;
            }

            Image image = child.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }

        private static void Edit(string path, System.Action<GameObject> change)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                change(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
