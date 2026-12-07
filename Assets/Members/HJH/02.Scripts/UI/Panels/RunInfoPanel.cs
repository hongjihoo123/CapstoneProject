using System;
using System.Collections.Generic;
using System.Text;
using Assets.Members.HJH._02.Scripts.Element;
using Assets.Members.HJH._02.Scripts.Hud;
using Members.JJH._02_Scripts.ElementsSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class RunInfoPanel : MonoBehaviour, IUiBake
    {
        [Serializable]
        public class ComboRowView
        {
            public GameObject root;
            public Image[] icons;
            public TMP_Text title;
            public TMP_Text effect;
        }

        [Serializable]
        public class AffinityView
        {
            public ElementType element;
            public Image frame;
            public Image icon;
            public TMP_Text count;
        }

        [Header("구워 둔 화면 (HJH/UI/Tab 정보 창 넣기)")]
        [SerializeField] private GameObject window;
        [SerializeField] private StatsMiniHud stats;
        [SerializeField] private RectTransform itemGrid;
        [SerializeField] private GameObject itemEmpty;
        [SerializeField] private ComboRowView[] comboRows;
        [SerializeField] private GameObject comboEmpty;
        [SerializeField] private AffinityView[] affinity;
        [SerializeField, Tooltip("ElementType 순서 (Fire, Water, Wind, Electric, Earth)")] private Sprite[] elementSprites;

        private const float IconSize = 34f;
        private const float IconGap = 6f;

        private static RunInfoPanel _open;

        private float _timeScaleBefore = 1f;
        private CursorLockMode _lockBefore;
        private bool _blocked;

        public bool IsOpen => _open == this;
        public RectTransform ItemGrid => itemGrid;
        public StatsMiniHud Stats => stats;

        private void Start()
        {
            if (window != null)
                window.SetActive(false);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (IsOpen && (IsCtrlDown(keyboard) || keyboard.escapeKey.wasPressedThisFrame))
                Close();
            else if (!IsOpen && IsCtrlDown(keyboard) && !_blocked)
                Open();
        }

        private static bool IsCtrlDown(Keyboard keyboard) =>
            keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.rightCtrlKey.wasPressedThisFrame;

        private void LateUpdate()
        {
            _blocked = Time.timeScale <= 0f || UiFocusService.IsUiFocused || SkillTreeScreen.IsOpen;
        }

        public void Open()
        {
            if (_open != null || window == null)
                return;

            _open = this;
            _timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            _lockBefore = Cursor.lockState;
            HudUiKit.EnsureEventSystem();
            UiFocusService.Acquire(this);
            window.SetActive(true);
            RefreshItems();
            RefreshCombos();
        }

        public void Close()
        {
            if (_open != this)
                return;

            _open = null;
            window.SetActive(false);
            Time.timeScale = _timeScaleBefore > 0f ? _timeScaleBefore : 1f;
            UiFocusService.Release(this);
            Cursor.lockState = _lockBefore;
            CursorService.Refresh();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        private void OnDisable() => Close();

        private static Color ElementColor(ElementType element) => element switch
        {
            ElementType.Fire => new Color(0.94f, 0.48f, 0.16f),
            ElementType.Electric => new Color(0.96f, 0.82f, 0.13f),
            ElementType.Water => new Color(0.29f, 0.56f, 0.89f),
            ElementType.Earth => new Color(0.78f, 0.46f, 0.23f),
            _ => new Color(0.35f, 0.78f, 0.47f),
        };

        private Sprite SpriteOf(ElementType element)
        {
            int index = (int)element;
            return elementSprites != null && index >= 0 && index < elementSprites.Length ? elementSprites[index] : null;
        }

        private static string ChipText(string stat, string amount, bool gain)
        {
            string back = gain ? "5FB7FFFF" : "FF6A5AFF";
            return $"{stat} <size=82%><mark=#{back}> <color=#06121F><b>{amount}</b></color> </mark></size>";
        }

        private void RefreshCombos()
        {
            PlayerHudSource hud = PlayerHudSource.Instance;
            var bound = new List<(ElementComboBook.Recipe recipe, List<ComboStatBuff.Mod> mods)>();
            if (hud != null)
            {
                foreach (ElementComboBook.Recipe recipe in hud.ComboList)
                {
                    var mods = new List<ComboStatBuff.Mod>(ComboLoadout.ModsOf(recipe.Name));
                    if (mods.Count > 0)
                        bound.Add((recipe, mods));
                }
            }

            var counts = new int[Enum.GetValues(typeof(ElementType)).Length];
            foreach (var entry in bound)
            {
                foreach (ElementType element in entry.recipe.Sequence)
                    counts[(int)element]++;
            }

            if (comboRows != null)
            {
                for (int i = 0; i < comboRows.Length; i++)
                {
                    ComboRowView row = comboRows[i];
                    bool on = i < bound.Count;
                    row.root.SetActive(on);
                    if (!on)
                        continue;

                    ElementComboBook.Recipe recipe = bound[i].recipe;
                    for (int k = 0; k < row.icons.Length; k++)
                    {
                        bool has = k < recipe.Length;
                        row.icons[k].gameObject.SetActive(has);
                        if (has)
                            row.icons[k].sprite = SpriteOf(recipe.Sequence[k]);
                    }

                    float titleX = recipe.Length * IconSize + (recipe.Length - 1) * IconGap + 16f;
                    row.title.text = recipe.Name;
                    row.title.rectTransform.anchoredPosition = new Vector2(titleX, 0f);
                    row.effect.rectTransform.anchoredPosition = new Vector2(titleX + 120f, 0f);

                    var effects = new StringBuilder();
                    foreach (ComboStatBuff.Mod mod in bound[i].mods)
                    {
                        if (effects.Length > 0)
                            effects.Append("     ");
                        effects.Append(ChipText(ComboEffect.StatName(mod.stat), ComboEffect.Amount(mod), mod.value >= 0f));
                    }
                    row.effect.text = effects.ToString();
                }
            }

            if (comboEmpty != null)
                comboEmpty.SetActive(bound.Count == 0);

            if (affinity == null)
                return;
            foreach (AffinityView view in affinity)
            {
                int n = counts[(int)view.element];
                bool lit = n > 0;
                Color tone = ElementColor(view.element);
                view.frame.color = lit ? tone : new Color(0.43f, 0.51f, 0.63f, 0.5f);
                view.icon.color = lit ? Color.white : new Color(1f, 1f, 1f, 0.3f);
                view.count.text = "x" + n;
                view.count.color = lit ? new Color(0.92f, 0.95f, 0.97f) : new Color(0.43f, 0.51f, 0.63f);
            }
        }

        private void RefreshItems()
        {
            if (itemEmpty == null || itemGrid == null)
                return;

            bool any = false;
            foreach (Transform slot in itemGrid)
            {
                if (slot.childCount > 0)
                {
                    any = true;
                    break;
                }
            }
            itemEmpty.SetActive(!any);
        }

        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            const float panelW = 1560f, panelH = 860f;
            var crystal = new Color(0.37f, 0.72f, 1f, 1f);
            var sub = new Color(0.56f, 0.64f, 0.73f, 1f);
            var ink = new Color(0.92f, 0.95f, 0.97f, 1f);

            HudUiKit.EnsureSprites("CrystalSF");
            HudUiKit.ClearChildren(transform);

            var canvasGo = new GameObject("RunInfoCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1200;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            window = canvasGo;

            Image dim = HudUiKit.NewImage("Dim", canvasGo.transform, null, new Color(0f, 0.01f, 0.03f, 0.72f));
            HudUiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            RectTransform panel = HudUiKit.NewRect("Panel", canvasGo.transform);
            HudUiKit.Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(panelW, panelH));

            Image bg = HudUiKit.NewImage("Bg", panel, HudUiKit.Load("CrystalSF/ctrl_bg"), Color.white);
            At(bg.rectTransform, 0f, 0f, panelW, panelH);
            Image edge = HudUiKit.NewImage("Edge", panel, HudUiKit.Load("CrystalSF/ctrl_edge"), Color.white);
            At(edge.rectTransform, -12f, -12f, panelW + 24f, panelH + 24f);

            TMP_Text title = HudUiKit.NewText("Title", panel, "정보", 36f, ink, TextAlignmentOptions.MidlineLeft, 2f);
            title.fontStyle = FontStyles.Bold;
            At(title.rectTransform, 60f, 26f, 300f, 52f);
            TMP_Text hint = HudUiKit.NewText("CloseHint", panel, "<color=#9FE0FF><b>Ctrl</b></color>  닫기", 16f, sub, TextAlignmentOptions.MidlineRight);
            hint.richText = true;
            HudUiKit.Place(hint.rectTransform, new Vector2(1f, 1f), new Vector2(-96f, -42f), new Vector2(240f, 30f), new Vector2(1f, 1f));

            SectionLabel(panel, "능력치", 50f, 122f, crystal);
            SectionLabel(panel, "획득한 아이템", 640f, 122f, crystal);
            SectionLabel(panel, "아이템 효과", 1030f, 122f, crystal);
            SectionLabel(panel, "콤보 효과", 640f, 534f, crystal);
            SectionLabel(panel, "원소 친화", 50f, 660f, crystal);
            TMP_Text note = HudUiKit.NewText("AffinityNote", panel, "바인딩한 콤보에 쓰인 횟수", 12f, sub, TextAlignmentOptions.MidlineLeft);
            At(note.rectTransform, 166f, 658f, 300f, 24f);

            var statsGo = new GameObject("Stats", typeof(RectTransform));
            statsGo.transform.SetParent(panel, false);
            stats = statsGo.AddComponent<StatsMiniHud>();
            stats.BakeInfoWindow();
            At((RectTransform)statsGo.transform, 50f, 150f, 520f, 500f);

            RectTransform effectPanel = HudUiKit.NewRect("ItemEffectPanel", panel);
            At(effectPanel, 1030f, 150f, 480f, 360f);
            Image effectBack = HudUiKit.NewImage("Back", effectPanel, HudUiKit.Load("Sod/plate_combo"), new Color(1f, 1f, 1f, 0.9f), Image.Type.Sliced);
            HudUiKit.Stretch(effectBack.rectTransform);
            Image iconBox = HudUiKit.NewImage("IconBox", effectPanel, HudUiKit.Load("Sod/frame"), new Color(0.56f, 0.64f, 0.73f, 0.45f), Image.Type.Sliced);
            At(iconBox.rectTransform, 28f, 28f, 64f, 64f);
            foreach (var (lx, ly, lw, lh, la) in new[] { (112f, 36f, 170f, 10f, 0.2f), (112f, 58f, 110f, 10f, 0.12f), (28f, 140f, 380f, 8f, 0.12f), (28f, 162f, 330f, 8f, 0.12f), (28f, 184f, 360f, 8f, 0.12f), (28f, 206f, 240f, 8f, 0.12f) })
            {
                Image skeleton = HudUiKit.NewImage("Line", effectPanel, null, new Color(0.56f, 0.64f, 0.73f, la));
                At(skeleton.rectTransform, lx, ly, lw, lh);
            }
            Image effectRule = HudUiKit.NewImage("Rule", effectPanel, null, new Color(0.43f, 0.51f, 0.63f, 0.3f));
            At(effectRule.rectTransform, 28f, 116f, 424f, 1f);
            TMP_Text effectHint = HudUiKit.NewText("EffectHint", effectPanel, "아이템 칸에 마우스를 올리면 이름과 효과가 여기에 표시돼요", 15f, sub, TextAlignmentOptions.Center);
            At(effectHint.rectTransform, 0f, 296f, 480f, 28f);

            RectTransform combos = HudUiKit.NewRect("Combos", panel);
            At(combos, 640f, 566f, 860f, 4f * 56f);
            comboRows = new ComboRowView[4];
            for (int r = 0; r < comboRows.Length; r++)
            {
                RectTransform row = HudUiKit.NewRect("Combo_" + r, combos);
                At(row, 0f, r * 56f, 860f, 56f);
                Image rule = HudUiKit.NewImage("Line", row, null, new Color(0.43f, 0.51f, 0.63f, 0.22f));
                HudUiKit.Place(rule.rectTransform, new Vector2(0f, 0f), Vector2.zero, new Vector2(860f, 1f), new Vector2(0f, 0f));

                var view = new ComboRowView { root = row.gameObject, icons = new Image[3] };
                for (int k = 0; k < view.icons.Length; k++)
                {
                    view.icons[k] = HudUiKit.NewImage("Element_" + k, row, null, Color.white);
                    view.icons[k].preserveAspect = true;
                    HudUiKit.Place(view.icons[k].rectTransform, new Vector2(0f, 0.5f), new Vector2(k * (IconSize + IconGap), 0f),
                        new Vector2(IconSize, IconSize), new Vector2(0f, 0.5f));
                }
                view.title = HudUiKit.NewText("Name", row, "-", 20f, ink, TextAlignmentOptions.MidlineLeft);
                view.title.fontStyle = FontStyles.Bold;
                HudUiKit.Place(view.title.rectTransform, new Vector2(0f, 0.5f), new Vector2(100f, 0f), new Vector2(110f, 40f), new Vector2(0f, 0.5f));
                view.effect = HudUiKit.NewText("Effect", row, "-", 17f, sub, TextAlignmentOptions.MidlineLeft);
                view.effect.richText = true;
                HudUiKit.Place(view.effect.rectTransform, new Vector2(0f, 0.5f), new Vector2(220f, 0f), new Vector2(570f, 40f), new Vector2(0f, 0.5f));
                comboRows[r] = view;
                row.gameObject.SetActive(false);
            }
            TMP_Text empty = HudUiKit.NewText("ComboEmpty", panel, "바인딩한 콤보 없음", 18f, sub, TextAlignmentOptions.MidlineLeft);
            At(empty.rectTransform, 640f, 576f, 400f, 36f);
            comboEmpty = empty.gameObject;

            elementSprites = new[]
            {
                HudUiKit.Load("CrystalSF/el_fire"), HudUiKit.Load("CrystalSF/el_water"), HudUiKit.Load("CrystalSF/el_wind"),
                HudUiKit.Load("CrystalSF/el_elec"), HudUiKit.Load("CrystalSF/el_earth"),
            };

            ElementType[] order = { ElementType.Fire, ElementType.Electric, ElementType.Water, ElementType.Earth, ElementType.Wind };
            affinity = new AffinityView[order.Length];
            for (int i = 0; i < order.Length; i++)
            {
                RectTransform token = HudUiKit.NewRect("Affinity_" + order[i], panel);
                At(token, 50f + i * 92f, 694f, 100f, 112f);
                token.localScale = new Vector3(0.8f, 0.8f, 1f);
                var view = new AffinityView { element = order[i] };
                view.frame = HudUiKit.NewImage("Frame", token, HudUiKit.Load("CrystalSF/ctrl_token"), Color.white);
                HudUiKit.Stretch(view.frame.rectTransform);
                view.icon = HudUiKit.NewImage("Icon", token, elementSprites[(int)order[i]], Color.white);
                view.icon.preserveAspect = true;
                At(view.icon.rectTransform, 26f, 12f, 48f, 48f);
                view.count = HudUiKit.NewText("Count", token, "x0", 20f, ink, TextAlignmentOptions.Center);
                view.count.fontStyle = FontStyles.Bold;
                At(view.count.rectTransform, 0f, 66f, 100f, 28f);
                TMP_Text name = HudUiKit.NewText("Name", token, ElementComboBook.KoreanName(order[i]), 11f, sub, TextAlignmentOptions.Center);
                At(name.rectTransform, 0f, 92f, 100f, 16f);
                affinity[i] = view;
            }

            itemGrid = HudUiKit.NewRect("ItemGrid", panel);
            At(itemGrid, 640f, 150f, 3f * 112f + 2f * 12f, 3f * 112f + 2f * 12f);
            var grid = itemGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(112f, 112f);
            grid.spacing = new Vector2(12f, 12f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            for (int i = 0; i < 9; i++)
            {
                Image cell = HudUiKit.NewImage("Slot_" + i, itemGrid, HudUiKit.Load("CrystalSF/ctrl_slot"), Color.white);
                cell.raycastTarget = false;
            }
            itemEmpty = effectHint.gameObject;

            canvasGo.SetActive(false);
#endif
        }

#if UNITY_EDITOR
        private static void At(RectTransform rect, float x, float y, float w, float h) =>
            HudUiKit.Place(rect, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), new Vector2(0f, 1f));

        private static void SectionLabel(Transform parent, string text, float x, float y, Color crystal)
        {
            Image bullet = HudUiKit.NewImage("Bullet_" + text, parent, null, crystal);
            At(bullet.rectTransform, x + 3f, y + 9f, 8f, 8f);
            bullet.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bullet.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            TMP_Text label = HudUiKit.NewText("Label_" + text, parent, text, 14f, crystal, TextAlignmentOptions.MidlineLeft, 4f);
            label.fontStyle = FontStyles.Bold;
            At(label.rectTransform, x + 18f, y, 300f, 26f);
        }

        public void SetStatsChannel(UnityEngine.Object channel)
        {
            if (stats == null)
                return;
            var so = new UnityEditor.SerializedObject(stats);
            so.FindProperty("playerStatsChannel").objectReferenceValue = channel;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
#endif
    }
}
