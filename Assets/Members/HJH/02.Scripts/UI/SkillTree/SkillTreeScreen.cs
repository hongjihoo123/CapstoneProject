using System;
using System.Collections.Generic;
using System.Text;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using DG.Tweening;
using Members.KYR._01.Scripts.Enchant;
using Members.KYR._01.Scripts.Enchant.Data;
using Members.KYR._01.Scripts.Enchant.So;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class SkillTreeScreen : MonoBehaviour, IUiBake
    {
        private const float LineThickness = 4f;
        private const float BusGap = 40f;

        public static SkillTreeScreen Current { get; private set; }
        public static bool IsOpen => Current != null;

        [Header("부품 (레이아웃 굽기가 채움)")]
        [SerializeField] private RectTransform window;
        [SerializeField] private CanvasGroup windowGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text soulText;
        [SerializeField] private RectTransform tabRow;
        [SerializeField] private RectTransform graphContent;
        [SerializeField] private TMP_Text emptyText;
        [SerializeField] private SkillTreeNodeView nodeTemplate;
        [SerializeField] private Image lineTemplate;
        [SerializeField] private Button tabTemplate;

        [Header("고른 노드 패널")]
        [SerializeField] private TMP_Text nodeName;
        [SerializeField] private TMP_Text nodeKind;
        [SerializeField] private TMP_Text nodeRank;
        [SerializeField] private TMP_Text nodeEffect;
        [SerializeField] private TMP_Text nodeDesc;
        [SerializeField] private TMP_Text nodeMessage;
        [SerializeField] private Button learnButton;
        [SerializeField] private TMP_Text learnLabel;
        [SerializeField] private Button refundButton;
        [SerializeField] private TMP_Text refundLabel;

        [Header("캐릭터 / 원소 전환")]
        [SerializeField, Tooltip("캐릭터와 상관없이 모두에게 공통인 원소 트리")] private EnchantTree elementTree;
        [SerializeField] private Button modeCharacterButton;
        [SerializeField] private Button modeElementButton;

        [Header("추천 경로")]
        [SerializeField] private List<SkillRoute> routes = new();
        [SerializeField] private RectTransform routeBox;
        [SerializeField] private TMP_Text routeTitle;
        [SerializeField] private TMP_Text routeNext;

        [Serializable]
        private struct NamedIcon
        {
            public string name;
            public Sprite sprite;
        }

        [Header("아이콘")]
        [SerializeField] private List<NamedIcon> nodeIcons = new();
        [SerializeField] private List<NamedIcon> tabIcons = new();
        [SerializeField] private Image panelIcon;
        [SerializeField] private Image panelIconFrame;

        [Header("색")]
        [SerializeField] private Color lineColor = new(0.2f, 0.36f, 0.52f, 1f);
        [SerializeField] private Color lineOnColor = new(0.75f, 0.9f, 1f, 1f);
        [SerializeField] private Color tabOffText = new(0.56f, 0.66f, 0.76f, 1f);
        [SerializeField] private Color tabOnText = new(0.88f, 0.94f, 1f, 1f);
        [SerializeField] private Color warnColor = new(0.91f, 0.5f, 0.42f, 1f);
        [SerializeField] private Color goodColor = new(0.42f, 0.77f, 0.56f, 1f);

        private sealed class Edge
        {
            public string parent;
            public string child;
            public List<Image> parts = new();
        }

        private readonly Dictionary<string, SkillTreeNodeView> _views = new();
        private readonly List<Edge> _edges = new();
        private readonly List<(Button button, TMP_Text label, TMP_Text spent, Image icon, GameObject ring, GameObject underline)> _tabs = new();
        private List<string> _tabNames = new();
        private EnchantTree _tree;
        private EnchantTree _characterTree;
        private string _characterName;
        private bool _element;
        private string _tab;
        private string _selected;
        private Action _onClosed;
        private bool _closing;
        private SkillRoute _route;
        private string _nextId;

        public SkillRoute Route => _route;
        public EnchantTree Tree => _tree;
        public RectTransform RouteAnchor => routeBox;
        public RectTransform LearnAnchor => learnButton != null ? (RectTransform)learnButton.transform : null;
        public bool IsNextSelected => !string.IsNullOrEmpty(_nextId) && _selected == _nextId;

        private static float RadiusOf(EnchantNodeKind kind) => kind switch
        {
            EnchantNodeKind.Stat => 31f,
            EnchantNodeKind.Ability => 35f,
            EnchantNodeKind.Entry => 41f,
            _ => 51f,
        };

        public static SkillTreeScreen Open(SkillTreeScreen prefab, EnchantTree tree, string characterName, Action onClosed = null)
        {
            if (Current != null)
                return Current;
            if (prefab == null)
            {
                Debug.LogError("[SkillTreeScreen] 프리팹이 연결되지 않았습니다 (CharacterPickScreen 의 Skill Tree Prefab).");
                return null;
            }

            SkillTreeScreen screen = Instantiate(prefab);
            screen.name = prefab.name;
            screen._onClosed = onClosed;
            screen.Init(tree, characterName);
            return screen;
        }

        private void Init(EnchantTree tree, string characterName)
        {
            Current = this;
            HudUiKit.EnsureEventSystem();
            SkillTreeProgress.EnsureLoaded();
            SkillTreeProgress.Changed += OnProgressChanged;

            _characterTree = tree;
            _characterName = characterName;
            nodeTemplate.gameObject.SetActive(false);
            lineTemplate.gameObject.SetActive(false);
            tabTemplate.gameObject.SetActive(false);

            titleText.text = "스킬 트리";
            ApplyTree(tree, characterName);
            RefreshModeButtons();

            windowGroup.alpha = 0f;
            windowGroup.DOFade(1f, 0.15f).SetUpdate(true);
            Vector2 home = window.anchoredPosition;
            window.anchoredPosition = home + new Vector2(0f, -16f);
            window.DOAnchorPosY(home.y, 0.2f).SetEase(Ease.OutQuad).SetUpdate(true);
        }

        private void ApplyTree(EnchantTree tree, string subtitle)
        {
            _tree = tree;
            _selected = null;
            _nextId = null;
            _route = routes.Find(r => r != null && tree != null && r.Tree == tree);
            if (routeBox != null)
                routeBox.gameObject.SetActive(_route != null);
            subtitleText.text = subtitle;
            _subtitleBase = subtitle;

            if (tree == null || tree.Nodes.Count == 0)
            {
                foreach (var t in _tabs)
                    Destroy(t.button.gameObject);
                _tabs.Clear();
                for (int i = graphContent.childCount - 1; i >= 0; i--)
                    Destroy(graphContent.GetChild(i).gameObject);
                _views.Clear();
                _edges.Clear();
                emptyText.gameObject.SetActive(true);
                emptyText.text = "준비 중";
                SetPanelEmpty();
                RefreshSoul();
            }
            else
            {
                emptyText.gameObject.SetActive(false);
                BuildTabs();
                SelectTab(_tabNames.Count > 0 ? _tabNames[0] : string.Empty);
                ShowNextRecommended();
            }
        }

        public void ShowCharacterTree() => SwitchMode(false);

        public void ShowElementTree() => SwitchMode(true);

        private void SwitchMode(bool element)
        {
            if (_element == element || _closing)
                return;
            if (element && elementTree == null)
                return;
            _element = element;
            ApplyTree(element ? elementTree : _characterTree, element ? "원소 (모든 캐릭터 공통)" : _characterName);
            RefreshModeButtons();
        }

        private void RefreshModeButtons()
        {
            Paint(modeCharacterButton, !_element);
            Paint(modeElementButton, _element);
            if (modeElementButton != null)
                modeElementButton.gameObject.SetActive(elementTree != null);
        }

        private void Paint(Button button, bool on)
        {
            if (button == null)
                return;
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
                label.color = on ? tabOnText : tabOffText;
            Transform bar = button.transform.Find("Underline");
            if (bar != null)
                bar.gameObject.SetActive(on);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Close();
        }

        private void OnDestroy()
        {
            SkillTreeProgress.Changed -= OnProgressChanged;
            if (Current == this)
                Current = null;
        }

        public void Close()
        {
            if (_closing)
                return;
            _closing = true;
            SkillTreeProgress.Changed -= OnProgressChanged;
            windowGroup.interactable = false;
            windowGroup.DOFade(0f, 0.12f).SetUpdate(true).OnComplete(() =>
            {
                _onClosed?.Invoke();
                Destroy(gameObject);
            });
        }

        public void OnLearnClicked()
        {
            EnchantTreeNode node = SelectedNode;
            if (node == null)
                return;
            if (!SkillTreeProgress.TryLearn(_tree, node))
                Refresh();
        }

        public void OnRefundClicked()
        {
            EnchantTreeNode node = SelectedNode;
            if (node != null)
                SkillTreeProgress.TryRefund(_tree, node);
        }

        public void OnRefundAllClicked()
        {
            if (_tree != null)
                SkillTreeProgress.RefundAll(_tree);
        }

        public void ShowNextRecommended()
        {
            if (_route == null || !_route.TryGetNext(out SkillRoute.Step step))
                return;

            EnchantTreeNode node = _tree.FindNode(step.nodeId);
            if (node == null)
                return;
            if (!SkillTreeProgress.SameTab(node.tab, _tab))
                SelectTab(node.tab);
            Select(node.id);
        }

        private EnchantTreeNode SelectedNode => _tree != null && !string.IsNullOrEmpty(_selected) ? _tree.FindNode(_selected) : null;

        private void OnProgressChanged() => Refresh();

        private void BuildTabs()
        {
            _tabNames = SkillTreeProgress.TabsOf(_tree);
            foreach (var t in _tabs)
                Destroy(t.button.gameObject);
            _tabs.Clear();

            foreach (string name in _tabNames)
            {
                string tabName = name;
                Button button = Instantiate(tabTemplate, tabRow);
                button.gameObject.SetActive(true);
                button.name = "Tab_" + tabName;
                TMP_Text[] texts = button.GetComponentsInChildren<TMP_Text>(true);
                texts[0].text = string.IsNullOrEmpty(tabName) ? "전체" : tabName;
                button.onClick.AddListener(() => SelectTab(tabName));
                Image icon = button.transform.Find("Icon").GetComponent<Image>();
                Sprite testIcon = _tree.Nodes.Exists(IsTestNode) ? IconIn(tabIcons, "kt_" + tabName) : null;
                icon.sprite = testIcon != null ? testIcon : IconIn(tabIcons, tabName);
                icon.enabled = icon.sprite != null;
                _tabs.Add((button, texts[0], texts[1], icon, button.transform.Find("Ring").gameObject, button.transform.Find("Underline").gameObject));
            }
        }

        private const string UltimateTab = "궁극기";
        private string _subtitleBase;

        private static string UltimateRuleText() =>
            $"치명타 {CritSystem.UltDefaultNeed}회({CritSystem.UltDefaultWindow:0.#}초 안) → 궁극기 초기화, 최대{CritSystem.UltDefaultChainCap}회";

        private void SelectTab(string tab)
        {
            _tab = tab;
            _selected = null;
            if (_subtitleBase != null)
                subtitleText.text = SkillTreeProgress.SameTab(tab, UltimateTab) ? UltimateRuleText() : _subtitleBase;
            BuildGraph();
            Refresh();
        }

        private void BuildGraph()
        {
            for (int i = graphContent.childCount - 1; i >= 0; i--)
                Destroy(graphContent.GetChild(i).gameObject);
            _views.Clear();
            _edges.Clear();

            var inTab = new Dictionary<string, EnchantTreeNode>();
            foreach (EnchantTreeNode node in _tree.Nodes)
            {
                if (node != null && !string.IsNullOrEmpty(node.id) && SkillTreeProgress.SameTab(node.tab, _tab))
                    inTab[node.id] = node;
            }

            foreach (EnchantTreeLink link in _tree.Links)
            {
                if (link == null || !inTab.TryGetValue(link.parentId, out EnchantTreeNode parent) || !inTab.TryGetValue(link.childId, out EnchantTreeNode child))
                    continue;
                var edge = new Edge { parent = parent.id, child = child.id };
                DrawEdge(edge, parent, child);
                _edges.Add(edge);
            }

            foreach (EnchantTreeNode node in inTab.Values)
            {
                SkillTreeNodeView view = Instantiate(nodeTemplate, graphContent);
                view.gameObject.SetActive(true);
                view.name = "Node_" + node.id;
                ((RectTransform)view.transform).anchoredPosition = LocalOf(node);
                view.Bind(node.id, node.displayName, node.kind, IconIn(nodeIcons, node.id), IsWired(node));
                string id = node.id;
                view.Button.onClick.AddListener(() => Select(id));
                _views[node.id] = view;
            }
        }

        private static Vector2 LocalOf(EnchantTreeNode node) => new(node.position.x - 400f, -node.position.y);

        private static Sprite IconIn(List<NamedIcon> list, string name)
        {
            foreach (NamedIcon icon in list)
                if (icon.name == name)
                    return icon.sprite;
            return null;
        }

        private void ShowPanelIcon(Sprite sprite)
        {
            if (panelIcon == null)
                return;
            panelIcon.sprite = sprite;
            panelIcon.enabled = sprite != null;
            panelIconFrame.enabled = sprite != null;
        }

        private void DrawEdge(Edge edge, EnchantTreeNode parent, EnchantTreeNode child)
        {
            Vector2 p = LocalOf(parent);
            Vector2 c = LocalOf(child);
            float rp = RadiusOf(parent.kind);
            float rc = RadiusOf(child.kind);

            if (Mathf.Abs(p.y - c.y) < 2f)
            {
                float dir = c.x > p.x ? 1f : -1f;
                Segment(edge, new Vector2(p.x + dir * rp, p.y), new Vector2(c.x - dir * rc, c.y));
                return;
            }

            bool parentIsTop = p.y > c.y;
            Vector2 top = parentIsTop ? p : c;
            Vector2 bottom = parentIsTop ? c : p;
            float rt = parentIsTop ? rp : rc;
            float rb = parentIsTop ? rc : rp;
            float mid = bottom.y + Mathf.Max(BusGap, rb + 10f);
            Segment(edge, new Vector2(top.x, top.y - rt), new Vector2(top.x, mid));
            if (!Mathf.Approximately(top.x, bottom.x))
                Segment(edge, new Vector2(top.x, mid), new Vector2(bottom.x, mid));
            Segment(edge, new Vector2(bottom.x, mid), new Vector2(bottom.x, bottom.y + rb));
        }

        private void Segment(Edge edge, Vector2 a, Vector2 b)
        {
            Image line = Instantiate(lineTemplate, graphContent);
            line.gameObject.SetActive(true);
            line.name = "Line";
            RectTransform rect = line.rectTransform;
            rect.anchoredPosition = (a + b) * 0.5f;
            Vector2 size = new(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
            rect.sizeDelta = new Vector2(Mathf.Max(size.x, LineThickness), Mathf.Max(size.y, LineThickness));
            edge.parts.Add(line);
        }

        private void Select(string id)
        {
            _selected = id;
            Refresh();
        }

        private void Refresh()
        {
            if (_tree == null)
                return;

            if (!string.IsNullOrEmpty(_selected) && !IsVisible(_tree.FindNode(_selected)))
                _selected = null;

            RefreshSoul();
            RefreshRoute();

            foreach (var pair in _views)
            {
                EnchantTreeNode node = _tree.FindNode(pair.Key);
                bool visible = IsVisible(node);
                pair.Value.gameObject.SetActive(visible);
                if (!visible)
                    continue;
                pair.Value.Show(SkillTreeProgress.Rank(_tree, node), Mathf.Max(1, node.maxRank), SkillTreeProgress.IsOpen(_tree, node), pair.Key == _selected);
                pair.Value.ShowRoute(_route != null ? _route.OrderOf(pair.Key) : 0, pair.Key == _nextId);
            }

            foreach (Edge edge in _edges)
            {
                EnchantTreeNode parent = _tree.FindNode(edge.parent);
                EnchantTreeNode child = _tree.FindNode(edge.child);
                bool shown = IsVisible(parent) && IsVisible(child);
                bool on = SkillTreeProgress.Rank(_tree, parent) > 0 && SkillTreeProgress.Rank(_tree, child) > 0;
                foreach (Image part in edge.parts)
                {
                    part.gameObject.SetActive(shown);
                    part.color = on ? lineOnColor : lineColor;
                }
            }

            for (int i = 0; i < _tabs.Count; i++)
            {
                bool on = SkillTreeProgress.SameTab(_tabNames[i], _tab);
                var tab = _tabs[i];
                tab.ring.SetActive(on);
                tab.underline.SetActive(on);
                tab.label.color = tab.icon.color = on ? tabOnText : tabOffText;
                EnchantTreeNode next = string.IsNullOrEmpty(_nextId) ? null : _tree.FindNode(_nextId);
                bool recommended = next != null && SkillTreeProgress.SameTab(next.tab, _tabNames[i]);
                tab.spent.text = SkillTreeProgress.SpentInTab(_tree, _tabNames[i]).ToString();
                tab.spent.color = recommended ? new Color(0.62f, 0.88f, 1f) : on ? tabOnText : tabOffText;
            }

            RefreshPanel();
        }

        private void RefreshRoute()
        {
            _nextId = null;
            if (_route == null || routeBox == null)
                return;

            _route.Count(out int done, out int total);
            routeTitle.text = $"추천 경로 {_route.Title}   <color=#8FA9C2>{done}/{total}</color>";
            if (!_route.TryGetNext(out SkillRoute.Step step))
            {
                routeNext.text = done >= total ? "추천 완료" : "이어지는 추천 없음";
                return;
            }

            _nextId = step.nodeId;
            EnchantTreeNode node = _tree.FindNode(step.nodeId);
            bool short_ = SkillTreeProgress.Soul < node.cost;
            string label = IsRevealed(node) ? node.displayName : "???";
            routeNext.text = $"다음  <color=#9FE0FF>{node.tab} {label}</color>  ({node.cost} 소울{(short_ ? ", 부족" : "")})";
        }

        private void RefreshSoul() => soulText.text = "소울  <color=#9FE0FF>" + SkillTreeProgress.Soul + "</color>";

        private void SetPanelEmpty()
        {
            nodeName.text = "노드 선택";
            ShowPanelIcon(null);
            nodeKind.text = string.Empty;
            nodeRank.text = string.Empty;
            nodeEffect.text = string.Empty;
            nodeDesc.text = SkillTreeProgress.SameTab(_tab, UltimateTab) ? UltimateRuleText() : string.Empty;
            nodeMessage.text = string.Empty;
            learnButton.gameObject.SetActive(false);
            refundButton.gameObject.SetActive(false);
        }

        private void RefreshPanel()
        {
            EnchantTreeNode node = SelectedNode;
            if (node == null || !SkillTreeProgress.SameTab(node.tab, _tab))
            {
                SetPanelEmpty();
                return;
            }

            int rank = SkillTreeProgress.Rank(_tree, node);
            int max = Mathf.Max(1, node.maxRank);
            nodeName.text = node.displayName;
            ShowPanelIcon(IconIn(nodeIcons, node.id));
            nodeKind.text = KindLabel(node.kind);
            bool repeats = IsWired(node) && (node.kind == EnchantNodeKind.Entry || node.kind == EnchantNodeKind.Stat)
                && (node.description == null || !node.description.Contains("("));
            nodeDesc.text = IsScripted(node) || repeats ? string.Empty : node.description;
            if (_route != null && _route.OrderOf(node.id) > 0)
                nodeKind.text += $"   추천 {_route.OrderOf(node.id)}";

            nodeRank.text = $"랭크 {rank}/{max}   랭크당 비용 <color=#9FE0FF>{node.cost}</color>";
            nodeEffect.text = IsScripted(node) ? node.description : IsWired(node) ? EffectLines(node, rank, max) : "<color=#8FA9C2>준비 중</color>";

            EnchantLearnResult result = SkillTreeProgress.CanLearn(_tree, node);
            learnButton.gameObject.SetActive(true);
            refundButton.gameObject.SetActive(true);
            learnButton.interactable = result == EnchantLearnResult.Ok;
            learnLabel.text = result == EnchantLearnResult.MaxRank ? "최대 랭크" : $"배우기  ({node.cost})";
            refundButton.interactable = SkillTreeProgress.CanRefund(_tree, node);
            refundLabel.text = $"되돌리기  (+{SkillTreeProgress.RefundOf(node)})";

            nodeMessage.color = result == EnchantLearnResult.Ok ? goodColor : warnColor;
            nodeMessage.text = result switch
            {
                EnchantLearnResult.Ok => string.Empty,
                EnchantLearnResult.Locked => "선행 노드 필요",
                EnchantLearnResult.NotEnoughCurrency => $"소울 부족 {SkillTreeProgress.Soul} / {node.cost}",
                EnchantLearnResult.Exclusive => "택일 노드",
                EnchantLearnResult.MaxRank => string.Empty,
                _ => string.Empty,
            };
        }

        private bool IsVisible(EnchantTreeNode node) => IsTestNode(node) || IsRevealed(node) || IsPreview(node);

        private static bool IsTestNode(EnchantTreeNode node) => node != null && node.id.StartsWith("kt_");

        private bool IsPreview(EnchantTreeNode node)
        {
            if (node == null || _tree == null)
                return false;
            foreach (EnchantTreeLink link in _tree.Links)
            {
                if (link != null && link.childId == node.id && IsRevealed(_tree.FindNode(link.parentId)))
                    return true;
            }
            return false;
        }

        private bool IsRevealed(EnchantTreeNode node) =>
            node != null && (SkillTreeProgress.Rank(_tree, node) > 0 || SkillTreeProgress.IsOpen(_tree, node));

        private static bool IsWired(EnchantTreeNode node) => node.SkillEffects.Count > 0 || node.Effects.Count > 0 || IsScripted(node);

        private static bool IsScripted(EnchantTreeNode node) => IsTestNode(node) || node.id.StartsWith("sn_") || node.id.StartsWith("fire_");

        private static string EffectLines(EnchantTreeNode node, int rank, int max)
        {
            var text = new StringBuilder();
            if (rank > 0)
                text.Append("<color=#8FA9C2>지금</color>   ").Append(EnchantText.Effects(node, rank, ", "));
            if (rank < max)
            {
                if (text.Length > 0)
                    text.Append('\n');
                text.Append("<color=#8FA9C2>다음</color>   ").Append(EnchantText.Effects(node, rank + 1, ", "));
            }
            return text.ToString();
        }

        private static string KindLabel(EnchantNodeKind kind) => kind switch
        {
            EnchantNodeKind.Entry => "계열 입구",
            EnchantNodeKind.Stat => "스탯 노드",
            EnchantNodeKind.Ability => "특성 노드",
            _ => "핵심 노드",
        };

#if UNITY_EDITOR
        private const float WindowWidth = 1840f;
        private const float WindowHeight = 1056f;
        private const float Pad = 48f;
        private const float GraphWidth = 1240f;
        private const float GraphHeight = 812f;
        private const float SideWidth = 480f;
        private const string Art = "Assets/Members/HJH/UI/Icons/SkillTree/";

        private static readonly Color Dim = new(0.02f, 0.02f, 0.018f, 0.93f);
        private static readonly Color BgColor = new(0.066f, 0.064f, 0.058f, 1f);
        private static readonly Color PlateColor = new(0.05f, 0.048f, 0.043f, 0.85f);
        private static readonly Color EdgeColor = new(0.2f, 0.4f, 0.58f, 1f);
        private static readonly Color Fg = new(0.914f, 0.902f, 0.863f, 1f);
        private static readonly Color Muted = new(0.608f, 0.592f, 0.541f, 1f);
        private static readonly Color GoldColor = new(0.62f, 0.88f, 1f, 1f);

        private static Sprite Sprite(string name)
        {
            var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
            if (sprite == null)
                Debug.LogError("[SkillTreeScreen] 그림이 없습니다: " + Art + name + ".png");
            return sprite;
        }

        public void SetIcons(Dictionary<string, string> nodes, Dictionary<string, string> tabs)
        {
            nodeIcons = new List<NamedIcon>();
            foreach (var pair in nodes)
                nodeIcons.Add(new NamedIcon { name = pair.Key, sprite = Sprite("icon_" + pair.Value) });
            tabIcons = new List<NamedIcon>();
            foreach (var pair in tabs)
                tabIcons.Add(new NamedIcon { name = pair.Key, sprite = Sprite("icon_" + pair.Value) });
        }

        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
            HudUiKit.ClearChildren(transform);
            routeBox = null;

            var canvas = GetComponent<Canvas>() ? GetComponent<Canvas>() : gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = GetComponent<CanvasScaler>() ? GetComponent<CanvasScaler>() : gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            Image dim = HudUiKit.NewImage("Dim", transform, null, Dim);
            HudUiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            Image panel = HudUiKit.NewImage("Window", transform, null, BgColor);
            HudUiKit.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(WindowWidth, WindowHeight));
            panel.raycastTarget = true;
            window = panel.rectTransform;
            windowGroup = panel.gameObject.AddComponent<CanvasGroup>();

            titleText = Label("Title", window, "스킬 트리", 40f, Fg, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(Pad, -30f), new Vector2(300f, 52f));
            titleText.fontStyle = FontStyles.Bold;
            subtitleText = Label("Subtitle", window, "", 19f, Muted, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(Pad + 230f, -48f), new Vector2(900f, 30f));
            soulText = Label("Soul", window, "소울  60", 34f, Fg, TextAlignmentOptions.TopRight, new Vector2(1f, 1f), new Vector2(-Pad - 200f, -34f), new Vector2(360f, 48f));
            Button close = TextButton("Close", window, "ESC  닫기", new Vector2(1f, 1f), new Vector2(-Pad, -32f), new Vector2(170f, 50f), 19f, null, out _);
            Wire(close, Close);

            tabRow = HudUiKit.NewRect("Tabs", window);
            HudUiKit.Place(tabRow, new Vector2(0f, 1f), new Vector2(Pad, -112f), new Vector2(GraphWidth, 82f));
            var tabs = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabs.spacing = 4f;
            tabs.childAlignment = TextAnchor.MiddleLeft;
            tabs.childControlWidth = false;
            tabs.childControlHeight = false;
            tabs.childForceExpandWidth = false;
            tabs.childForceExpandHeight = false;

            Image graph = HudUiKit.NewImage("Graph", window, Sprite("bg_paper"), Color.white);
            HudUiKit.Place(graph.rectTransform, new Vector2(0f, 1f), new Vector2(Pad, -204f), new Vector2(GraphWidth, GraphHeight));
            graph.raycastTarget = true;
            graph.gameObject.AddComponent<RectMask2D>();
            graphContent = HudUiKit.NewRect("Content", graph.transform);
            HudUiKit.Place(graphContent, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(10f, 10f));
            emptyText = Label("Empty", graph.transform, "", 28f, Muted, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 60f));
            emptyText.gameObject.SetActive(false);

            BuildSide();
            BuildTemplates();
            BakeRouteParts();
            SetPanelEmpty();
            RefreshSoul();
        }

        private void BuildSide()
        {
            Image side = HudUiKit.NewImage("Side", window, Sprite("bg_paper"), new Color(0.82f, 0.82f, 0.82f, 1f));
            HudUiKit.Place(side.rectTransform, new Vector2(1f, 1f), new Vector2(-Pad, -128f), new Vector2(SideWidth, GraphHeight + 76f));
            side.raycastTarget = true;
            RectTransform s = side.rectTransform;
            const float w = SideWidth - 56f;

            Image frame = HudUiKit.NewImage("IconFrame", s, Sprite("frame_square"), EdgeColor);
            HudUiKit.Place(frame.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(112f, 112f));
            panelIconFrame = frame;
            panelIcon = HudUiKit.NewImage("Icon", frame.transform, null, Fg);
            HudUiKit.Place(panelIcon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66f, 66f));

            nodeName = Label("NodeName", s, "", 30f, Fg, TextAlignmentOptions.BottomLeft, new Vector2(0f, 1f), new Vector2(152f, -34f), new Vector2(SideWidth - 176f, 50f));
            nodeName.fontStyle = FontStyles.Bold;
            nodeName.enableAutoSizing = true;
            nodeName.fontSizeMin = 20f;
            nodeName.fontSizeMax = 30f;
            nodeKind = Label("NodeKind", s, "", 18f, GoldColor, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(152f, -92f), new Vector2(SideWidth - 176f, 28f));

            Image rule = HudUiKit.NewImage("Rule", s, null, new Color(EdgeColor.r, EdgeColor.g, EdgeColor.b, 0.6f));
            HudUiKit.Place(rule.rectTransform, new Vector2(0f, 1f), new Vector2(28f, -160f), new Vector2(w, 2f));

            nodeRank = Label("NodeRank", s, "", 21f, Fg, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(28f, -182f), new Vector2(w, 30f));
            nodeEffect = Label("NodeEffect", s, "", 22f, Fg, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(28f, -232f), new Vector2(w, 100f));
            nodeEffect.textWrappingMode = TextWrappingModes.Normal;
            nodeDesc = Label("NodeDesc", s, "", 20f, Muted, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(28f, -350f), new Vector2(w, 140f));
            nodeDesc.textWrappingMode = TextWrappingModes.Normal;
            nodeMessage = Label("NodeMessage", s, "", 19f, warnColor, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(28f, -510f), new Vector2(w, 60f));
            nodeMessage.textWrappingMode = TextWrappingModes.Normal;

            Image learn = HudUiKit.NewImage("Learn", s, null, Fg);
            HudUiKit.Place(learn.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(w, 70f));
            learn.raycastTarget = true;
            learnLabel = HudUiKit.NewText("Label", learn.transform, "배우기", 28f, BgColor, TextAlignmentOptions.Center, 3f);
            learnLabel.fontStyle = FontStyles.Bold;
            HudUiKit.Stretch(learnLabel.rectTransform);
            learnButton = learn.gameObject.AddComponent<Button>();
            learnButton.targetGraphic = learn;
            ColorBlock colors = learnButton.colors;
            colors.highlightedColor = new Color(1f, 0.95f, 0.8f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.22f);
            learnButton.colors = colors;
            learn.gameObject.AddComponent<HoverScale>().Scale = 1.02f;
            Wire(learnButton, OnLearnClicked);

            refundButton = TextButton("Refund", s, "되돌리기", new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(w, 56f), 21f, null, out refundLabel);
            Wire(refundButton, OnRefundClicked);
            Button all = TextButton("RefundAll", s, "전체 초기화", new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(w, 42f), 17f, null, out _);
            Wire(all, OnRefundAllClicked);
        }

        private void BuildTemplates()
        {
            RectTransform templates = HudUiKit.NewRect("Templates", window);
            templates.gameObject.SetActive(false);

            Image line = HudUiKit.NewImage("LineTemplate", templates, null, EdgeColor);
            HudUiKit.Place(line.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(LineThickness, LineThickness), new Vector2(0.5f, 0.5f));
            lineTemplate = line;

            Image tab = HudUiKit.NewImage("TabTemplate", templates, null, Color.clear);
            HudUiKit.Place(tab.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(157f, 82f));
            tab.raycastTarget = true;
            tabTemplate = tab.gameObject.AddComponent<Button>();
            tabTemplate.targetGraphic = tab;
            tabTemplate.transition = Selectable.Transition.None;

            Image ring = HudUiKit.NewImage("Ring", tab.transform, Sprite("brush_ring"), GoldColor);
            HudUiKit.Place(ring.rectTransform, new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(62f, 62f), new Vector2(0f, 0.5f));
            Image tabIcon = HudUiKit.NewImage("Icon", tab.transform, null, Fg);
            HudUiKit.Place(tabIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(40f, 40f), new Vector2(0f, 0.5f));
            Image under = HudUiKit.NewImage("Underline", tab.transform, null, GoldColor);
            HudUiKit.Place(under.rectTransform, new Vector2(0f, 0f), new Vector2(72f, 12f), new Vector2(76f, 3f), new Vector2(0f, 0f));

            TMP_Text tabLabel = Label("Label", tab.transform, "탭", 20f, Fg, TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(72f, 11f), new Vector2(84f, 28f));
            tabLabel.fontStyle = FontStyles.Bold;
            tabLabel.enableAutoSizing = true;
            tabLabel.fontSizeMin = 15f;
            tabLabel.fontSizeMax = 20f;
            Label("Spent", tab.transform, "0", 22f, Muted, TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(72f, -15f), new Vector2(84f, 26f));
            tab.gameObject.AddComponent<HoverScale>().Scale = 1.03f;

            nodeTemplate = BuildNodeTemplate(templates);
        }

        public bool BakeRouteParts()
        {
            bool changed = false;
            if (routeBox == null)
            {
                const float left = 952f;
                Image box = HudUiKit.NewImage("Route", window, null, PlateColor);
                HudUiKit.Place(box.rectTransform, new Vector2(0f, 1f), new Vector2(Pad + left, -22f), new Vector2(440f, 64f));
                box.raycastTarget = true;
                Image bar = HudUiKit.NewImage("Accent", box.transform, null, GoldColor);
                HudUiKit.Place(bar.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 64f), new Vector2(0f, 0.5f));
                var button = box.gameObject.AddComponent<Button>();
                button.targetGraphic = box;
                button.transition = Selectable.Transition.None;
                Wire(button, ShowNextRecommended);
                box.gameObject.AddComponent<HoverScale>().Scale = 1.02f;
                float width = 440f - 28f;
                routeTitle = Label("Title", box.transform, "추천 경로", 18f, Fg, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(16f, -8f), new Vector2(width, 24f));
                routeNext = Label("Next", box.transform, "다음", 17f, Muted, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(16f, -35f), new Vector2(width, 22f));
                routeNext.overflowMode = TextOverflowModes.Ellipsis;
                routeBox = box.rectTransform;
                changed = true;
            }
            return changed;
        }

        public bool SetRoutes(List<SkillRoute> list)
        {
            if (routes.Count == list.Count && list.TrueForAll(routes.Contains))
                return false;
            routes = new List<SkillRoute>(list);
            return true;
        }

        private SkillTreeNodeView BuildNodeTemplate(Transform parent)
        {
            RectTransform root = HudUiKit.NewRect("NodeTemplate", parent);
            HudUiKit.Place(root, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(88f, 88f), new Vector2(0.5f, 0.5f));
            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            var group = root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.AddComponent<HoverScale>().Scale = 1.1f;

            Image glow = HudUiKit.NewImage("Glow", root, Sprite("brush_ring"), GoldColor);
            HudUiKit.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124f, 124f));

            SkillTreeNodeView.Shape diamond = BuildShape(root, "Diamond", 72f, "diamond");
            SkillTreeNodeView.Shape circle = BuildShape(root, "Circle", 78f, "circle");
            SkillTreeNodeView.Shape entry = BuildShape(root, "Entry", 94f, "square");
            SkillTreeNodeView.Shape key = BuildShape(root, "Key", 116f, "key");

            Image icon = HudUiKit.NewImage("Icon", root, null, Fg);
            HudUiKit.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f));

            Image plate = HudUiKit.NewImage("NamePlate", root, null, PlateColor);
            HudUiKit.Place(plate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -52f), new Vector2(96f, 20f));
            TMP_Text nameLabel = Label("Name", root, "노드", 14f, Fg, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, -52f), new Vector2(96f, 20f));
            nameLabel.enableAutoSizing = true;
            nameLabel.fontSizeMin = 11f;
            nameLabel.fontSizeMax = 14f;
            nameLabel.overflowMode = TextOverflowModes.Ellipsis;

            Image chip = HudUiKit.NewImage("RankChip", root, null, PlateColor);
            HudUiKit.Place(chip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(24f, -24f), new Vector2(34f, 18f));
            TMP_Text rank = HudUiKit.NewText("Rank", chip.transform, "0/5", 13f, Fg, TextAlignmentOptions.Center);
            HudUiKit.Stretch(rank.rectTransform);

            Image badge = HudUiKit.NewImage("RouteBadge", root, null, GoldColor);
            HudUiKit.Place(badge.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(30f, 30f), new Vector2(24f, 22f), new Vector2(0.5f, 0.5f));
            TMP_Text number = HudUiKit.NewText("Number", badge.transform, "1", 14f, BgColor, TextAlignmentOptions.Center);
            number.fontStyle = FontStyles.Bold;
            HudUiKit.Stretch(number.rectTransform);
            badge.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<SkillTreeNodeView>();
            var so = new UnityEditor.SerializedObject(view);
            SetShape(so, "diamond", diamond);
            SetShape(so, "circle", circle);
            SetShape(so, "entry", entry);
            SetShape(so, "key", key);
            so.FindProperty("glow").objectReferenceValue = glow;
            so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("lockSprite").objectReferenceValue = Sprite("icon_lock");
            so.FindProperty("rankChip").objectReferenceValue = chip.rectTransform;
            so.FindProperty("rankText").objectReferenceValue = rank;
            so.FindProperty("plate").objectReferenceValue = plate.gameObject;
            so.FindProperty("nameText").objectReferenceValue = nameLabel;
            so.FindProperty("button").objectReferenceValue = button;
            so.FindProperty("group").objectReferenceValue = group;
            so.FindProperty("routeBadge").objectReferenceValue = badge.rectTransform;
            so.FindProperty("routeNumber").objectReferenceValue = number;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static SkillTreeNodeView.Shape BuildShape(RectTransform parent, string name, float size, string art)
        {
            RectTransform group = HudUiKit.NewRect(name, parent);
            HudUiKit.Place(group, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            Image fill = HudUiKit.NewImage("Fill", group, Sprite("fill_" + art), Color.white);
            HudUiKit.Place(fill.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size - 4f, size - 4f));
            Image outline = HudUiKit.NewImage("Outline", group, Sprite("frame_" + art), EdgeColor);
            HudUiKit.Place(outline.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));

            return new SkillTreeNodeView.Shape { root = group.gameObject, outline = outline, fill = fill };
        }

        private static void SetShape(UnityEditor.SerializedObject so, string field, SkillTreeNodeView.Shape shape)
        {
            UnityEditor.SerializedProperty p = so.FindProperty(field);
            p.FindPropertyRelative("root").objectReferenceValue = shape.root;
            p.FindPropertyRelative("outline").objectReferenceValue = shape.outline;
            p.FindPropertyRelative("fill").objectReferenceValue = shape.fill;
        }

        private static TMP_Text Label(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 boxSize)
        {
            TMP_Text label = HudUiKit.NewText(name, parent, text, size, color, align);
            HudUiKit.Place(label.rectTransform, anchor, pos, boxSize, anchor);
            return label;
        }

        private Button TextButton(string name, Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize, string sprite, out TMP_Text label)
        {
            Image image = HudUiKit.NewImage(name, parent, null, PlateColor);
            HudUiKit.Place(image.rectTransform, anchor, pos, size);
            image.raycastTarget = true;
            label = HudUiKit.NewText("Label", image.transform, text, fontSize, Fg, TextAlignmentOptions.Center);
            HudUiKit.Stretch(label.rectTransform);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            image.gameObject.AddComponent<HoverScale>().Scale = 1.03f;
            return button;
        }

        private static void Wire(Button button, UnityEngine.Events.UnityAction action) =>
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);
#else
        public void BakeLayout() { }
#endif
    }
}
