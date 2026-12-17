using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Members.KYR._01.Scripts.Relic.UI
{
    public class RelicTagWidget : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private Material grayMaterial;
        [SerializeField] private Color inactiveTextColor = new(0.55f, 0.55f, 0.55f, 1f);

        public void Show(RelicTagSo tag, int count, bool active)
        {
            gameObject.SetActive(true);
            Color textColor = active ? Color.white : inactiveTextColor;

            if (icon != null)
            {
                icon.sprite = tag.Icon;
                icon.enabled = tag.Icon != null;
                icon.material = active ? null : grayMaterial;
            }

            if (nameText != null)
            {
                nameText.text = tag.DisplayName;
                nameText.color = textColor;
            }

            if (countText != null)
            {
                countText.text = $"{count}/{tag.TopTierStacks}";
                countText.color = textColor;
            }
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
