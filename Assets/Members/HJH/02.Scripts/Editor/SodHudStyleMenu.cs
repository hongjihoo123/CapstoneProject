using System;
using System.Collections.Generic;
using System.IO;
using Assets.Members.HJH._02.Scripts.UI;
using Members.JJH._02_Scripts.ElementsSystem;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HJH.EditorTools
{
    public static class SodHudStyleMenu
    {
        private const string Rig = "Assets/Members/HJH/05.Data/Prefab/PlayerRig.prefab";
        private const string SpriteDir = "Assets/Members/HJH/05.Data/Resources/HJH/UI/Sod";
        private const string FontDir = "Assets/Members/HJH/05.Data/Fonts";
        private const string FontTtf = FontDir + "/NotoSerifKR-VF.ttf";
        private const string FontAssetPath = FontDir + "/NotoSerifKR SDF.asset";
        private const string ShadowMatPath = FontDir + "/NotoSerifKR SDF Shadow.mat";

        private static readonly Color Plate = Hex("1b1913");
        private static readonly Color Line = new(176 / 255f, 141 / 255f, 87 / 255f, 0.6f);
        private static readonly Color Silver = Hex("b08d57");
        private static readonly Color Ink = Hex("ece1c6");
        private static readonly Color Sub = Hex("a99c80");
        private static readonly Color Accent = Hex("a9c46c");
        private static readonly Color Coin = Hex("d9b25a");
        private static readonly Color Blood = Hex("a8463a");

        private static TMP_FontAsset _font;
        private static Material _shadow;
        private static readonly Dictionary<string, Sprite> Sprites = new();

        [MenuItem("HJH/UI/SoD 스타일 HUD 적용 (12-03)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SoD HUD] 플레이 중에는 적용하지 않습니다.");
                return;
            }

            MakeSprites();
            MakeFont();

            GameObject root = PrefabUtility.LoadPrefabContents(Rig);
            var log = new List<string>();
            var restore = new List<(RectTransform, Vector2, Vector3)>();
            try
            {
                SizeCanvases(root, restore);
                Transform hud = Find(root.transform, "HUD_Canvas");
                Transform combo = Find(root.transform, "Elements_Stack_Canvas");

                Step(log, "글꼴", () => Fonts(hud, combo));
                Step(log, "그늘", () => Shades(hud, combo));
                Step(log, "타이머", () => Timer(Find(hud, "StageTimerHud")));
                Step(log, "목표", () => Quest(Find(hud, "KillQuestHud")));
                Step(log, "미니맵", () => Minimap(Find(hud, "MiniMapFrame")));
                Step(log, "능력치", () => Stats(Find(hud, "StatsMiniHud")));
                Step(log, "체력", () => Vitals(hud));
                Step(log, "버프", () => Buffs(Find(hud, "ComboBuffBar")));
                Step(log, "스킬", () => Skills(Find(hud, "SkillBar")));
                Step(log, "콤보 입력", () => ComboInput(combo));
                Step(log, "콤보 리스트", () => ComboList(Find(combo, "ComboList")));

                foreach (var (rect, size, scale) in restore)
                {
                    rect.sizeDelta = size;
                    rect.localScale = scale;
                }
                PrefabUtility.SaveAsPrefabAsset(root, Rig);
                Debug.Log("[SoD HUD] 완료\n" + string.Join("\n", log));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Step(List<string> log, string name, Action act)
        {
            try
            {
                act();
                log.Add($"OK  {name}");
            }
            catch (Exception e)
            {
                log.Add($"ERR {name}: {e.Message}");
                Debug.LogException(e);
            }
        }

        // ---------- parts ----------

        private static void Fonts(params Transform[] roots)
        {
            foreach (Transform root in roots)
            {
                if (root == null)
                    continue;
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    text.font = _font;
                    text.fontSharedMaterial = _shadow;
                    text.characterSpacing = 0f;
                    Dirty(text);
                }
            }
        }

        private static void Shades(Transform hud, Transform combo)
        {
            foreach (string old in new[] { "Sod_Shade_TL", "Sod_Shade_BL", "Sod_Shade_BR", "Sod_Shade_BC", "Sod_Shades" })
                if (hud.Find(old) is Transform stale)
                    Object.DestroyImmediate(stale.gameObject);

            if (combo != null && combo.Find("Sod_Shades") is Transform layer)
                Object.DestroyImmediate(layer.gameObject);
        }

        private static void Timer(Transform timer)
        {
            var rect = (RectTransform)timer;
            Place(rect, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(380f, 48f), new Vector2(0.5f, 1f));

            Image back = Ensure<Image>(timer, "Sod_Back");
            back.sprite = S("plate");
            back.type = Image.Type.Sliced;
            back.color = Color.white;
            back.raycastTarget = false;
            Stretch(back.rectTransform);
            back.transform.SetSiblingIndex(0);

            if (timer.Find("Sod_Underline") is Transform under)
                Object.DestroyImmediate(under.gameObject);

            var time = Find(timer, "Time").GetComponent<TMP_Text>();
            time.fontSize = 27f;
            time.fontStyle = FontStyles.Normal;
            time.color = Ink;
            time.richText = true;
            Place(time.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-14f, 0f), new Vector2(170f, 48f), new Vector2(1f, 0.5f));

            var divider = Find(timer, "Divider").GetComponent<Image>();
            divider.color = Line;
            Place(divider.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1f, 20f));

            var stage = Find(timer, "Stage").GetComponent<TMP_Text>();
            stage.fontSize = 18f;
            stage.color = Ink;
            Place(stage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(170f, 48f), new Vector2(0f, 0.5f));

            SetField(timer.GetComponent<StageTimerHud>(), "showHundredths", p => p.boolValue = true);
            DirtyAll(timer);
        }

        private static void Quest(Transform quest)
        {
            var rect = (RectTransform)quest;
            Place(rect, new Vector2(1f, 1f), new Vector2(-9f, -262f), new Vector2(370f, 92f), new Vector2(1f, 1f));

            var panel = Find(quest, "Panel").GetComponent<Image>();
            panel.sprite = S("plate");
            panel.type = Image.Type.Sliced;
            panel.color = Color.white;

            Find(quest, "Icon").gameObject.SetActive(false);

            var tag = Style(quest, "Tag", 14f, Accent, FontStyles.Bold);
            Place(tag.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(40f, 24f), new Vector2(0f, 1f));
            var title = Style(quest, "Title", 16f, Ink, FontStyles.Normal);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(60f, -12f), new Vector2(210f, 24f), new Vector2(0f, 1f));
            var count = Style(quest, "Count", 16f, Ink, FontStyles.Normal);
            Place(count.rectTransform, new Vector2(1f, 1f), new Vector2(-18f, -12f), new Vector2(90f, 24f), new Vector2(1f, 1f));
            var desc = Style(quest, "Description", 13f, Sub, FontStyles.Italic);
            Place(desc.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -38f), new Vector2(334f, 20f), new Vector2(0f, 1f));

            var barBack = Find(quest, "BarBack").GetComponent<Image>();
            barBack.color = new Color(Silver.r, Silver.g, Silver.b, 0.15f);
            Place(barBack.rectTransform, new Vector2(0f, 0f), new Vector2(18f, 14f), new Vector2(334f, 2f), new Vector2(0f, 0f));
            if (barBack.transform.childCount > 0 && barBack.transform.GetChild(0).TryGetComponent(out Image bar))
                bar.color = Accent;
            DirtyAll(quest);
        }

        private static void Minimap(Transform frame)
        {
            var image = frame.GetComponent<Image>();
            image.sprite = S("minimap_ring");
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;

            TMP_Text north = EnsureText(frame, "Sod_N", "N", 12f, Silver, FontStyles.Bold);
            north.alignment = TextAlignmentOptions.Center;
            Place(north.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(30f, 18f), new Vector2(0.5f, 1f));
            DirtyAll(frame);
        }

        private static void Stats(Transform stats)
        {
            var rect = (RectTransform)stats;
            rect.sizeDelta = new Vector2(256f, rect.sizeDelta.y);

            Off(stats, "Glow");
            Transform header = Find(stats, "Header");
            Off(header, "Eye");
            var title = Style(header, "Title", 16f, Ink, FontStyles.Bold);
            title.text = "능력치";
            title.alignment = TextAlignmentOptions.MidlineLeft;
            Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 2f), new Vector2(80f, 26f), new Vector2(0f, 0.5f));
            KeyChip(header, "Sod_Key", "Ctrl", new Vector2(0f, 0.5f), new Vector2(title.GetPreferredValues("능력치").x + 10f, 2f), new Vector2(0f, 0.5f), 20f);

            var line = Find(header, "Line").GetComponent<Image>();
            line.sprite = null;
            line.type = Image.Type.Simple;
            line.color = Line;
            Place(line.rectTransform, new Vector2(0f, 0f), Vector2.zero, new Vector2(256f, 1f), new Vector2(0f, 0f));

            foreach (Transform row in stats)
            {
                if (!row.name.StartsWith("Row_"))
                    continue;
                Off(row, "Bullet");
                var label = Style(row, "Label", 14f, Hex("d6cbb0"), FontStyles.Normal);
                RectTransform lr = label.rectTransform;
                if (Mathf.Approximately(lr.anchorMin.x, lr.anchorMax.x))
                    lr.anchoredPosition = new Vector2(lr.pivot.x * lr.sizeDelta.x, lr.anchoredPosition.y);
                else
                    lr.offsetMin = new Vector2(0f, lr.offsetMin.y);
                Style(row, "Value", 14f, Ink, FontStyles.Normal);
                if (row.TryGetComponent(out LayoutElement el))
                    el.preferredHeight = el.minHeight = 28f;
            }

            Transform hint = Find(stats, "Hint");
            if (hint != null && hint.GetComponentInChildren<TMP_Text>(true) is TMP_Text h)
                h.text = string.Empty;
            DirtyAll(stats);
        }

        private static void Vitals(Transform hud)
        {
            Transform hp = Find(hud, "PlayerHpHud");
            Place((RectTransform)hp, new Vector2(0f, 0f), new Vector2(40f, 58f), new Vector2(380f, 20f), new Vector2(0f, 0f));

            var back = Find(hp, "Back").GetComponent<Image>();
            back.sprite = S("solid");
            back.type = Image.Type.Simple;
            back.color = new Color(Plate.r, Plate.g, Plate.b, 0.9f);
            var trail = Find(hp, "Trail").GetComponent<Image>();
            trail.sprite = S("solid");
            trail.color = new Color(Ink.r, Ink.g, Ink.b, 0.45f);
            var fill = Find(hp, "Fill").GetComponent<Image>();
            fill.sprite = S("solid");
            fill.color = Blood;
            foreach (Image bar in new[] { trail, fill })
                Stretch(bar.rectTransform, 3f);
            var frame = Find(hp, "Frame").GetComponent<Image>();
            frame.sprite = S("frame");
            frame.type = Image.Type.Sliced;
            frame.color = Silver;

            Transform ticks = Ensure<RectTransform>(hp, "Sod_Ticks");
            Stretch((RectTransform)ticks, 3f);
            ticks.SetSiblingIndex(frame.transform.GetSiblingIndex());
            for (int i = 1; i < 10; i++)
            {
                Image tick = Ensure<Image>(ticks, "Tick" + i);
                tick.color = new Color(Plate.r, Plate.g, Plate.b, 0.7f);
                tick.raycastTarget = false;
                var r = tick.rectTransform;
                r.anchorMin = new Vector2(i / 10f, 0f);
                r.anchorMax = new Vector2(i / 10f, 1f);
                r.pivot = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = Vector2.zero;
                r.sizeDelta = new Vector2(1f, 0f);
            }

            var label = Style(hp, "Label", 28f, Ink, FontStyles.Bold);
            label.alignment = TextAlignmentOptions.BottomLeft;
            label.enableAutoSizing = false;
            Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 6f), new Vector2(300f, 40f), new Vector2(0f, 0f));
            SetField(hp.GetComponent<PlayerHpHud>(), "splitMax", p => p.boolValue = true);
            DirtyAll(hp);

            Money(Find(hud, "GoldHud"), new Vector2(40f, 34f), "coin");
            Money(Find(hud, "SoulHud"), new Vector2(100f, 34f), "soul");
        }

        private static void Money(Transform money, Vector2 pos, string sprite)
        {
            if (money == null)
                return;
            Place((RectTransform)money, new Vector2(0f, 0f), pos, new Vector2(56f, 22f), new Vector2(0f, 0.5f));
            Transform pop = Find(money, "Pop");
            Stretch((RectTransform)pop);
            var icon = Find(pop, "Icon").GetComponent<Image>();
            icon.sprite = S(sprite);
            icon.color = Color.white;
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, sprite == "coin" ? new Vector2(13f, 13f) : new Vector2(11f, 14f), new Vector2(0f, 0.5f));
            var text = Style(pop, "Text", 16f, Ink, FontStyles.Normal);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(40f, 22f), new Vector2(0f, 0.5f));
            DirtyAll(money);
        }

        private static void Buffs(Transform bar)
        {
            Place((RectTransform)bar, new Vector2(0f, 0f), new Vector2(40f, 140f), ((RectTransform)bar).sizeDelta, new Vector2(0f, 0f));
            if (bar.TryGetComponent(out GridLayoutGroup grid))
            {
                grid.cellSize = new Vector2(48f, 72f);
                grid.spacing = new Vector2(12f, grid.spacing.y);
                grid.childAlignment = TextAnchor.LowerLeft;
            }

            foreach (Transform buff in bar)
            {
                if (!buff.name.StartsWith("Buff"))
                    continue;
                Circle(buff, "Back", "disc", Plate, 42f);
                Circle(buff, "Wipe", null, null, 42f);
                Circle(buff, "Ring", "arc", null, 48f);
                Circle(buff, "Icon", null, null, 26f);

                Image chip = Ensure<Image>(buff, "Sod_Chip");
                chip.sprite = S("chip");
                chip.type = Image.Type.Sliced;
                chip.color = Color.white;
                chip.raycastTarget = false;
                Place(chip.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(42f, 15f), new Vector2(0.5f, 1f));
                chip.transform.SetAsLastSibling();
                Find(buff, "Amount").SetAsLastSibling();
                Find(buff, "Time").SetAsLastSibling();

                var amount = Style(buff, "Amount", 11f, Ink, FontStyles.Normal);
                amount.alignment = TextAlignmentOptions.Center;
                amount.enableAutoSizing = false;
                Place(amount.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(46f, 15f), new Vector2(0.5f, 1f));
                var time = Style(buff, "Time", 12f, Sub, FontStyles.Normal);
                time.alignment = TextAlignmentOptions.Center;
                Place(time.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(48f, 16f), new Vector2(0.5f, 1f));
            }
            DirtyAll(bar);
        }

        private static void Circle(Transform parent, string name, string sprite, Color? color, float size)
        {
            Transform t = Find(parent, name);
            if (t == null || !t.TryGetComponent(out Image image))
                return;
            if (sprite != null)
                image.sprite = S(sprite);
            if (color.HasValue)
                image.color = color.Value;
            Place(image.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(size, size), new Vector2(0.5f, 0.5f));
        }

        private static void Skills(Transform bar)
        {
            Transform grid = Find(bar, "GameObject");
            if (grid != null && grid.TryGetComponent(out GridLayoutGroup layout))
            {
                layout.cellSize = new Vector2(74f, 74f);
                layout.spacing = new Vector2(16f, layout.spacing.y);
            }

            Transform passive = Find(bar, "Passive");
            if (passive != null)
            {
                var image = passive.GetComponent<Image>();
                image.sprite = S("disc");
                image.color = Plate;
                ((RectTransform)passive).sizeDelta = new Vector2(54f, 54f);
                Off(passive, "Label");
                var icon = Find(passive, "Icon").GetComponent<Image>();
                icon.preserveAspect = true;
                Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f));
                Image ring = Ensure<Image>(passive, "Sod_Ring");
                ring.sprite = S("ring");
                ring.color = new Color(Silver.r, Silver.g, Silver.b, 0.85f);
                ring.raycastTarget = false;
                Stretch(ring.rectTransform);
                DirtyAll(passive);
            }

            SkillSlotView[] slots = bar.GetComponentsInChildren<SkillSlotView>(true);
            foreach (SkillSlotView slot in slots)
                Slot(slot);
            CenterOnScreen((RectTransform)bar, slots);
        }

        private static void CenterOnScreen(RectTransform bar, SkillSlotView[] slots)
        {
            if (slots.Length == 0)
                return;
            foreach (LayoutGroup group in bar.GetComponentsInChildren<LayoutGroup>(true))
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)group.transform);
            var canvas = (RectTransform)bar.GetComponentInParent<Canvas>().transform;
            float min = float.MaxValue, max = float.MinValue;
            foreach (SkillSlotView slot in slots)
            {
                var r = (RectTransform)slot.transform;
                foreach (float x in new[] { r.rect.xMin, r.rect.xMax })
                {
                    float cx = canvas.InverseTransformPoint(r.TransformPoint(new Vector3(x, 0f, 0f))).x;
                    min = Mathf.Min(min, cx);
                    max = Mathf.Max(max, cx);
                }
            }
            float offset = (min + max) / 2f - canvas.rect.center.x;
            bar.anchoredPosition -= new Vector2(offset / bar.parent.lossyScale.x * canvas.lossyScale.x, 0f);
            Dirty(bar);
        }

        private static void Slot(SkillSlotView slot)
        {
            var so = new SerializedObject(slot);
            so.FindProperty("elementFrame").boolValue = false;
            so.FindProperty("plainFrameColor").colorValue = new Color(Silver.r, Silver.g, Silver.b, 0.85f);
            so.FindProperty("circleFrameSprite").objectReferenceValue = S("ring");
            so.FindProperty("circleBackSprite").objectReferenceValue = S("disc_dark");
            so.FindProperty("circleFraction").floatValue = 0.92f;
            so.FindProperty("emptyIconColor").colorValue = new Color(1f, 1f, 1f, 0f);

            var slotRect = (RectTransform)slot.transform;
            const float box = 74f;

            if (so.FindProperty("elementBadge").objectReferenceValue is Image badge)
            {
                RectTransform holder = badge.transform.parent != slot.transform ? (RectTransform)badge.transform.parent : badge.rectTransform;
                Place(holder, new Vector2(0.5f, 0.5f), new Vector2(0f, -box / 2f - 16f), new Vector2(16f, 16f));
                if (holder != badge.rectTransform && holder.TryGetComponent(out Image holderImage))
                {
                    holderImage.enabled = false;
                    Dirty(holderImage);
                }
                Stretch(badge.rectTransform);
                Dirty(holder);
                Dirty(badge.rectTransform);
            }

            var key = so.FindProperty("keyText").objectReferenceValue as TMP_Text;
            Transform chipT = key != null ? key.transform.parent.Find("KeyChip_P1") : null;
            Image chip = chipT != null ? chipT.GetComponent<Image>() : key != null ? Ensure<Image>(key.transform.parent, "KeyChip_P1") : null;
            if (chip != null)
            {
                chip.sprite = S("chip");
                chip.type = Image.Type.Sliced;
                chip.color = Color.white;
                chip.raycastTarget = false;
                Place(chip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(box / 2f + 6f, -box / 2f - 4f), new Vector2(24f, 17f), new Vector2(1f, 0f));
                chip.transform.SetAsLastSibling();
                key.transform.SetAsLastSibling();
                so.FindProperty("keyChip").objectReferenceValue = chip.rectTransform;
                Dirty(chip);
            }
            if (key != null)
            {
                key.fontSize = key.fontSizeMax = 12f;
                key.enableAutoSizing = false;
                key.fontStyle = FontStyles.Bold;
                key.color = Ink;
                key.alignment = TextAlignmentOptions.Center;
                Place(key.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(box / 2f + 6f, -box / 2f - 4f), new Vector2(24f, 17f), new Vector2(1f, 0f));
                Dirty(key);
            }
            if (so.FindProperty("keyIcon").objectReferenceValue is Image keyIcon)
            {
                Place(keyIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(box / 2f + 2f, -box / 2f), new Vector2(13f, 13f), new Vector2(1f, 0f));
                Dirty(keyIcon);
            }
            if (so.FindProperty("cooldownText").objectReferenceValue is TMP_Text cd)
            {
                cd.fontSize = 26f;
                cd.color = Ink;
                Dirty(cd);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Dirty(slot);
            Dirty(slotRect);
        }

        private static void ComboInput(Transform combo)
        {
            var view = combo.GetComponentInChildren<ElementStackView>(true);
            var so = new SerializedObject(view);

            SerializedProperty stackSprites = so.FindProperty("finisherStackSprites");
            stackSprites.arraySize = 2;
            stackSprites.GetArrayElementAtIndex(0).objectReferenceValue = S("diamond_off");
            stackSprites.GetArrayElementAtIndex(1).objectReferenceValue = S("diamond_on");
            so.FindProperty("emptyColor").colorValue = new Color(1f, 1f, 1f, 0.15f);
            so.FindProperty("listRowColor").colorValue = new Color(Plate.r, Plate.g, Plate.b, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();
            Dirty(view);

            Transform stock = Find(combo, "FinisherStock");
            for (int i = 1; i <= 3; i++)
            {
                Transform pip = Find(stock, "Pip_" + i);
                if (pip == null)
                    continue;
                var r = (RectTransform)pip;
                r.sizeDelta = new Vector2(44f, 44f);
                r.localRotation = Quaternion.identity;
                if (pip.TryGetComponent(out Image pipImage)) { pipImage.color = Color.white; pipImage.sprite = S("diamond_off"); pipImage.preserveAspect = true; Dirty(pipImage); }
                Dirty(r);
            }
            var ready = Style(stock, "Ready", 14f, Accent, FontStyles.Bold);
            Dirty(ready);

            Transform slotsRoot = Find(combo, "Slots");
            if (slotsRoot.TryGetComponent(out HorizontalLayoutGroup h))
            {
                h.spacing = 6f;
                Dirty(h);
            }

            var rings = new List<Image>();
            var fills = new List<Image>();
            var dots = new List<Image>();
            foreach (Transform cell in slotsRoot)
            {
                var ring = cell.GetComponent<Image>();
                ring.sprite = S("ring");
                ring.color = new Color(Silver.r, Silver.g, Silver.b, 0.8f);
                if (cell.TryGetComponent(out LayoutElement el))
                {
                    el.preferredWidth = el.minWidth = 60f;
                    el.preferredHeight = el.minHeight = 60f;
                    Dirty(el);
                }
                ((RectTransform)cell).sizeDelta = new Vector2(60f, 60f);
                rings.Add(ring);

                var back = Find(cell, "SlotBack").GetComponent<Image>();
                back.sprite = S("disc");
                back.color = Plate;
                Place(back.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
                back.transform.SetSiblingIndex(0);

                var fill = Find(cell, "Slot Image").GetComponent<Image>();
                Place(fill.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f));
                fills.Add(fill);

                Image dot = Ensure<Image>(cell, "Sod_Dot");
                dot.sprite = S("disc");
                dot.color = new Color(Silver.r, Silver.g, Silver.b, 0.35f);
                dot.raycastTarget = false;
                Place(dot.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f));
                dots.Add(dot);
                DirtyAll(cell);
            }

            Transform timer = Find(combo, "Timer");
            if (timer != null)
            {
                if (timer.TryGetComponent(out LayoutElement tl) == false)
                    tl = timer.gameObject.AddComponent<LayoutElement>();
                tl.ignoreLayout = false;
                tl.preferredHeight = tl.minHeight = 2f;
                tl.preferredWidth = 246f;
                Dirty(tl);
                var bg = Find(timer, "Background").GetComponent<Image>();
                bg.sprite = null;
                bg.color = new Color(Silver.r, Silver.g, Silver.b, 0.35f);
                var fill = timer.GetComponentInChildren<Slider>(true).fillRect.GetComponent<Image>();
                fill.sprite = null;
                fill.color = Accent;
                ((RectTransform)timer).sizeDelta = new Vector2(246f, 2f);
                foreach (RectTransform band in new[] { bg.rectTransform, (RectTransform)fill.rectTransform.parent })
                {
                    band.anchorMin = new Vector2(0f, 0.5f);
                    band.anchorMax = new Vector2(1f, 0.5f);
                    band.offsetMin = new Vector2(0f, -1f);
                    band.offsetMax = new Vector2(0f, 1f);
                }
                fill.rectTransform.anchorMin = new Vector2(fill.rectTransform.anchorMin.x, 0f);
                fill.rectTransform.anchorMax = new Vector2(fill.rectTransform.anchorMax.x, 1f);
                fill.rectTransform.offsetMin = new Vector2(fill.rectTransform.offsetMin.x, 0f);
                fill.rectTransform.offsetMax = new Vector2(fill.rectTransform.offsetMax.x, 0f);
                DirtyAll(timer);
            }

            Transform slotsParent = slotsRoot.parent;
            TMP_Text route = EnsureText(slotsParent.parent, "Sod_Route", "", 14f, Sub, FontStyles.Normal);
            route.alignment = TextAlignmentOptions.Center;
            route.font = _font;
            route.fontSharedMaterial = _shadow;
            route.richText = true;
            var sr = route.rectTransform;
            sr.anchorMin = sr.anchorMax = sr.pivot = new Vector2(0.5f, 0.5f);
            sr.position = slotsRoot.TransformPoint(((RectTransform)slotsRoot).rect.center);
            sr.anchoredPosition += new Vector2(0f, 48f);
            sr.sizeDelta = new Vector2(300f, 22f);
            if (sr.TryGetComponent(out LayoutElement routeLayout) == false)
                routeLayout = sr.gameObject.AddComponent<LayoutElement>();
            routeLayout.ignoreLayout = true;

            var hudSo = new SerializedObject(Ensure<ComboRouteHud>(slotsParent.parent, null));
            SetArray(hudSo.FindProperty("rings"), rings);
            SetArray(hudSo.FindProperty("fills"), fills);
            SetArray(hudSo.FindProperty("dots"), dots);
            hudSo.FindProperty("route").objectReferenceValue = route;
            hudSo.FindProperty("filledColor").colorValue = Silver;
            hudSo.FindProperty("emptyColor").colorValue = new Color(Silver.r, Silver.g, Silver.b, 0.5f);
            hudSo.FindProperty("nextColor").colorValue = Accent;
            hudSo.FindProperty("accentHex").stringValue = ColorUtility.ToHtmlStringRGB(Accent);
            SerializedProperty src = so.FindProperty("elementSprites");
            SerializedProperty dst = hudSo.FindProperty("elementSprites");
            dst.arraySize = src.arraySize;
            for (int i = 0; i < src.arraySize; i++)
                dst.GetArrayElementAtIndex(i).objectReferenceValue = src.GetArrayElementAtIndex(i).objectReferenceValue;
            hudSo.ApplyModifiedPropertiesWithoutUndo();
            DirtyAll(slotsParent.parent);
        }

        private static void ComboList(Transform list)
        {
            Off(list, "SoftGlow");
            Transform body = Find(list, "Body");
            foreach (string stale in new[] { "Sod_Key", "Sod_Line" })
                if (body.Find(stale) is Transform old)
                    Object.DestroyImmediate(old.gameObject);

            var closed = Find(list, "ClosedTab").GetComponent<TMP_Text>();
            RectTransform cr = closed.rectTransform;
            closed.transform.localScale = Vector3.zero;
            Dirty(cr);

            Vector2 topLeft = cr.anchoredPosition + new Vector2(-cr.pivot.x * cr.sizeDelta.x, (1f - cr.pivot.y) * cr.sizeDelta.y);
            RectTransform header = Ensure<RectTransform>(list, "Sod_Header");
            header.anchorMin = header.anchorMax = cr.anchorMin;
            header.pivot = new Vector2(0f, 1f);
            header.anchoredPosition = topLeft;
            header.sizeDelta = new Vector2(420f, 30f);
            header.SetSiblingIndex(cr.GetSiblingIndex());

            TMP_Text title = EnsureText(header, "Title", "콤보 리스트", 18f, Ink, FontStyles.Bold);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            Place(title.rectTransform, new Vector2(0f, 1f), Vector2.zero, new Vector2(200f, 26f), new Vector2(0f, 1f));
            float w = title.GetPreferredValues("콤보 리스트").x;
            KeyChip(header, "Sod_Key", "Tab", new Vector2(0f, 1f), new Vector2(w + 10f, -13f), new Vector2(0f, 0.5f), 20f);

            Image hr = Ensure<Image>(header, "Sod_Line");
            hr.sprite = null;
            hr.color = Line;
            hr.raycastTarget = false;
            Place(hr.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -34f), new Vector2(420f, 1f), new Vector2(0f, 1f));
            DirtyAll(header);

            Transform template = Find(list, "RowTemplate");
            if (template != null)
            {
                var name = Style(template, "Name", 15f, Ink, FontStyles.Normal);
                name.lineSpacing = -8f;
                name.enableAutoSizing = false;
                RectTransform nr = name.rectTransform;
                if (!Mathf.Approximately(nr.anchorMin.x, nr.anchorMax.x))
                    nr.offsetMin = new Vector2(110f, nr.offsetMin.y);
                foreach (Transform step in Find(template, "Steps"))
                {
                    var r = (RectTransform)step;
                    r.sizeDelta = new Vector2(30f, 30f);
                    if (step.TryGetComponent(out LayoutElement le))
                    {
                        le.preferredWidth = le.minWidth = 30f;
                        le.preferredHeight = le.minHeight = 30f;
                    }
                }
                DirtyAll(template);
            }
            DirtyAll(list);
        }

        private static void KeyChip(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 pivot, float height)
        {
            Image chip = Ensure<Image>(parent, name);
            chip.sprite = S("chip");
            chip.type = Image.Type.Sliced;
            chip.color = Color.white;
            chip.raycastTarget = false;
            TMP_Text text = EnsureText(chip.transform, "Text", label, 11f, Sub, FontStyles.Bold);
            text.alignment = TextAlignmentOptions.Center;
            float w = Mathf.Max(22f, text.GetPreferredValues(label).x + 10f);
            Place(chip.rectTransform, anchor, pos, new Vector2(w, height), pivot);
            Stretch(text.rectTransform);
            if (chip.TryGetComponent(out LayoutElement le) == false)
                le = chip.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            DirtyAll(chip.transform);
        }

        // ---------- sprites ----------

        private static void MakeSprites()
        {
            Directory.CreateDirectory(SpriteDir);
            Save("plate", 64, 64, 16, PlatePixel);
            Save("chip", 24, 24, 7, ChipPixel);
            Save("ring", 128, 128, 0, (x, y, w, h) =>
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(w / 2f, w / 2f));
                return Over(Band(d, 56.5f, 59f, new Color(0f, 0f, 0f, 0.7f)), Band(d, 59f, 63f, Color.white));
            });
            Save("arc", 128, 128, 0, (x, y, w, h) => Ring(x, y, w, 62.5f, 5.5f, Color.white));
            Save("disc", 128, 128, 0, (x, y, w, h) => Disc(x, y, w, 63f, Color.white));
            Save("disc_dark", 128, 128, 0, (x, y, w, h) => Disc(x, y, w, 63f, Hex("15130e")));
            Save("solid", 8, 8, 0, (x, y, w, h) => Color.white);
            Save("frame", 16, 16, 3, (x, y, w, h) =>
            {
                int e = Mathf.Min(Mathf.Min(x, y), Mathf.Min(w - 1 - x, h - 1 - y));
                return e < 2 ? Color.white : Color.clear;
            });
            Save("coin", 32, 32, 0, (x, y, w, h) =>
            {
                return Over(Disc(x, y, w, 15.5f, Hex("7a5a20")), Disc(x, y, w, 12.5f, Coin));
            });
            Save("soul", 28, 36, 0, (x, y, w, h) =>
            {
                float nx = (x + 0.5f - w / 2f) / (w / 2f), ny = (y + 0.5f - h / 2f) / (h / 2f);
                float r = nx * nx + (ny > 0 ? ny * ny / 1.1f : ny * ny);
                Color c = r > 0.62f ? Hex("4a3d6e") : Hex("b9a8de");
                c.a = Mathf.Clamp01((1f - r) * 12f);
                return c;
            });
            Save("diamond_off", 64, 64, 0, (x, y, w, h) => Diamond(x, y, w, false));
            Save("diamond_on", 64, 64, 0, (x, y, w, h) => Diamond(x, y, w, true));
            Save("minimap_ring", 256, 256, 0, (x, y, w, h) =>
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(128f, 128f));
                Color c = Color.clear;
                c = Over(c, Band(d, 119f, 127f, Plate));
                c = Over(c, Band(d, 125.5f, 127.6f, Silver));
                c = Over(c, Band(d, 118.5f, 120.5f, Silver));
                return c;
            });
            foreach (string old in new[] { "line_fade", "line_center", "timer_back", "shade_tl", "shade_bl", "shade_br", "shade_bc" })
                AssetDatabase.DeleteAsset($"{SpriteDir}/{old}.png");
            AssetDatabase.Refresh();
        }

        private static Color PlatePixel(int x, int y, int w, int h)
        {
            const float cut = 10f;
            float px = x + 0.5f, py = y + 0.5f;
            float top = h - py, right = w - px;
            float inside = Mathf.Min(px, py, top, right);
            float diagTL = (px + top - cut) / 1.41421f;
            float diagBR = (right + py - cut) / 1.41421f;
            float edge = Mathf.Min(inside, diagTL, diagBR);
            if (edge < 0f)
                return Color.clear;
            Color c = new(Plate.r, Plate.g, Plate.b, 0.88f);
            if (edge < 2f)
                c = Over(c, Silver);
            return c;
        }

        private static Color ChipPixel(int x, int y, int w, int h)
        {
            int e = Mathf.Min(Mathf.Min(x, y), Mathf.Min(w - 1 - x, h - 1 - y));
            return e < 1 ? Silver : new Color(Plate.r, Plate.g, Plate.b, 0.92f);
        }

        private static Color Ring(int x, int y, int w, float radius, float width, Color color)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(w / 2f, w / 2f));
            return Band(d, radius - width, radius, color);
        }

        private static Color Band(float d, float inner, float outer, Color color)
        {
            float a = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
            return new Color(color.r, color.g, color.b, color.a * a);
        }

        private static Color Disc(int x, int y, int w, float radius, Color color)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(w / 2f, w / 2f));
            return new Color(color.r, color.g, color.b, color.a * Mathf.Clamp01(radius - d + 0.5f));
        }

        private static Color Diamond(int x, int y, int w, bool on)
        {
            float c = w / 2f;
            float m = Mathf.Abs(x + 0.5f - c) + Mathf.Abs(y + 0.5f - c);
            float outer = c - 3f;
            Color edge = on ? Accent : new Color(Silver.r, Silver.g, Silver.b, 0.95f);
            Color col = Color.clear;
            col = Over(col, new Color(Plate.r, Plate.g, Plate.b, 0.85f * Mathf.Clamp01(outer - m + 0.5f)));
            col = Over(col, Band(m, outer - 4f, outer, edge));
            if (on)
                col = Over(col, new Color(Accent.r, Accent.g, Accent.b, Mathf.Clamp01(outer - 10f - m + 0.5f)));
            return col;
        }

        private static Color Over(Color under, Color over)
        {
            float a = over.a + under.a * (1f - over.a);
            if (a <= 0f)
                return Color.clear;
            Color c = (over * over.a + under * under.a * (1f - over.a)) / a;
            c.a = a;
            return c;
        }

        private static void Save(string name, int w, int h, int border, Func<int, int, int, int, Color> pixel)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, pixel(x, y, w, h));
            string path = $"{SpriteDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spriteBorder = new Vector4(border, border, border, border);
            importer.SaveAndReimport();
            Sprites[name] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite S(string name)
        {
            if (!Sprites.TryGetValue(name, out Sprite s) || s == null)
                Sprites[name] = s = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{name}.png");
            return s;
        }

        // ---------- font ----------

        private static void MakeFont()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (_font == null)
            {
                Directory.CreateDirectory(FontDir);
                if (!File.Exists(FontTtf))
                    File.Copy(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "NotoSerifKR-VF.ttf"), FontTtf);
                AssetDatabase.ImportAsset(FontTtf);
                var source = AssetDatabase.LoadAssetAtPath<Font>(FontTtf);
                _font = TMP_FontAsset.CreateFontAsset(source, 72, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                _font.name = "NotoSerifKR SDF";
                AssetDatabase.CreateAsset(_font, FontAssetPath);
                _font.material.name = "NotoSerifKR SDF Material";
                AssetDatabase.AddObjectToAsset(_font.material, _font);
                foreach (Texture2D atlas in _font.atlasTextures)
                {
                    atlas.name = "NotoSerifKR SDF Atlas";
                    AssetDatabase.AddObjectToAsset(atlas, _font);
                }
                var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/Pretendard-Medium SDF.asset");
                if (fallback != null)
                    _font.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
                EditorUtility.SetDirty(_font);
                AssetDatabase.SaveAssets();
            }

            _shadow = AssetDatabase.LoadAssetAtPath<Material>(ShadowMatPath);
            if (_shadow == null)
            {
                _shadow = new Material(_font.material) { name = "NotoSerifKR SDF Shadow" };
                _shadow.EnableKeyword("UNDERLAY_ON");
                _shadow.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.85f));
                _shadow.SetFloat("_UnderlayOffsetX", 0f);
                _shadow.SetFloat("_UnderlayOffsetY", -0.5f);
                _shadow.SetFloat("_UnderlayDilate", 0.2f);
                _shadow.SetFloat("_UnderlaySoftness", 0.5f);
                AssetDatabase.CreateAsset(_shadow, ShadowMatPath);
            }
        }

        // ---------- helpers ----------

        private static void SizeCanvases(GameObject root, List<(RectTransform, Vector2, Vector3)> restore)
        {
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
            }
            Canvas.ForceUpdateCanvases();
            foreach (LayoutGroup group in root.GetComponentsInChildren<LayoutGroup>(true))
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)group.transform);
        }

        private static Transform Find(Transform root, string name)
        {
            if (root == null)
                return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }

        private static void Off(Transform parent, string name)
        {
            Transform t = Find(parent, name);
            if (t == null)
                return;
            t.gameObject.SetActive(false);
            Dirty(t.gameObject);
        }

        private static TMP_Text Style(Transform parent, string name, float size, Color color, FontStyles style)
        {
            var text = Find(parent, name).GetComponent<TMP_Text>();
            text.fontSize = size;
            if (text.enableAutoSizing)
                text.fontSizeMax = size;
            text.color = color;
            text.fontStyle = style;
            Dirty(text);
            return text;
        }

        private static TMP_Text EnsureText(Transform parent, string name, string value, float size, Color color, FontStyles style)
        {
            Transform t = parent.Find(name);
            TMP_Text text = t != null ? t.GetComponent<TMP_Text>() : null;
            if (text == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
                text = go.GetComponent<TextMeshProUGUI>();
            }
            text.text = value;
            text.font = _font;
            text.fontSharedMaterial = _shadow;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static T Ensure<T>(Transform parent, string name) where T : Component
        {
            if (name == null)
                return parent.TryGetComponent(out T own) ? own : parent.gameObject.AddComponent<T>();
            Transform t = parent.Find(name);
            if (t == null)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
                t = go.transform;
            }
            return t.TryGetComponent(out T c) ? c : t.gameObject.AddComponent<T>();
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            Dirty(rect);
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            Dirty(rect);
        }

        private static void SetField(Object target, string field, Action<SerializedProperty> set)
        {
            if (target == null)
                return;
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
                return;
            set(p);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray<T>(SerializedProperty array, List<T> items) where T : Object
        {
            array.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static void Dirty(Object target)
        {
            if (target == null)
                return;
            EditorUtility.SetDirty(target);
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        private static void DirtyAll(Transform root)
        {
            if (root == null)
                return;
            foreach (Component c in root.GetComponentsInChildren<Component>(true))
                Dirty(c);
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return c;
        }
    }
}
