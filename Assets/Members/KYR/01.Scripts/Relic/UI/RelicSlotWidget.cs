using System;
using UnityEngine;
using UnityEngine.UI;

namespace Members.KYR._01.Scripts.Relic.UI
{
    public class RelicSlotWidget : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Image frame;
        [SerializeField] private GameObject selectedMark;
        [SerializeField] private Color emptyFrameColor = new(1f, 1f, 1f, 0.25f);

        private int _index;
        private Action<int> _onClick;

        private void Awake()
        {
            if (button != null)
                button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClick);
        }

        public void Bind(int index, Action<int> onClick)
        {
            _index = index;
            _onClick = onClick;
        }

        public void Show(RelicSo relic, bool selected)
        {
            if (icon != null)
            {
                icon.sprite = relic != null ? relic.Icon : null;
                icon.enabled = icon.sprite != null;
            }

            if (frame != null)
                frame.color = relic != null ? RelicText.RarityColor(relic.Rarity) : emptyFrameColor;

            if (selectedMark != null)
                selectedMark.SetActive(selected);

            if (button != null)
                button.interactable = relic != null;
        }

        private void HandleClick() => _onClick?.Invoke(_index);
    }
}
