using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Members.JJH._02_Scripts.ElementsSystem.CorruptionSystem
{
    public class CorruptionGaugeUI : MonoBehaviour
    {
        [SerializeField] private Slider corruptionSlider;
        [SerializeField] private TextMeshProUGUI corruptionText;
        [SerializeField] private CanvasGroup _hudGroup;

        private bool _hudVisible = true;

        public void Initialize(float maxGauge, float currentGauge)
        {
            if (corruptionSlider == null || corruptionText == null)
            {
                Debug.LogWarning($"[CorruptionGaugeUI] Slider나 Text가 연결되지 않았습니다.", this);
                return;
            }

            corruptionSlider.minValue = 0f;
            corruptionSlider.maxValue = maxGauge;
            corruptionSlider.interactable = false;

            SetGauge(currentGauge);
        }

        public void SetGauge(float value)
        {
            float clampedValue = Mathf.Clamp(value, corruptionSlider.minValue, corruptionSlider.maxValue);
            corruptionSlider.value = clampedValue;

            float normalizedValue = Mathf.InverseLerp(corruptionSlider.minValue, corruptionSlider.maxValue, clampedValue);
            corruptionText.text = $"{Mathf.RoundToInt(normalizedValue * 100f)}%";
        }

        public void SetHudVisible(bool visible)
        {
            _hudVisible = visible;

            _hudGroup.alpha = visible ? 1f : 0f;
            _hudGroup.interactable = visible;
            _hudGroup.blocksRaycasts = visible;
        }
    }
}
