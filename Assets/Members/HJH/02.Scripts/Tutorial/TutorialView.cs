using Assets.Members.HJH._02.Scripts.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    public sealed class TutorialView : MonoBehaviour, IUiBake
    {
        private const float CardWidth = 560f;
        private static readonly Color Backing = new(0f, 0f, 0f, 0.42f);
        private static readonly Color Accent = new(0.95f, 0.76f, 0.31f, 1f);

        private TutorialContext _ctx;

        [SerializeField] private RectTransform _root;
        [SerializeField] private RectTransform _card;
        [SerializeField] private CanvasGroup _cardGroup;
        [SerializeField] private Image _back;
        [SerializeField] private TMP_Text _title, _goal, _progress, _skip;
        [SerializeField] private Image _skipFill;
        [SerializeField] private RectTransform _highlight;
        [SerializeField] private CanvasGroup _highlightGroup;
        [SerializeField] private RectTransform _marker;
        [SerializeField] private RectTransform _edgeArrow;
        [SerializeField] private TMP_Text _edgeDistance;

        private RectTransform _anchor;
        private Transform _worldTarget;
        private bool _guideMode;
        private bool _banner;
        private bool _cardSaved;
        private Vector2 _cardAnchor, _cardPivot, _cardPosition;

        public static TutorialView Attach(TutorialContext ctx)
        {
            TutorialView view = FindFirstObjectByType<TutorialView>(FindObjectsInactive.Include);
            if (view == null)
            {
                Debug.LogError("[TutorialView] 씬에 TutorialView 가 없습니다 (픽 화면 / PlayerRig 에 꺼진 채로 있어야 함). HJH/UI 메뉴로 굽기.");
                return null;
            }
            view._ctx = ctx;
            view._cardGroup.alpha = 0f;
            view._highlightGroup.alpha = 0f;
            view.gameObject.SetActive(true);
            HudUiKit.EnsureEventSystem();
            return view;
        }

        public void Detach()
        {
            Hide();
            _ctx = null;
            if (_guidePoint != null)
                Destroy(_guidePoint.gameObject);
            gameObject.SetActive(false);
        }

        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            HudUiKit.ClearChildren(transform);
            var canvas = GetComponent<Canvas>() ? GetComponent<Canvas>() : gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 900;
            var scaler = GetComponent<CanvasScaler>() ? GetComponent<CanvasScaler>() : gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();
            _root = (RectTransform)transform;

            BuildHighlight();
            BuildMarker();
            BuildCard();
            gameObject.SetActive(false);
#endif
        }

#if UNITY_EDITOR

        private void BuildCard()
        {
            _card = HudUiKit.NewRect("Objective", _root);
            HudUiKit.Place(_card, new Vector2(0f, 1f), new Vector2(36f, -150f), new Vector2(CardWidth, 120f), new Vector2(0f, 1f));
            _cardGroup = _card.gameObject.AddComponent<CanvasGroup>();
            _cardGroup.alpha = 0f;

            _back = _card.gameObject.AddComponent<Image>();
            _back.color = Backing;
            _back.raycastTarget = false;

            var layout = _card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 18, 12, 14);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = _card.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Image bar = HudUiKit.NewImage("Accent", _card, null, Accent);
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            bar.rectTransform.anchorMin = Vector2.zero;
            bar.rectTransform.anchorMax = new Vector2(0f, 1f);
            bar.rectTransform.pivot = new Vector2(0f, 0.5f);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.rectTransform.sizeDelta = new Vector2(5f, 0f);

            _title = Line("Title", 34f, HudUiKit.Title);
            _title.fontStyle = FontStyles.Bold;
            _goal = Line("Goal", 24f, HudUiKit.Value);
            _progress = Line("Progress", 24f, Accent);
            _skip = Line("Skip", 15f, new Color(HudUiKit.Label.r, HudUiKit.Label.g, HudUiKit.Label.b, 0.7f));
            _skip.text = "Backspace 건너뛰기 · 길게 종료";

            Image skipBack = HudUiKit.NewImage("SkipBar", _card, null, new Color(1f, 1f, 1f, 0.08f));
            skipBack.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            skipBack.rectTransform.anchorMin = Vector2.zero;
            skipBack.rectTransform.anchorMax = new Vector2(1f, 0f);
            skipBack.rectTransform.pivot = new Vector2(0.5f, 0f);
            skipBack.rectTransform.anchoredPosition = Vector2.zero;
            skipBack.rectTransform.sizeDelta = new Vector2(0f, 3f);
            _skipFill = HudUiKit.NewImage("Fill", skipBack.transform, null, Accent);
            HudUiKit.Stretch(_skipFill.rectTransform);
            _skipFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        }

        private TMP_Text Line(string name, float size, Color color)
        {
            TMP_Text text = HudUiKit.NewText(name, _card, "", size, color, TextAlignmentOptions.TopLeft);
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        private void BuildHighlight()
        {
            _highlight = HudUiKit.NewRect("Highlight", _root);
            _highlight.pivot = new Vector2(0.5f, 0.5f);
            _highlight.anchorMin = _highlight.anchorMax = Vector2.zero;
            _highlightGroup = _highlight.gameObject.AddComponent<CanvasGroup>();
            _highlightGroup.alpha = 0f;

            const float t = 2f;
            Edge(new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, t));
            Edge(new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, t));
            Edge(new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(t, 0f));
            Edge(new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(t, 0f));
        }

        private void Edge(Vector2 min, Vector2 max, Vector2 thickness)
        {
            Image line = HudUiKit.NewImage("Edge", _highlight, null, Accent);
            RectTransform r = line.rectTransform;
            r.anchorMin = min;
            r.anchorMax = max;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = thickness;
            r.anchoredPosition = Vector2.zero;
        }

        private void BuildMarker()
        {
            _marker = HudUiKit.NewRect("TargetMarker", _root);
            _marker.anchorMin = _marker.anchorMax = Vector2.zero;
            _marker.sizeDelta = new Vector2(90f, 90f);
            Image ring = HudUiKit.NewImage("Ring", _marker, HudUiKit.Load("slot_circle_frame"), HudUiKit.Gold);
            HudUiKit.Stretch(ring.rectTransform);
            Image arrow = HudUiKit.NewImage("Arrow", _marker, null, HudUiKit.Gold);
            HudUiKit.Place(arrow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 26f), new Vector2(16f, 16f), new Vector2(0.5f, 0.5f));
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            TMP_Text label = HudUiKit.NewText("Label", _marker, "목표", 16f, HudUiKit.Gold, TextAlignmentOptions.Center, 3f);
            HudUiKit.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 54f), new Vector2(120f, 24f));
            _marker.gameObject.SetActive(false);

            _edgeArrow = HudUiKit.NewRect("EdgeArrow", _root);
            _edgeArrow.anchorMin = _edgeArrow.anchorMax = Vector2.zero;
            _edgeArrow.sizeDelta = new Vector2(60f, 60f);
            foreach (float sign in new[] { 1f, -1f })
            {
                Image bar = HudUiKit.NewImage("Chevron", _edgeArrow, null, HudUiKit.Gold);
                HudUiKit.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, sign * 9f), new Vector2(30f, 5f));
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -sign * 38f);
            }
            _edgeDistance = HudUiKit.NewText("Distance", _root, "", 16f, HudUiKit.Gold, TextAlignmentOptions.Center, 1f);
            _edgeDistance.rectTransform.anchorMin = _edgeDistance.rectTransform.anchorMax = Vector2.zero;
            _edgeDistance.rectTransform.sizeDelta = new Vector2(100f, 24f);
            _edgeArrow.gameObject.SetActive(false);
            _edgeDistance.gameObject.SetActive(false);
        }

#endif

        public void ShowFull(TutorialStep step, bool waiting = true)
        {
            SetTexts(step);
            PopIn();
        }

        public void ShowObjective(TutorialStep step, bool pop)
        {
            SetTexts(step);
            if (pop)
                PopIn();
        }

        public void DockBottom(float y)
        {
            _card.anchorMin = _card.anchorMax = new Vector2(0.5f, 0f);
            _card.pivot = new Vector2(0.5f, 0f);
            _card.anchoredPosition = new Vector2(0f, y);
        }

        public void SetBanner(bool banner)
        {
            if (_banner == banner)
                return;

            _banner = banner;
            _back.color = banner ? new Color(0f, 0f, 0f, 0.94f) : Backing;
            Canvas canvas = GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = banner ? 1100 : 900;

            if (banner)
            {
                _cardAnchor = _card.anchorMin;
                _cardPivot = _card.pivot;
                _cardPosition = _card.anchoredPosition;
                _cardSaved = true;
                _card.anchorMin = _card.anchorMax = _card.pivot = new Vector2(1f, 0f);
                _card.anchoredPosition = new Vector2(-112f, 292f);
                _card.sizeDelta = new Vector2(440f, _card.sizeDelta.y);
            }
            else if (_cardSaved)
            {
                _card.anchorMin = _card.anchorMax = _cardAnchor;
                _card.pivot = _cardPivot;
                _card.anchoredPosition = _cardPosition;
                _card.sizeDelta = new Vector2(CardWidth, _card.sizeDelta.y);
                _cardSaved = false;
            }
        }

        public void SetProgress(string text) => SetLine(_progress, text);

        public void SetAnchor(RectTransform anchor) => _anchor = anchor;

        public void SetPaused(bool paused) { }

        public void SetWorldTarget(Transform target, bool guide)
        {
            _worldTarget = target;
            _guideMode = guide;
        }

        public void SetGuidePoint(Vector3? point)
        {
            if (point.HasValue)
            {
                if (_guidePoint == null)
                    _guidePoint = new GameObject("TutorialGuidePoint").transform;
                _guidePoint.position = point.Value;
                _worldTarget = _guidePoint;
                _guideMode = true;
            }
            else if (_worldTarget == _guidePoint)
            {
                _worldTarget = null;
            }
        }

        private Transform _guidePoint;

        public void SetSkipFill(float fill) =>
            _skipFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);

        public void FlashDone()
        {
            _title.color = Accent;
            SetLine(_progress, "완료");
        }

        public void Hide()
        {
            SetBanner(false);
            _cardGroup.DOKill();
            _cardGroup.DOFade(0f, 0.2f).SetUpdate(true);
            _anchor = null;
            _worldTarget = null;
        }

        private void LateUpdate()
        {
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
            UpdateHighlight(pulse);
            UpdateMarker(pulse);
        }

        private void UpdateHighlight(float pulse)
        {
            if (_anchor == null || !_anchor.gameObject.activeInHierarchy)
            {
                _highlightGroup.alpha = Mathf.MoveTowards(_highlightGroup.alpha, 0f, Time.unscaledDeltaTime * 6f);
                return;
            }

            Canvas source = _anchor.GetComponentInParent<Canvas>();
            Camera cam = source != null && source.renderMode != RenderMode.ScreenSpaceOverlay ? source.worldCamera : null;
            var corners = new Vector3[4];
            _anchor.GetWorldCorners(corners);
            Vector2 min = new(float.MaxValue, float.MaxValue), max = new(float.MinValue, float.MinValue);
            foreach (Vector3 corner in corners)
            {
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, corner);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out Vector2 local);
                local += _root.rect.size * 0.5f;
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }

            const float pad = 10f;
            _highlight.anchoredPosition = (min + max) * 0.5f;
            _highlight.sizeDelta = max - min + Vector2.one * pad * 2f;
            _highlight.SetAsLastSibling();
            _card.SetAsLastSibling();
            _highlightGroup.alpha = Mathf.MoveTowards(_highlightGroup.alpha, 0.5f + 0.5f * pulse, Time.unscaledDeltaTime * 8f);
        }

        private void UpdateMarker(float pulse)
        {
            Camera cam = Camera.main;
            bool show = _worldTarget != null && cam != null;
            if (!show)
            {
                _marker.gameObject.SetActive(false);
                _edgeArrow.gameObject.SetActive(false);
                _edgeDistance.gameObject.SetActive(false);
                return;
            }

            Vector3 world = _worldTarget.position + Vector3.up * 1.2f;
            Vector3 screen = cam.WorldToScreenPoint(world);
            Vector2 size = _root.rect.size;
            float scale = size.x / Mathf.Max(1f, Screen.width);
            Vector2 pos = new Vector2(screen.x, screen.y) * scale;
            bool inFront = screen.z > 0f;
            bool onScreen = inFront && pos.x > 60f && pos.x < size.x - 60f && pos.y > 60f && pos.y < size.y - 60f;

            _marker.gameObject.SetActive(onScreen);
            if (onScreen)
            {
                _marker.anchoredPosition = pos;
                _marker.localScale = Vector3.one * (0.9f + 0.1f * pulse);
            }

            bool edge = !onScreen && _guideMode;
            _edgeArrow.gameObject.SetActive(edge);
            _edgeDistance.gameObject.SetActive(edge);
            if (!edge)
                return;

            Vector2 center = size * 0.5f;
            Vector2 dir = pos - center;
            if (!inFront)
                dir = -dir;
            if (dir.sqrMagnitude < 0.01f)
                dir = Vector2.up;
            dir.Normalize();

            float margin = 70f;
            float tx = dir.x != 0f ? (center.x - margin) / Mathf.Abs(dir.x) : float.MaxValue;
            float ty = dir.y != 0f ? (center.y - margin) / Mathf.Abs(dir.y) : float.MaxValue;
            Vector2 edgePos = center + dir * Mathf.Min(tx, ty);
            _edgeArrow.anchoredPosition = edgePos;
            _edgeArrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            _edgeArrow.localScale = Vector3.one * (0.9f + 0.15f * pulse);
            _edgeDistance.rectTransform.anchoredPosition = edgePos - dir * 46f;

            float meters = _ctx.Player != null ? Vector3.Distance(_ctx.Player.transform.position, _worldTarget.position) : 0f;
            _edgeDistance.text = $"{meters:0}m";
        }

        private void SetTexts(TutorialStep step)
        {
            _title.color = HudUiKit.Title;
            SetLine(_title, step.TitleText(_ctx));
            SetLine(_goal, step.GoalText(_ctx));
            SetLine(_progress, null);
        }

        private static void SetLine(TMP_Text label, string text)
        {
            text ??= "";
            if (label.text != text)
                label.text = text;
            bool show = text.Length > 0;
            if (label.gameObject.activeSelf != show)
                label.gameObject.SetActive(show);
        }

        private void PopIn()
        {
            _cardGroup.DOKill();
            _cardGroup.alpha = 0f;
            _cardGroup.DOFade(1f, 0.2f).SetUpdate(true);
        }

        private void OnDestroy()
        {
            if (_guidePoint != null)
                Destroy(_guidePoint.gameObject);
            DOTween.Kill(_card);
            DOTween.Kill(_cardGroup);
        }
    }
}
