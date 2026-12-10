using Members.JJH._02_Scripts.Systems.EventChannelSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem.Events;
using UnityEngine;

namespace Members.JJH._02_Scripts.ElementsSystem.CorruptionSystem
{
    public class CorruptionGaugeManager : MonoBehaviour
    {
        [Header("Event Channel")]
        [SerializeField] private EventChannelSO elementsChannel;

        [Header("UI")]
        [SerializeField] private CorruptionGaugeUI gaugeUI;

        [Header("Gauge")]
        [SerializeField, Min(0f)] private float maxGauge = 100f;
        [SerializeField, Min(0f)] private float initialGauge = 100f;
        [SerializeField, Min(0f)] private float recoveryDelay = 7f;
        [SerializeField, Min(0f)] private float increasePerSecond = 5f;

        [Header("Combo Recovery")]
        [SerializeField, Min(0)] private int minRecoveryPerElement = 7;
        [SerializeField, Min(0)] private int maxRecoveryPerElement = 10;

        private float _gauge;
        private float _timeSinceCombo;

        public float Gauge => _gauge;
        public float MaxGauge => maxGauge;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            _gauge = Mathf.Clamp(initialGauge, 0f, maxGauge);
            _timeSinceCombo = recoveryDelay;

            if (gaugeUI != null)
                gaugeUI.Initialize(maxGauge, _gauge);
        }

        private void OnEnable()
        {
            if (elementsChannel == null)
                return;

            elementsChannel.AddListener<ElementComboCompleteEvent>(HandleComboComplete);
        }

        private void OnDisable()
        {
            if (elementsChannel != null)
                elementsChannel.RemoveListener<ElementComboCompleteEvent>(HandleComboComplete);
        }

        private void Update()
        {
            if (_gauge >= maxGauge || _timeSinceCombo < recoveryDelay)
            {
                _timeSinceCombo += Time.deltaTime;
                return;
            }

            SetGauge(_gauge + increasePerSecond * Time.deltaTime);
        }

        private void HandleComboComplete(ElementComboCompleteEvent evt)
        {
            if (evt.Sequence == null || evt.Sequence.Count == 0)
                return;

            int min = Mathf.Min(minRecoveryPerElement, maxRecoveryPerElement);
            int maxExclusive = Mathf.Max(minRecoveryPerElement, maxRecoveryPerElement) + 1;

            for (int i = 0; i < evt.Sequence.Count; i++)
            {
                int recovery = UnityEngine.Random.Range(min, maxExclusive);
                _gauge -= recovery;
            }

            _gauge = Mathf.Max(0f, _gauge);
            _timeSinceCombo = 0f;
            UpdateGaugeUI();
        }

        private void SetGauge(float value)
        {
            float newGauge = Mathf.Clamp(value, 0f, maxGauge);

            if (Mathf.Approximately(_gauge, newGauge))
                return;

            _gauge = newGauge;
            UpdateGaugeUI();
        }

        private void UpdateGaugeUI()
        {
            if (gaugeUI != null)
                gaugeUI.SetGauge(_gauge);
        }
    }
}
