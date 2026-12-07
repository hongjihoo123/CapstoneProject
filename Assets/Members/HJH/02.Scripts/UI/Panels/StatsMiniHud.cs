using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using Assets.Members.HJH._02.Scripts.Hud;
using Members.JJH._02_Scripts.Systems.EventChannelSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem.Events;
using Members.KYR._01.Scripts.Stats;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class StatsMiniHud : MonoBehaviour, IUiBake
    {
        private enum Fmt { Number, Percent, Multiplier, DefenseRating, ElementRating, CritMultiplier }

        private readonly struct Row
        {
            public readonly PlayerStatId Id;
            public readonly string Label;
            public readonly Fmt Format;
            public readonly bool Key;
            public Row(PlayerStatId id, string label, Fmt format, bool key = false) { Id = id; Label = label; Format = format; Key = key; }
        }

        private static readonly string[] GroupTitles = { "공격", "방어", "이동" };
        private static readonly int[] GroupStart = { 0, 14, 21 };

        private static readonly Row[] Rows =
        {
            new(PlayerStatId.Damage, "공격력", Fmt.Multiplier, true),
            new(PlayerStatId.MagicDamage, "마법 공격력", Fmt.Multiplier, true),
            new(PlayerStatId.AttackSpeed, "공격 속도", Fmt.Multiplier, true),
            new(PlayerStatId.CritChance, "치명타 확률", Fmt.Percent, true),
            new(PlayerStatId.CritDamage, "치명타 피해", Fmt.CritMultiplier, true),
            new(PlayerStatId.ArmorPenetration, "물리 관통력", Fmt.Number),
            new(PlayerStatId.MagicPenetration, "마법 관통력", Fmt.Number),
            new(PlayerStatId.Omnivamp, "피해 흡혈", Fmt.Percent),
            new(PlayerStatId.SkillCooldownReduction, "스킬 쿨타임 감소", Fmt.Percent),
            new(PlayerStatId.FirePenetration, "화염 관통력", Fmt.Number),
            new(PlayerStatId.WaterPenetration, "물 관통력", Fmt.Number),
            new(PlayerStatId.WindPenetration, "바람 관통력", Fmt.Number),
            new(PlayerStatId.ElectricPenetration, "전기 관통력", Fmt.Number),
            new(PlayerStatId.EarthPenetration, "대지 관통력", Fmt.Number),
            new(PlayerStatId.MaxHp, "최대 체력", Fmt.Number, true),
            new(PlayerStatId.DamageReduction, "피해 감소", Fmt.Percent),
            new(PlayerStatId.IncomingDamageTaken, "받는 피해 배율", Fmt.Multiplier),
            new(PlayerStatId.HealReceived, "받는 회복 배율", Fmt.Multiplier),
            new(PlayerStatId.Tenacity, "강인함", Fmt.Number),
            new(PlayerStatId.ArmorDefense, "물리 방어력", Fmt.DefenseRating, true),
            new(PlayerStatId.MagicDefense, "마법 방어력", Fmt.ElementRating, true),
            new(PlayerStatId.MoveSpeed, "이동 속도", Fmt.Number),
            new(PlayerStatId.DashSpeed, "대시 속도", Fmt.Number),
            new(PlayerStatId.DashDuration, "대시 지속시간", Fmt.Number),
        };

        [SerializeField] private EventChannelSO playerStatsChannel;
        [SerializeField, Tooltip("켜면 항상 전체 보기 (Ctrl 정보 창 안)")] private bool pinned;

        [SerializeField, Tooltip("Rows 순서대로 한 줄씩")] private GameObject[] rowObjects;
        [SerializeField, Tooltip("Rows 순서대로 값 글자")] private TMP_Text[] values;
        [SerializeField, Tooltip("공격/방어/이동 제목 줄 (펼쳤을 때만)")] private GameObject[] groupObjects;
        [SerializeField, Tooltip("Ctrl 전체 보기 안내 (접혔을 때만)")] private GameObject hint;

        [SerializeField, Tooltip("펼쳤을 때만 켜지는 어두운 바탕")] private GameObject backdrop;
        [SerializeField, Tooltip("있으면 접혔을 때 패널 전체를 숨김")] private CanvasGroup fade;

        private bool _expanded;
        private bool _listening;
        private int _restingIndex = -1;

        private const string HintText = "Ctrl  전체 보기";

        public bool Pinned { set => pinned = value; }

        private void Awake()
        {
            TMP_Text hintLabel = hint != null ? hint.GetComponentInChildren<TMP_Text>(true) : null;
            if (hintLabel != null)
                hintLabel.text = HintText;
            Apply(pinned);
        }

        private void Update()
        {
            bool held = pinned;
#if UNITY_EDITOR
            held |= UnityEditor.EditorPrefs.GetBool("HJH.StatsHud.ForceExpand", false);
#endif
            if (held != _expanded)
                Apply(held);

            if (_hasLast && Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 0.3f;
                OnStats(_last);
            }
        }

        private PlayerStatsChangedEvent _last;
        private bool _hasLast;
        private float _nextRefresh;
        private int[] _map;

        private int[] Map()
        {
            int count = rowObjects != null ? rowObjects.Length : 0;
            if (_map != null && _map.Length == count)
                return _map;

            _map = new int[count];
            bool any = false;
            for (int i = 0; i < count; i++)
            {
                _map[i] = -1;
                string n = rowObjects[i] != null ? rowObjects[i].name : string.Empty;
                for (int r = 0; r < Rows.Length; r++)
                {
                    if (n == "Row_" + Rows[r].Label)
                    {
                        _map[i] = r;
                        any = true;
                        break;
                    }
                }
            }

            if (!any && count == Rows.Length)
            {
                for (int i = 0; i < count; i++)
                    _map[i] = i;
            }
            return _map;
        }

        private static float ValueOf(Row row, PlayerStatsChangedEvent evt)
        {
            float v = evt.Get(row.Id);
            if (row.Id == PlayerStatId.CritChance)
                return v + SkillUpgrades.Bonus(SkillUpgradeKind.CritChance, SkillUpgradeScope.Attack);
            if (row.Id == PlayerStatId.CritDamage)
                return CritSystem.BaseMultiplier + v + SkillUpgrades.Bonus(SkillUpgradeKind.CritDamage, SkillUpgradeScope.Attack);
            return v;
        }

        private void Apply(bool expanded)
        {
            _expanded = expanded;
            if (fade != null)
                fade.alpha = expanded ? 1f : 0f;
            if (rowObjects == null)
                return;
            int[] map = Map();
            for (int i = 0; i < rowObjects.Length; i++)
            {
                if (rowObjects[i] != null)
                    rowObjects[i].SetActive(expanded || (map[i] >= 0 && Rows[map[i]].Key));
            }
            if (groupObjects != null)
            {
                foreach (GameObject group in groupObjects)
                {
                    if (group != null)
                        group.SetActive(expanded);
                }
            }
            if (hint != null)
                hint.SetActive(!expanded);
            if (backdrop != null)
                backdrop.SetActive(expanded);
            BringToFront(expanded);
        }

        private void BringToFront(bool front)
        {
            if (pinned)
                return;
            if (front && _restingIndex < 0)
            {
                _restingIndex = transform.GetSiblingIndex();
                transform.SetAsLastSibling();
            }
            else if (!front && _restingIndex >= 0)
            {
                transform.SetSiblingIndex(_restingIndex);
                _restingIndex = -1;
            }
        }

#if UNITY_EDITOR
        public void EnsureBackdrop()
        {
            if (backdrop != null)
                return;

            Image back = HudUiKit.NewImage("Backdrop", transform, HudUiKit.Load("panel_9slice"), new Color(1f, 1f, 1f, 1f), Image.Type.Sliced);
            back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            HudUiKit.Stretch(back.rectTransform);
            back.rectTransform.offsetMin = new Vector2(-18f, -12f);
            back.rectTransform.offsetMax = new Vector2(8f, 14f);
            Image fill = HudUiKit.NewImage("Fill", back.transform, null, new Color(0.02f, 0.035f, 0.07f, 0.98f));
            HudUiKit.Stretch(fill.rectTransform, 3f);
            back.transform.SetAsFirstSibling();
            backdrop = back.gameObject;
            backdrop.SetActive(false);
        }
#endif

        public bool IsBakeStale
        {
            get
            {
                if (rowObjects == null || rowObjects.Length != Rows.Length)
                    return true;
                for (int i = 0; i < Rows.Length; i++)
                {
                    if (rowObjects[i] == null || rowObjects[i].name != "Row_" + Rows[i].Label)
                        return true;
                }
                return false;
            }
        }

        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            const float rowH = 27f, groupH = 40f, headerH = 52f, width = 300f;
            HudUiKit.ClearChildren(transform);
            foreach (Component old in new Component[] { GetComponent<VerticalLayoutGroup>(), GetComponent<ContentSizeFitter>() })
            {
                if (old != null)
                    DestroyImmediate(old);
            }

            var root = (RectTransform)transform;
            HudUiKit.Place(root, new Vector2(0f, 0f), new Vector2(44f, 36f), new Vector2(width, 200f), new Vector2(0f, 0f));
            var layout = gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 20, 0, 6);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Image glow = HudUiKit.NewImage("Glow", transform, HudUiKit.Load("soft_glow"), Color.white);
            glow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            glow.rectTransform.anchorMin = Vector2.zero;
            glow.rectTransform.anchorMax = Vector2.one;
            glow.rectTransform.offsetMin = new Vector2(-130f, -95f);
            glow.rectTransform.offsetMax = new Vector2(130f, 95f);

            RectTransform header = Block("Header", headerH);
            HudUiKit.BuildHeader(header, "STATS", width - 20f);

            groupObjects = new GameObject[GroupTitles.Length];
            rowObjects = new GameObject[Rows.Length];
            values = new TMP_Text[Rows.Length];
            int g = 0;
            for (int i = 0; i < Rows.Length; i++)
            {
                if (g < GroupStart.Length && i == GroupStart[g])
                {
                    RectTransform group = Block("Group_" + GroupTitles[g], groupH);
                    var title = HudUiKit.NewText("Title", group, GroupTitles[g], 15f, HudUiKit.Cyan, TextAlignmentOptions.MidlineLeft, 8f);
                    HudUiKit.Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, -2f), new Vector2(80f, 24f));
                    Image line = HudUiKit.NewImage("Line", group, HudUiKit.Load("divider"), new Color(1f, 1f, 1f, 0.35f));
                    HudUiKit.Place(line.rectTransform, new Vector2(0f, 0.5f), new Vector2(60f, -2f), new Vector2(width - 80f, 12f));
                    groupObjects[g++] = group.gameObject;
                }

                bool key = Rows[i].Key;
                RectTransform row = Block("Row_" + Rows[i].Label, rowH);
                Image bullet = HudUiKit.NewImage("Bullet", row, null, key ? HudUiKit.Gold : new Color(0.51f, 0.88f, 1f, 0.55f));
                HudUiKit.Place(bullet.rectTransform, new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(6f, 6f), new Vector2(0.5f, 0.5f));
                bullet.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

                TMP_Text label = HudUiKit.NewText("Label", row, Rows[i].Label, 17f, key ? HudUiKit.Label : new Color(0.69f, 0.75f, 0.82f, 0.8f), TextAlignmentOptions.MidlineLeft);
                HudUiKit.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(170f, rowH), new Vector2(0f, 0.5f));

                values[i] = HudUiKit.NewText("Value", row, "-", 19f, key ? HudUiKit.Value : new Color(0.93f, 0.96f, 0.98f, 0.85f), TextAlignmentOptions.MidlineRight);
                HudUiKit.Place(values[i].rectTransform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(170f, rowH), new Vector2(1f, 0.5f));
                rowObjects[i] = row.gameObject;
            }

            RectTransform hintRow = Block("Hint", 26f);
            var hintText = HudUiKit.NewText("Text", hintRow, HintText, 13f, new Color(0.69f, 0.75f, 0.82f, 0.55f), TextAlignmentOptions.MidlineRight);
            HudUiKit.Stretch(hintText.rectTransform);
            hint = hintRow.gameObject;

            EnsureBackdrop();
            _map = null;
            Apply(false);
#endif
        }

#if UNITY_EDITOR
        private static string IconOf(PlayerStatId id) => id switch
        {
            PlayerStatId.Damage => "st_atk",
            PlayerStatId.MagicDamage => "st_mag",
            PlayerStatId.AttackSpeed => "st_spd",
            PlayerStatId.CritChance or PlayerStatId.CritDamage => "st_crit",
            PlayerStatId.ArmorPenetration or PlayerStatId.MagicPenetration => "st_prc",
            PlayerStatId.Omnivamp => "st_drn",
            PlayerStatId.SkillCooldownReduction => "st_cd",
            PlayerStatId.FirePenetration => "el_fire",
            PlayerStatId.WaterPenetration => "el_water",
            PlayerStatId.WindPenetration => "el_wind",
            PlayerStatId.ElectricPenetration => "el_elec",
            PlayerStatId.EarthPenetration => "el_earth",
            PlayerStatId.MaxHp or PlayerStatId.HealReceived => "st_hp",
            PlayerStatId.MoveSpeed or PlayerStatId.DashSpeed or PlayerStatId.DashDuration => "st_mov",
            _ => "st_def",
        };

        public void BakeInfoWindow()
        {
            const float colW = 245f, colGap = 30f, rowH = 27f, headH = 36f;
            var sub = new Color(0.56f, 0.64f, 0.73f, 1f);
            var ink = new Color(0.92f, 0.95f, 0.97f, 1f);
            var line = new Color(0.43f, 0.51f, 0.63f, 0.3f);
            var crystal = new Color(0.37f, 0.72f, 1f, 1f);

            HudUiKit.ClearChildren(transform);
            foreach (Component old in new Component[] { GetComponent<VerticalLayoutGroup>(), GetComponent<ContentSizeFitter>() })
            {
                if (old != null)
                    DestroyImmediate(old);
            }

            RectTransform[] columns = { Column("Col_Attack", 0f, colW), Column("Col_Defense", colW + colGap, colW) };
            groupObjects = new GameObject[GroupTitles.Length];
            rowObjects = new GameObject[Rows.Length];
            values = new TMP_Text[Rows.Length];

            int group = -1;
            RectTransform column = columns[0];
            for (int i = 0; i < Rows.Length; i++)
            {
                if (group + 1 < GroupStart.Length && i == GroupStart[group + 1])
                {
                    group++;
                    column = columns[group == 0 ? 0 : 1];
                    float height = group == 2 ? headH + 22f : headH;
                    RectTransform head = Block("Group_" + GroupTitles[group], height, column);
                    var title = HudUiKit.NewText("Title", head, GroupTitles[group], 13f, sub, TextAlignmentOptions.BottomLeft, 3f);
                    HudUiKit.Place(title.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 8f), new Vector2(120f, 22f), new Vector2(0f, 0f));
                    Image rule = HudUiKit.NewImage("Line", head, null, line);
                    HudUiKit.Place(rule.rectTransform, new Vector2(0f, 0f), Vector2.zero, new Vector2(colW, 1f), new Vector2(0f, 0f));
                    Image accent = HudUiKit.NewImage("Accent", head, null, crystal);
                    HudUiKit.Place(accent.rectTransform, new Vector2(1f, 0f), Vector2.zero, new Vector2(36f, 1f), new Vector2(1f, 0f));
                    groupObjects[group] = head.gameObject;
                }

                RectTransform row = Block("Row_" + Rows[i].Label, rowH, column);
                Image icon = HudUiKit.NewImage("Icon", row, HudUiKit.Load("CrystalSF/" + IconOf(Rows[i].Id)), Color.white);
                icon.preserveAspect = true;
                HudUiKit.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(20f, 20f), new Vector2(0f, 0.5f));

                TMP_Text label = HudUiKit.NewText("Label", row, Rows[i].Label, 14.5f, sub, TextAlignmentOptions.MidlineLeft);
                HudUiKit.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(150f, rowH), new Vector2(0f, 0.5f));

                values[i] = HudUiKit.NewText("Value", row, "-", 14.5f, ink, TextAlignmentOptions.MidlineRight);
                values[i].fontStyle = FontStyles.Bold;
                values[i].richText = true;
                HudUiKit.Place(values[i].rectTransform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(200f, rowH), new Vector2(1f, 0.5f));
                rowObjects[i] = row.gameObject;
            }

            hint = null;
            backdrop = null;
            fade = null;
            pinned = true;
            _map = null;
            Apply(true);
        }

        private RectTransform Column(string name, float x, float width)
        {
            RectTransform rect = HudUiKit.NewRect(name, transform);
            HudUiKit.Place(rect, new Vector2(0f, 1f), new Vector2(x, 0f), new Vector2(width, 600f), new Vector2(0f, 1f));
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rect;
        }

        private static RectTransform Block(string name, float height, Transform parent)
        {
            RectTransform rect = HudUiKit.NewRect(name, parent);
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;
            return rect;
        }

        private RectTransform Block(string name, float height)
        {
            RectTransform rect = HudUiKit.NewRect(name, transform);
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;
            return rect;
        }
#endif

        private void OnEnable()
        {
            if (playerStatsChannel == null || _listening)
                return;

            _listening = true;
            playerStatsChannel.AddListener<PlayerStatsChangedEvent>(OnStats);
            playerStatsChannel.RaiseEvent(PlayerStatsEvents.PlayerStatsRequestEvent);
        }

        private void OnDisable()
        {
            if (playerStatsChannel != null && _listening)
                playerStatsChannel.RemoveListener<PlayerStatsChangedEvent>(OnStats);
            _listening = false;
        }

        private void OnStats(PlayerStatsChangedEvent evt)
        {
            _last = evt;
            _hasLast = true;
            if (values == null || rowObjects == null)
                return;

            PlayerHudSource hud = PlayerHudSource.Instance;
            int[] map = Map();
            for (int i = 0; i < values.Length && i < map.Length; i++)
            {
                int r = map[i];
                if (r < 0 || values[i] == null)
                    continue;
                float bonus = hud != null ? hud.ComboStatBonus(Rows[r].Id) : 0f;
                values[i].text = FormatValue(Rows[r].Format, ValueOf(Rows[r], evt)) + FormatBonus(Rows[r].Format, bonus);
            }
        }

        private static string FormatBonus(Fmt format, float bonus)
        {
            if (Mathf.Abs(bonus) < 0.0005f)
                return string.Empty;

            bool gain = bonus > 0f;
            float v = Mathf.Abs(bonus);
            bool flat = format == Fmt.Number || format == Fmt.DefenseRating || format == Fmt.ElementRating;
            string amount = flat ? $"{v:0.#}" : $"{v * 100f:0}%";
            string back = gain ? "5FB7FFFF" : "FF6A5AFF";
            return $"  <size=72%><mark=#{back}> <color=#06121F><b>{(gain ? "+" : "-")}{amount}</b></color> </mark></size>";
        }

        private static string FormatValue(Fmt format, float v)
        {
            switch (format)
            {
                case Fmt.Percent: return $"{v * 100f:0}%";
                case Fmt.Multiplier: return $"x{v:0.#}";
                case Fmt.CritMultiplier: return $"x{v:0.##}";
                case Fmt.DefenseRating:
                    return $"{v:0} <size=80%><color=#80E0FF>{StatFormulas.Mitigation(v, StatFormulas.DefenseK) * 100f:0}%</color></size>";
                case Fmt.ElementRating:
                    return $"{v:0} <size=80%><color=#80E0FF>{StatFormulas.Mitigation(v, StatFormulas.ElementK) * 100f:0}%</color></size>";
                default: return $"{v:0.#}";
            }
        }
    }
}
