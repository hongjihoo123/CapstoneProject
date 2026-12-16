using Assets.Members.HJH._02.Scripts.Char.Health;
using Members.KYR._01.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class PlayerHpHud : MonoBehaviour, IUiBake
    {
        [SerializeField, Min(0.01f)] private float trailSpeed = 0.5f;
        [SerializeField] private float trailDelay = 0.35f;
        [SerializeField] private Image fill;
        [SerializeField] private Image trail;
        [SerializeField] private Image shield;
        [SerializeField] private TMP_Text label;
        [SerializeField, Tooltip("현재 체력을 크게, / 최대 체력을 작고 흐리게")] private bool splitMax;

        private IHealthSignal _signal;
        private float _ratio = 1f;
        private float _trailRatio = 1f;
        private float _holdUntil;
        private float _scale = 1f;
        private float _shieldRatio;

        private void Start() => TryBind();

        private void OnDestroy()
        {
            if (_signal != null)
                _signal.Changed -= OnChanged;
        }

        private void TryBind()
        {
            if (_signal != null)
                return;

            PlayerAgent agent = FindFirstObjectByType<PlayerAgent>();
            _signal = agent != null ? agent.GetComponentInChildren<HealthSignal>(true) : null;
            if (_signal == null)
                return;

            _signal.Changed += OnChanged;
            if (_signal.Last.Max > 0f)
                OnChanged(_signal.Last);
        }

        private void OnChanged(HealthChange change)
        {
            _ratio = change.Ratio;
            float total = change.Current + change.Shield;
            _scale = change.Max > 0f && total > change.Max ? change.Max / total : 1f;
            _shieldRatio = change.Shield > 0.01f && change.Max > 0f ? Mathf.Clamp01(total / change.Max * _scale) : 0f;
            if (change.IsDamage)
                _holdUntil = Time.unscaledTime + trailDelay;
            else
                _trailRatio = Mathf.Max(_trailRatio, _ratio);

            if (label != null)
                label.text = splitMax
                    ? $"{Mathf.CeilToInt(change.Current)}<size=60%><color=#93A3B5>  / {Mathf.CeilToInt(change.Max)}</color></size>"
                    : $"{Mathf.CeilToInt(change.Current)}/{Mathf.CeilToInt(change.Max)}";

            if (label != null && change.Shield > 0.01f)
                label.text += $"  <color=#FFE9A8>+{Mathf.CeilToInt(change.Shield)}</color>";
        }

        private void Update()
        {
            if (_signal == null)
                TryBind();

            if (fill == null || trail == null)
                return;

            fill.fillAmount = _ratio * _scale;
            if (shield != null)
            {
                shield.enabled = _shieldRatio > 0f;
                shield.fillAmount = _shieldRatio;
            }
            if (Time.unscaledTime >= _holdUntil && _trailRatio > _ratio)
                _trailRatio = Mathf.Max(_ratio, _trailRatio - trailSpeed * Time.unscaledDeltaTime);
            trail.fillAmount = _trailRatio * _scale;
        }

        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            HudUiKit.ClearChildren(transform);
            HudUiKit.Place((RectTransform)transform, new Vector2(0f, 1f), new Vector2(34f, -28f), new Vector2(350f, 50f));

            Image back = HudUiKit.NewImage("Back", transform, HudUiKit.Load("hpbar_slant_bg"), Color.white);
            HudUiKit.Stretch(back.rectTransform);
            trail = HudUiKit.NewImage("Trail", transform, HudUiKit.Load("hpbar_slant_fill"), new Color(1f, 1f, 1f, 0.35f));
            HudUiKit.Stretch(trail.rectTransform);
            shield = HudUiKit.NewImage("Shield", transform, HudUiKit.Load("hpbar_slant_fill"), new Color(1f, 0.91f, 0.66f, 1f));
            HudUiKit.Stretch(shield.rectTransform);
            fill = HudUiKit.NewImage("Fill", transform, HudUiKit.Load("hpbar_slant_fill"), Color.white);
            HudUiKit.Stretch(fill.rectTransform);
            foreach (Image bar in new[] { trail, shield, fill })
            {
                bar.type = Image.Type.Filled;
                bar.fillMethod = Image.FillMethod.Horizontal;
            }

            Image frame = HudUiKit.NewImage("Frame", transform, HudUiKit.Load("hpbar_slant_frame"), Color.white);
            HudUiKit.Stretch(frame.rectTransform);

            label = HudUiKit.NewText("Label", transform, "100/100", 20f, HudUiKit.Value, TextAlignmentOptions.MidlineLeft);
            HudUiKit.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(28f, 0f);
#endif
        }
    }
}
