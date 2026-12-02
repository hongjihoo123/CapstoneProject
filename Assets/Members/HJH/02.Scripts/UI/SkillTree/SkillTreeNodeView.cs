using System;
using DG.Tweening;
using Members.KYR._01.Scripts.Enchant.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class SkillTreeNodeView : MonoBehaviour
    {
        [Serializable]
        public sealed class Shape
        {
            public GameObject root;
            public Image outline;
            public Image fill;
        }

        [SerializeField] private Shape diamond = new();
        [SerializeField] private Shape circle = new();
        [SerializeField] private Shape entry = new();
        [SerializeField] private Shape key = new();
        [SerializeField] private Image glow;
        [SerializeField] private Image icon;
        [SerializeField] private Sprite lockSprite;
        [SerializeField] private RectTransform rankChip;
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private GameObject plate;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform routeBadge;
        [SerializeField] private TMP_Text routeNumber;

        [Header("색")]
        [SerializeField] private Color fillColor = new(0.17f, 0.17f, 0.155f, 1f);
        [SerializeField] private Color fillOnColor = new(0.36f, 0.34f, 0.27f, 1f);
        [SerializeField] private Color lineColor = new(0.45f, 0.44f, 0.39f, 1f);
        [SerializeField] private Color lineOnColor = new(0.87f, 0.84f, 0.74f, 1f);
        [SerializeField] private Color goldColor = new(0.878f, 0.706f, 0.255f, 1f);
        [SerializeField] private Color textColor = new(0.914f, 0.902f, 0.863f, 1f);
        [SerializeField] private Color mutedColor = new(0.55f, 0.535f, 0.49f, 1f);
        [SerializeField] private Color darkColor = new(0.078f, 0.078f, 0.071f, 1f);

        private EnchantNodeKind _kind;
        private Sprite _icon;
        private bool _wired = true;

        public string NodeId { get; private set; }
        public Button Button => button;

        public void Bind(string id, string displayName, EnchantNodeKind kind, Sprite sprite, bool wired = true)
        {
            NodeId = id;
            _wired = wired;
            _kind = kind;
            _icon = sprite;
            diamond.root.SetActive(kind == EnchantNodeKind.Stat);
            circle.root.SetActive(kind == EnchantNodeKind.Ability);
            entry.root.SetActive(kind == EnchantNodeKind.Entry);
            key.root.SetActive(kind == EnchantNodeKind.Key);

            float size = kind switch
            {
                EnchantNodeKind.Stat => 30f,
                EnchantNodeKind.Ability => 38f,
                EnchantNodeKind.Entry => 48f,
                _ => 60f,
            };
            icon.rectTransform.sizeDelta = new Vector2(size, size);

            float half = kind switch
            {
                EnchantNodeKind.Stat => 32f,
                EnchantNodeKind.Ability => 35f,
                EnchantNodeKind.Entry => 42f,
                _ => 52f,
            };
            rankChip.anchoredPosition = new Vector2(half - 8f, -half + 8f);

            bool named = kind != EnchantNodeKind.Stat;
            plate.SetActive(named);
            nameText.gameObject.SetActive(named);
            nameText.text = displayName;
            ((RectTransform)plate.transform).anchoredPosition = new Vector2(0f, -half - 12f);
            nameText.rectTransform.anchoredPosition = new Vector2(0f, -half - 12f);
        }

        public void ShowRoute(int order, bool next)
        {
            if (routeBadge == null)
                return;

            routeBadge.gameObject.SetActive(order > 0);
            if (order <= 0)
                return;

            routeNumber.text = next ? "다음" : order.ToString();
            routeBadge.sizeDelta = new Vector2(next ? 46f : 24f, 22f);
            routeBadge.DOKill();
            routeBadge.localScale = Vector3.one;
            if (next)
                routeBadge.DOScale(1.18f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(routeBadge.gameObject);
        }

        private static Color WithAlpha(Color c, float a) => new(c.r, c.g, c.b, a);

        public void Show(int rank, int max, bool open, bool selected)
        {
            bool full = rank >= max;
            bool learned = rank > 0;
            bool locked = !learned && !open && _kind != EnchantNodeKind.Entry;
            bool gold = _kind == EnchantNodeKind.Key;

            Shape shape = _kind switch
            {
                EnchantNodeKind.Stat => diamond,
                EnchantNodeKind.Ability => circle,
                EnchantNodeKind.Entry => entry,
                _ => key,
            };

            Color stroke = gold ? goldColor : learned ? lineOnColor : lineColor;
            shape.outline.color = locked ? WithAlpha(stroke, 0.4f) : stroke;
            shape.fill.color = learned && full ? (gold ? goldColor : lineOnColor) : learned ? fillOnColor : locked ? WithAlpha(fillColor, 0.75f) : fillColor;

            icon.sprite = locked && lockSprite != null ? lockSprite : _icon;
            icon.enabled = icon.sprite != null;
            Color tint = learned && full ? darkColor : gold ? goldColor : textColor;
            icon.color = locked ? WithAlpha(mutedColor, 0.55f) : !_wired && !(learned && full) ? mutedColor : tint;

            glow.enabled = selected;
            rankChip.gameObject.SetActive(max > 1);
            rankText.text = rank + "/" + max;
            rankText.color = full && learned ? goldColor : locked ? mutedColor : textColor;
            nameText.color = selected ? goldColor : locked || !_wired ? mutedColor : textColor;
            if (group != null)
                group.alpha = 1f;
        }
    }
}
