using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI.HealthBar
{
    public sealed class BossHpNumber : MonoBehaviour
    {
        [SerializeField] private Slider source;
        [SerializeField] private TMP_Text label;

        private int _current = -1;
        private int _max = -1;

        private void LateUpdate()
        {
            if (source == null || label == null)
                return;

            int current = Mathf.CeilToInt(source.value);
            int max = Mathf.RoundToInt(source.maxValue);
            if (current == _current && max == _max)
                return;

            _current = current;
            _max = max;
            label.text = $"{current:N0} / {max:N0}";
        }
    }
}
