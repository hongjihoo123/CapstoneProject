using System;
using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Element;
using Assets.Members.HJH._02.Scripts.Hud;
using Assets.Members.HJH._02.Scripts.Tutorial;
using Members.JJH._02_Scripts.ElementsSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class ComboGuideHud : MonoBehaviour, IUiBake
    {
        private const int CellCount = 4;
        private const float LandedHold = 1f;
        private const float BrokenHold = 0.8f;

        [Serializable]
        private struct Cell
        {
            public GameObject root;
            public CanvasGroup group;
            public Image glow;
            public Image badge;
            public Image ring;
            public TMP_Text key;
        }

        [SerializeField] private Cell[] cells;
        [SerializeField] private GameObject timer;
        [SerializeField] private Image timerFill;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text finisher;
        [SerializeField, Tooltip("이 HUD 가 대신하는 예전 표시")] private GameObject[] replaced;
        [SerializeField] private GameObject[] hideInTutorial;

        private PlayerHudSource _hud;
        private ElementComboBook.Recipe _landed;
        private ElementComboBook.Recipe _shown;
        private float _landedUntil;
        private float _brokenUntil;
        private int _progress;

        private void Start()
        {
            Hide(replaced);
            if (TutorialSession.Active)
                Hide(hideInTutorial);

            _hud = PlayerHudSource.Instance;
            if (_hud != null)
                _hud.ComboLanded += OnComboLanded;
        }

        private void OnDestroy()
        {
            if (_hud != null)
                _hud.ComboLanded -= OnComboLanded;
        }

        private static void Hide(GameObject[] targets)
        {
            if (targets == null)
                return;
            foreach (GameObject target in targets)
            {
                if (target == null)
                    continue;
                CanvasGroup group = target.TryGetComponent(out CanvasGroup found) ? found : target.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
            }
        }

        private void OnComboLanded(ElementComboBook.Recipe combo)
        {
            _landed = combo;
            _landedUntil = Time.unscaledTime + LandedHold;
            _brokenUntil = 0f;
        }

        private void Update()
        {
            if (_hud == null || cells == null)
                return;

            bool landed = Time.unscaledTime < _landedUntil;
            bool onRoute = _hud.TryGetNextCombo(out _, out ElementComboBook.Recipe route, out int progress);
            if (!onRoute)
                progress = 0;

            if (!landed && _progress > 0 && progress == 0 && _landedUntil + 8f < Time.unscaledTime)
                _brokenUntil = Time.unscaledTime + BrokenHold;
            _progress = progress;

            if (landed)
                _shown = _landed;
            else if (onRoute)
                _shown = route;
            else if (!InList(_shown))
                _shown = FirstCombo();

            Draw(landed, progress);
            DrawTimer(!landed && progress > 0);
            status.text = !landed && Time.unscaledTime < _brokenUntil ? "끊김" : string.Empty;
            DrawFinisher();
        }

        private bool InList(ElementComboBook.Recipe combo)
        {
            if (combo.Sequence == null)
                return false;
            foreach (ElementComboBook.Recipe recipe in _hud.ComboList)
                if (recipe.Name == combo.Name)
                    return true;
            return false;
        }

        private ElementComboBook.Recipe FirstCombo()
        {
            IReadOnlyList<ElementComboBook.Recipe> list = _hud.ComboList;
            foreach (ElementComboBook.Recipe recipe in list)
                if (recipe.Length >= 2)
                    return recipe;
            return default;
        }

        private void Draw(bool landed, int progress)
        {
            int length = _shown.Sequence != null ? Mathf.Min(_shown.Length, cells.Length) : 0;
            for (int i = 0; i < cells.Length; i++)
            {
                Cell cell = cells[i];
                bool used = i < length;
                if (cell.root.activeSelf != used)
                    cell.root.SetActive(used);
                if (!used)
                    continue;

                ElementType element = _shown.Sequence[i];
                bool done = landed || i < progress;
                bool next = !landed && i == progress;
                Color color = _hud.ColorOf(element);

                cell.badge.sprite = _hud.Palette != null ? _hud.Palette.BadgeOf(element) : null;
                cell.badge.color = cell.badge.sprite != null ? Color.white : color;
                cell.group.alpha = done || next ? 1f : 0.4f;
                cell.glow.color = new Color(color.r, color.g, color.b, done ? 0.85f : 0f);
                cell.ring.enabled = next;
                cell.ring.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f));
                cell.key.text = TutorialContext.PrettyKey(_hud.KeyFor(element));
            }
        }

        private void DrawTimer(bool running)
        {
            bool show = running && _hud.ComboWindow > 0f;
            if (timer.activeSelf != show)
                timer.SetActive(show);
            if (show)
                timerFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_hud.ComboTimeLeft / _hud.ComboWindow), 1f);
        }

        private void DrawFinisher()
        {
            int stock = _hud.ComboStock.Count;
            if (_hud.FinisherReady)
                finisher.text = $"다음 스킬 ×{_hud.FinisherScale:0.0#}   {_hud.FinisherTimeLeft:0.0}초";
            else if (stock > 0)
                finisher.text = $"<color=#F2C14E><b>{_hud.FinisherKey}</b></color> 피니시 ×{_hud.FinisherScaleFor(stock):0.0#}   {stock} / {_hud.MaxComboStock}";
            else
                finisher.text = string.Empty;
        }

        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            HudUiKit.ClearChildren(transform);
            var root = (RectTransform)transform;
            HudUiKit.Place(root, new Vector2(0.5f, 0f), new Vector2(0f, 214f), new Vector2(640f, 230f), new Vector2(0.5f, 0f));

            RectTransform row = HudUiKit.NewRect("Cells", root);
            HudUiKit.Place(row, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(640f, 100f), new Vector2(0.5f, 0f));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 42f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            cells = new Cell[CellCount];
            for (int i = 0; i < CellCount; i++)
                cells[i] = BakeCell(row, i);

            Image back = HudUiKit.NewImage("Timer", root, null, new Color(0f, 0f, 0f, 0.6f));
            HudUiKit.Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 134f), new Vector2(260f, 8f), new Vector2(0.5f, 0f));
            timer = back.gameObject;
            timerFill = HudUiKit.NewImage("Fill", back.transform, null, Color.white);
            HudUiKit.Stretch(timerFill.rectTransform);

            status = HudUiKit.NewText("Status", root, "", 30f, new Color(1f, 0.48f, 0.4f), TextAlignmentOptions.Center);
            status.fontStyle = FontStyles.Bold;
            HudUiKit.Place(status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 148f), new Vector2(300f, 36f), new Vector2(0.5f, 0f));

            finisher = HudUiKit.NewText("Finisher", root, "", 24f, HudUiKit.Title, TextAlignmentOptions.Center);
            finisher.richText = true;
            HudUiKit.Place(finisher.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 188f), new Vector2(640f, 34f), new Vector2(0.5f, 0f));
#endif
        }

#if UNITY_EDITOR
        private static Cell BakeCell(Transform parent, int index)
        {
            var cell = new Cell();
            RectTransform root = HudUiKit.NewRect("Cell" + index, parent);
            root.sizeDelta = new Vector2(92f, 92f);
            cell.root = root.gameObject;
            cell.group = root.gameObject.AddComponent<CanvasGroup>();

            cell.glow = HudUiKit.NewImage("Glow", root, HudUiKit.Load("soft_glow"), Color.clear);
            HudUiKit.Stretch(cell.glow.rectTransform, -34f);
            cell.badge = HudUiKit.NewImage("Badge", root, null, Color.white);
            HudUiKit.Stretch(cell.badge.rectTransform, 4f);
            cell.ring = HudUiKit.NewImage("Next", root, HudUiKit.Load("slot_circle_frame"), Color.white);
            HudUiKit.Stretch(cell.ring.rectTransform, -8f);

            if (index > 0)
            {
                TMP_Text arrow = HudUiKit.NewText("Arrow", root, "›", 40f, HudUiKit.Title, TextAlignmentOptions.Center);
                HudUiKit.Place(arrow.rectTransform, new Vector2(0f, 0.5f), new Vector2(-21f, 0f), new Vector2(34f, 50f), new Vector2(0.5f, 0.5f));
            }

            Image chip = HudUiKit.NewImage("KeyChip", root, null, new Color(0.95f, 0.93f, 0.88f, 1f));
            HudUiKit.Place(chip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -14f), new Vector2(76f, 28f), new Vector2(0.5f, 0.5f));
            cell.key = HudUiKit.NewText("Key", chip.transform, "", 18f, new Color(0.08f, 0.08f, 0.08f), TextAlignmentOptions.Center);
            cell.key.fontStyle = FontStyles.Bold;
            HudUiKit.Stretch(cell.key.rectTransform);
            return cell;
        }
#endif
    }
}
