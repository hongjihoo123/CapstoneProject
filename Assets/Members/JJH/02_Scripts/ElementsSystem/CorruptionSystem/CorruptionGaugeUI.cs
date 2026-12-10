using UnityEngine;
using UnityEngine.UI;

namespace Members.JJH._02_Scripts.ElementsSystem.CorruptionSystem
{
    public class CorruptionGaugeUI : MonoBehaviour
    {
        [SerializeField] private Slider corruptionSlider;

        public void Initialize(float maxGauge, float currentGauge)
        {
            if (corruptionSlider == null)
            {
                Debug.LogWarning($"{nameof(CorruptionGaugeUI)}: Slider가 연결되지 않았습니다.", this);
                return;
            }

            corruptionSlider.minValue = 0f;
            corruptionSlider.maxValue = maxGauge;
            corruptionSlider.interactable = false;

            SetGauge(currentGauge);
        }

        public void SetGauge(float value)
        {
            if (corruptionSlider != null)
                corruptionSlider.value = Mathf.Clamp(value, corruptionSlider.minValue, corruptionSlider.maxValue);
        }
    }
}
