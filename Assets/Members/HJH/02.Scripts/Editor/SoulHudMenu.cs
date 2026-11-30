using System.IO;
using Assets.Members.HJH._02.Scripts.UI;
using UnityEditor;
using UnityEngine;

namespace HJH.EditorTools
{
    public static class SoulHudMenu
    {
        private const string RigPath = "Assets/Members/HJH/05.Data/Prefab/PlayerRig.prefab";
        private const string IconPath = "Assets/Members/HJH/05.Data/Resources/HJH/UI/soul_icon.png";
        private const float Gap = 120f;

        [MenuItem("HJH/UI/소울 표시 붙이기 (코인 옆)")]
        public static void Attach()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            MakeIcon();
            GameObject root = PrefabUtility.LoadPrefabContents(RigPath);
            try
            {
                GoldHud gold = root.GetComponentInChildren<GoldHud>(true);
                if (gold == null)
                {
                    Debug.LogError("[SoulHud] PlayerRig 에 GoldHud 가 없습니다.");
                    return;
                }

                SoulHud soul = root.GetComponentInChildren<SoulHud>(true);
                if (soul == null)
                {
                    var go = new GameObject("SoulHud", typeof(RectTransform));
                    soul = go.AddComponent<SoulHud>();
                }
                soul.gameObject.layer = gold.gameObject.layer;
                soul.transform.SetParent(gold.transform.parent, false);
                soul.transform.SetSiblingIndex(gold.transform.GetSiblingIndex() + 1);
                soul.BakeLayout();

                var goldRect = (RectTransform)gold.transform;
                var soulRect = (RectTransform)soul.transform;
                soulRect.anchorMin = goldRect.anchorMin;
                soulRect.anchorMax = goldRect.anchorMax;
                soulRect.pivot = goldRect.pivot;
                soulRect.sizeDelta = goldRect.sizeDelta;
                soulRect.localScale = goldRect.localScale;
                soulRect.anchoredPosition = goldRect.anchoredPosition + new Vector2(Gap, 0f);

                PrefabUtility.SaveAsPrefabAsset(root, RigPath);
                Debug.Log($"[SoulHud] 코인 옆에 소울 표시 (코인 위치 {goldRect.anchoredPosition}, 소울 {soulRect.anchoredPosition})");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void MakeIcon()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var core = new Color(1f, 0.97f, 1f);
            var mid = new Color(0.78f, 0.62f, 1f);
            var edge = new Color(0.45f, 0.25f, 0.85f);
            var outline = new Color(0.12f, 0.06f, 0.22f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float d = Flame(u, v);
                    Color c;
                    if (d < 0f)
                    {
                        float depth = Mathf.Clamp01(-d / 0.45f);
                        c = depth > 0.55f ? Color.Lerp(mid, core, (depth - 0.55f) / 0.45f) : Color.Lerp(edge, mid, depth / 0.55f);
                        c.a = 1f;
                    }
                    else if (d < 0.07f)
                    {
                        c = outline;
                        c.a = 1f;
                    }
                    else
                    {
                        float glow = Mathf.Clamp01(1f - (d - 0.07f) / 0.2f);
                        c = new Color(edge.r, edge.g, edge.b, glow * glow * 0.45f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
            File.WriteAllBytes(IconPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static float Flame(float u, float v)
        {
            const float cy = -0.3f;
            const float r = 0.52f;
            const float tip = 0.88f;
            float circle = new Vector2(u, v - cy).magnitude - r;
            if (v <= cy)
                return circle;

            float t = Mathf.Clamp01((v - cy) / (tip - cy));
            float sway = Mathf.Sin(t * 3.2f) * 0.12f * t;
            float half = r * Mathf.Pow(1f - t, 1.25f);
            float body = Mathf.Abs(u - sway) - half;
            if (v > tip)
                body = new Vector2(u - sway, v - tip).magnitude;
            return Mathf.Min(circle, body);
        }
    }
}
