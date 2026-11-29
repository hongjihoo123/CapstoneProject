using System;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Assets.Members.HJH._02.Scripts.UI;
using Members.KYR._01.Scripts.Currency;
using Members.KYR._01.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Members.HJH._02.Scripts.Quest
{
    public class HealShrine : MonoBehaviour, IUiBake
    {
        [SerializeField] private float interactRadius = 2.2f;
        [SerializeField] private Key interactKey = Key.F;
        [SerializeField, Min(0.1f), Tooltip("체력 1 회복에 드는 골드")] private float goldPerHp = 1f;
        [SerializeField, Tooltip("머리 위 안내 글자 (프리팹 자식 Prompt)")] private TextMeshPro prompt;
        [SerializeField, Tooltip("화면 위 안내 프리팹 (05.Data/Prefab/UI/ScreenNotice)")] private ScreenNotice noticePrefab;
        [SerializeField] private Color healColor = new(0.45f, 1f, 0.55f, 1f);

        public static event Action<HealShrine, float> Healed;

        private PlayerAgent _player;
        private string _shown;

        public bool PlayerNear { get; private set; }

        private void Update()
        {
            if (_player == null && (_player = FindFirstObjectByType<PlayerAgent>()) == null)
                return;

            Vector3 delta = _player.transform.position - transform.position;
            delta.y = 0f;
            PlayerNear = _player.IsAlive && delta.sqrMagnitude <= interactRadius * interactRadius;

            if (prompt != null)
            {
                prompt.gameObject.SetActive(PlayerNear);
                if (PlayerNear)
                {
                    SetPrompt(PromptText());
                    Camera cam = Camera.main;
                    if (cam != null)
                        prompt.transform.rotation = cam.transform.rotation;
                }
            }

            Keyboard keyboard = Keyboard.current;
            if (PlayerNear && !UiFocusService.IsUiFocused && keyboard != null && keyboard[interactKey].wasPressedThisFrame)
                TryHeal();
        }

        private float Missing => _player.Health.MaxHealth - _player.Health.CurrentHealth;

        private int CostFor(float hp) => Mathf.CeilToInt(hp * goldPerHp - 0.001f);

        private static int Gold => GameBootstrap.Currency != null ? GameBootstrap.Currency.Get(CurrencyType.RunGold) : 0;

        private string PromptText()
        {
            if (Missing < 0.5f)
                return "체력이 가득 찼습니다";
            return $"<color=#FFD36B>{interactKey}</color>  체력 회복  <color=#FFD36B>{CostFor(Missing)}G</color>";
        }

        private void SetPrompt(string text)
        {
            if (_shown == text)
                return;
            _shown = text;
            prompt.text = text;
        }

        public bool TryHeal()
        {
            float missing = Missing;
            if (missing < 0.5f)
            {
                ScreenNotice.Show(noticePrefab, "체력이 가득 찼습니다", HudUiKit.Title);
                return false;
            }

            int pay = Mathf.Min(Gold, CostFor(missing));
            if (pay <= 0 || GameBootstrap.Currency == null || !GameBootstrap.Currency.TrySpend(CurrencyType.RunGold, pay))
            {
                ScreenNotice.Show(noticePrefab, "골드가 부족합니다", new Color(1f, 0.72f, 0.6f, 1f));
                return false;
            }

            float heal = Mathf.Min(missing, pay / goldPerHp);
            _player.Health.CurrentHealth = Mathf.Min(_player.Health.MaxHealth, _player.Health.CurrentHealth + heal);
            Fx.Shockwave(transform.position, healColor, 2.5f);
            Fx.Shockwave(_player.transform.position, healColor, 1.6f);
            ScreenNotice.Show(noticePrefab, $"체력 +{heal:0}   <color=#FFD36B>-{pay}G</color>", healColor);
            Healed?.Invoke(this, heal);
            return true;
        }

        [ContextMenu("레이아웃 굽기 (안내 글자 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            if (prompt != null)
                DestroyImmediate(prompt.gameObject);
            var go = new GameObject("Prompt");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2.8f, 0f);
            prompt = go.AddComponent<TextMeshPro>();
            if (HudUiKit.Font != null)
                prompt.font = HudUiKit.Font;
            prompt.text = $"<color=#FFD36B>{interactKey}</color>  체력 회복";
            prompt.fontSize = 5f;
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.textWrappingMode = TextWrappingModes.NoWrap;
            prompt.overflowMode = TextOverflowModes.Overflow;
            prompt.rectTransform.sizeDelta = new Vector2(12f, 1.5f);
            go.SetActive(false);
#endif
        }
    }
}
