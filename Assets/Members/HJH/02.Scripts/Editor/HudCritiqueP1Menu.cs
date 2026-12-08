using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.UI;
using Members.JJH._02_Scripts.ElementsSystem;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HJH.EditorTools
{
    public static class HudCritiqueP1Menu
    {
        private const string Rig = "Assets/Members/HJH/05.Data/Prefab/PlayerRig.prefab";
        private const string MatFolder = "Assets/Members/HJH/05.Data/Prefab/UI/Materials";
        private const string ChipName = "KeyChip_P1";

        private static readonly Color ChipColor = new(0.03f, 0.06f, 0.09f, 0.88f);
        private static readonly Color ReadyGold = new(1f, 0.83f, 0.3f, 1f);
        private static readonly Color PassiveColor = new(0.88f, 0.84f, 1f, 1f);

        private static bool DryRun;

        [MenuItem("HJH/UI/HUD 정리 P1 (12-03) - 미리보기")]
        public static void Preview()
        {
            DryRun = true;
            try { Apply(); }
            finally { DryRun = false; }
        }

        [MenuItem("HJH/UI/진단/스킬 칸 구조 덤프")]
        public static void DumpSlot()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(Rig);
            try
            {
                var sb = new System.Text.StringBuilder();
                SkillSlotView slot = root.GetComponentInChildren<SkillSlotView>(true);
                var so = new SerializedObject(slot);
                foreach (string p in new[] { "frame", "icon", "elementBadge", "keyText", "keyIcon", "content" })
                    sb.AppendLine($"{p} -> {(so.FindProperty(p).objectReferenceValue is Component c ? Path(c.transform, slot.transform) : "null")}");
                Dump(slot.transform, 0, sb);
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Sod_Shades" || t.name == "Elements_Stack_Canvas")
                        Dump(t, 0, sb);
                System.IO.File.WriteAllText("Captures/_slot_dump.txt", sb.ToString());
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("HJH/UI/진단/HUD 부품 덤프")]
        public static void DumpHud()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(Rig);
            try
            {
                var sb = new System.Text.StringBuilder();
                foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (canvas.transform.parent != null && canvas.transform.parent.GetComponentInParent<Canvas>(true) != null)
                        continue;
                    sb.AppendLine($"== {canvas.name} mode={canvas.renderMode}");
                    DumpShallow(canvas.transform, 0, 6, sb);
                }
                System.IO.File.WriteAllText("Captures/_hud_parts.txt", sb.ToString());
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void DumpShallow(Transform t, int depth, int max, System.Text.StringBuilder sb)
        {
            var types = new List<string>();
            foreach (Component c in t.GetComponents<Component>())
                if (c != null && c is not RectTransform && c is not CanvasRenderer && c is not Transform)
                    types.Add(c is TMP_Text tx ? $"TMP('{(tx.text.Length > 20 ? tx.text.Substring(0, 20) : tx.text)}',{tx.font?.name})" : c.GetType().Name);
            bool prefab = PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject);
            sb.AppendLine($"{new string(' ', depth * 2)}{t.name}{(prefab ? " [prefab:" + System.IO.Path.GetFileNameWithoutExtension(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)) + "]" : "")}{(t.gameObject.activeSelf ? "" : " (off)")} | {string.Join(" ", types)}");
            if (depth >= max)
                return;
            foreach (Transform c in t)
                DumpShallow(c, depth + 1, max, sb);
        }

        private static string Path(Transform t, Transform stop)
        {
            string p = t.name;
            while (t != stop && t.parent != null)
            {
                t = t.parent;
                p = t.name + "/" + p;
            }
            return p;
        }

        private static void Dump(Transform t, int depth, System.Text.StringBuilder sb)
        {
            var r = (RectTransform)t;
            var parts = new List<string>();
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c is Image img) parts.Add($"Image({(img.sprite ? img.sprite.name : "none")},{img.color},en={img.enabled})");
                else if (c is TMP_Text tx) parts.Add($"TMP('{tx.text}',{tx.fontSize},auto={tx.enableAutoSizing},col={tx.color},en={tx.enabled})");
                else if (c is not RectTransform && c != null) parts.Add(c.GetType().Name);
            }
            sb.AppendLine($"{new string(' ', depth * 2)}{t.name} act={t.gameObject.activeSelf} amin={r.anchorMin} amax={r.anchorMax} piv={r.pivot} pos={r.anchoredPosition} size={r.sizeDelta} scale={r.localScale} | {string.Join(" ", parts)}");
            foreach (Transform c in t)
                Dump(c, depth + 1, sb);
        }

        [MenuItem("HJH/UI/HUD 정리 P1 (12-03)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[HUD P1] 플레이 중에는 적용하지 않습니다.");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(Rig);
            try
            {
                var log = new List<string>();
                var restore = SizeCanvases(root, log);
                FixSlots(root, log);
                FixReady(root, log);
                FixCritProgress(root, log);
                FixPassive(root, log);
                foreach (var (rect, size, scale) in restore)
                {
                    rect.sizeDelta = size;
                    rect.localScale = scale;
                }
                if (DryRun)
                {
                    Debug.Log("[HUD P1] 미리보기 (저장 안 함)\n" + string.Join("\n", log));
                    return;
                }
                PrefabUtility.SaveAsPrefabAsset(root, Rig);
                Debug.Log("[HUD P1] 완료\n" + string.Join("\n", log));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void FixSlots(GameObject root, List<string> log)
        {
            foreach (SkillSlotView slot in root.GetComponentsInChildren<SkillSlotView>(true))
            {
                var so = new SerializedObject(slot);
                var frame = so.FindProperty("frame").objectReferenceValue as Image;
                if (frame == null)
                    continue;

                float circle = so.FindProperty("circleFraction").floatValue;
                RectTransform f = SizedBasis(frame.rectTransform, (RectTransform)slot.transform);
                Rect r = f.rect;
                float box = Mathf.Min(r.width, r.height);
                if (box <= 1f)
                {
                    log.Add($"칸 {slot.name}: 크기를 못 읽어서 건너뜀 (frame {frame.rectTransform.rect.size}, slot {((RectTransform)slot.transform).rect.size})");
                    continue;
                }
                float radius = box * 0.5f * (circle > 0f ? circle : 0.84f);

                if (so.FindProperty("elementBadge").objectReferenceValue is Image badge)
                {
                    RectTransform holder = badge.transform.parent != slot.transform ? (RectTransform)badge.transform.parent : badge.rectTransform;
                    Vector2 corner = r.center + new Vector2(0.7071f, 0.7071f) * radius;
                    Vector2 oldSize = holder.rect.size;
                    Put(holder, f, corner, Vector2.one * box * 0.34f);
                    Touch(holder);
                    if (holder != badge.rectTransform && oldSize.x > 1f)
                    {
                        float k = holder.sizeDelta.x / oldSize.x;
                        RectTransform inner = badge.rectTransform;
                        inner.anchoredPosition *= k;
                        if (inner.anchorMin == inner.anchorMax)
                            inner.sizeDelta *= k;
                        Touch(inner);
                    }
                }

                Vector2 bottom = r.center + new Vector2(0f, -radius);
                var key = so.FindProperty("keyText").objectReferenceValue as TMP_Text;
                var keyIcon = so.FindProperty("keyIcon").objectReferenceValue as Image;
                Transform anchor = key != null ? key.transform : keyIcon != null ? keyIcon.transform : null;
                if (anchor == null)
                    continue;

                float fontSize = Mathf.Clamp(box * 0.19f, 13f, 18f);
                float chipHeight = fontSize + 8f;
                float chipWidth = chipHeight;
                if (key != null)
                {
                    key.enableAutoSizing = false;
                    key.fontSize = fontSize;
                    key.fontSizeMax = fontSize;
                    key.fontSizeMin = Mathf.Min(key.fontSizeMin, fontSize);
                    key.alignment = TextAlignmentOptions.Center;
                    key.textWrappingMode = TextWrappingModes.NoWrap;
                    key.color = Color.white;
                    float textWidth = key.GetPreferredValues(LongestLabel(key.text), 999f, 999f).x;
                    chipWidth = Mathf.Max(chipHeight, textWidth + 12f);
                }

                Image chip = FindOrMakeChip(anchor);
                Put(chip.rectTransform, f, bottom, new Vector2(chipWidth, chipHeight));
                Touch(chip.rectTransform);

                if (key != null)
                {
                    Put(key.rectTransform, f, bottom, new Vector2(chipWidth, chipHeight));
                    Touch(key);
                    Touch(key.rectTransform);
                }
                if (keyIcon != null)
                {
                    Put(keyIcon.rectTransform, f, bottom, Vector2.one * chipHeight * 0.8f);
                    Touch(keyIcon.rectTransform);
                }

                log.Add($"칸 {slot.name}: 기준 {f.name} {box:0}px, 배지 {box * 0.3f:0}px, 키 칩 {chipWidth:0}x{chipHeight:0}, 글자 {fontSize:0}");
            }
        }

        private static List<(RectTransform, Vector2, Vector3)> SizeCanvases(GameObject root, List<string> log)
        {
            var restore = new List<(RectTransform, Vector2, Vector3)>();
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas.transform.parent != null && canvas.transform.parent.GetComponentInParent<Canvas>(true) != null)
                    continue;
                var rect = (RectTransform)canvas.transform;
                Vector2 size = new(1920f, 1080f);
                if (canvas.TryGetComponent(out CanvasScaler scaler) && scaler.referenceResolution.x > 1f)
                    size = scaler.referenceResolution;
                restore.Add((rect, rect.sizeDelta, rect.localScale));
                rect.sizeDelta = size;
                rect.localScale = Vector3.one;
                Canvas.ForceUpdateCanvases();
                foreach (LayoutGroup group in rect.GetComponentsInChildren<LayoutGroup>(true))
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)group.transform);
                log.Add($"캔버스 {canvas.name}: 계산용 {size.x:0}x{size.y:0}");
            }
            return restore;
        }

        private static RectTransform SizedBasis(RectTransform frame, RectTransform slot)
        {
            for (RectTransform t = frame; t != null; t = t.parent as RectTransform)
            {
                if (Mathf.Min(t.rect.width, t.rect.height) > 1f)
                    return t;
                if (t == slot)
                    break;
            }
            return frame;
        }

        private static string LongestLabel(string text) => string.IsNullOrEmpty(text) || text.Length < 5 ? "Space" : text;

        private static Image FindOrMakeChip(Transform anchor)
        {
            Transform parent = anchor.parent;
            Transform found = parent.Find(ChipName);
            Image chip;
            if (found != null)
            {
                chip = found.GetComponent<Image>();
            }
            else
            {
                var go = new GameObject(ChipName, typeof(RectTransform), typeof(Image));
                go.layer = anchor.gameObject.layer;
                go.transform.SetParent(parent, false);
                chip = go.GetComponent<Image>();
            }
            chip.color = ChipColor;
            chip.raycastTarget = false;
            chip.transform.SetSiblingIndex(anchor.GetSiblingIndex());
            return chip;
        }

        private static void Put(RectTransform target, RectTransform frame, Vector2 frameLocalCenter, Vector2 frameLocalSize)
        {
            target.anchorMin = target.anchorMax = target.pivot = new Vector2(0.5f, 0.5f);
            target.position = frame.TransformPoint(frameLocalCenter);
            float scale = frame.lossyScale.x / Mathf.Max(0.0001f, target.lossyScale.x);
            target.sizeDelta = frameLocalSize * scale;
        }

        private static void FixReady(GameObject root, List<string> log)
        {
            foreach (ElementStackView view in root.GetComponentsInChildren<ElementStackView>(true))
            {
                var so = new SerializedObject(view);
                if (so.FindProperty("readyLabel").objectReferenceValue is not TMP_Text ready)
                    continue;

                ready.color = ReadyGold;
                ready.fontStyle |= FontStyles.Bold;
                Readable(ready);

                RectTransform last = LastPip(so.FindProperty("stockPips"));
                if (last != null)
                {
                    Vector3[] corners = new Vector3[4];
                    last.GetWorldCorners(corners);
                    Vector3 rightMid = (corners[2] + corners[3]) * 0.5f;
                    RectTransform rt = ready.rectTransform;
                    rt.pivot = new Vector2(0f, 0.5f);
                    rt.position = rightMid + (corners[2] - corners[1]).normalized * (10f * rt.lossyScale.x);
                    ready.alignment = TextAlignmentOptions.MidlineLeft;
                    Touch(rt);
                }
                Touch(ready);
                log.Add($"READY: 금색 + 외곽선, {(last != null ? "다이아 오른쪽으로 이동" : "다이아를 못 찾아 위치 유지")}");
            }
        }

        private static RectTransform LastPip(SerializedProperty pips)
        {
            if (pips == null || !pips.isArray)
                return null;
            for (int i = pips.arraySize - 1; i >= 0; i--)
                if (pips.GetArrayElementAtIndex(i).objectReferenceValue is Image pip)
                    return pip.rectTransform;
            return null;
        }

        private static void FixCritProgress(GameObject root, List<string> log)
        {
            foreach (UltChainHint hint in root.GetComponentsInChildren<UltChainHint>(true))
            {
                var so = new SerializedObject(hint);
                if (so.FindProperty("progressText").objectReferenceValue is not TMP_Text progress)
                    continue;

                so.FindProperty("progressColor").colorValue = new Color(0.86f, 0.9f, 0.96f, 1f);
                so.FindProperty("progressGap").floatValue = 2f;
                so.ApplyModifiedPropertiesWithoutUndo();
                Readable(progress);
                Touch(progress);
                log.Add("치명 진행도: 0일 땐 숨김(코드), 밝은색 + 외곽선");
            }
        }

        private static void FixPassive(GameObject root, List<string> log)
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.text == null || text.text.Trim() != "PASSIVE")
                    continue;
                text.color = PassiveColor;
                text.fontStyle |= FontStyles.Bold;
                Readable(text);
                Touch(text);
                log.Add($"PASSIVE 글자({text.name}): 밝은 보라 + 외곽선");
            }
        }

        private static void Readable(TMP_Text text)
        {
            Material source = text.fontSharedMaterial;
            if (source == null)
                return;
            if (source.name.EndsWith("_Readable"))
                return;

            if (!AssetDatabase.IsValidFolder(MatFolder))
                AssetDatabase.CreateFolder("Assets/Members/HJH/05.Data/Prefab/UI", "Materials");

            string path = $"{MatFolder}/{source.name}_Readable.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(source) { name = source.name + "_Readable" };
                mat.EnableKeyword("OUTLINE_ON");
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetFloat("_OutlineWidth", 0.2f);
                mat.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 1f));
                mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.75f));
                mat.SetFloat("_UnderlayOffsetX", 0f);
                mat.SetFloat("_UnderlayOffsetY", -0.6f);
                mat.SetFloat("_UnderlayDilate", 0.4f);
                mat.SetFloat("_UnderlaySoftness", 0.35f);
                AssetDatabase.CreateAsset(mat, path);
            }
            text.fontSharedMaterial = mat;
        }

        private static void Touch(Object target)
        {
            EditorUtility.SetDirty(target);
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}
