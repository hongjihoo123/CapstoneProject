using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class ComboRouteHud : MonoBehaviour
    {
        [SerializeField, Tooltip("입력 칸 테두리 (왼쪽부터)")] private Image[] rings;
        [SerializeField, Tooltip("입력 칸 안 속성 그림 (켜져 있으면 채워진 칸)")] private Image[] fills;
        [SerializeField, Tooltip("빈 칸 가운데 점")] private Image[] dots;
        [SerializeField] private TMP_Text route;
        [SerializeField, Tooltip("속성 그림 → 이름 (같은 순서)")] private Sprite[] elementSprites;
        [SerializeField] private string[] elementNames = { "불", "물", "바람", "번개", "땅" };

        [SerializeField] private Color filledColor = new(0.8f, 0.82f, 0.85f, 0.8f);
        [SerializeField] private Color emptyColor = new(0.8f, 0.82f, 0.85f, 0.45f);
        [SerializeField] private Color nextColor = new(0.56f, 0.84f, 0.86f, 1f);
        [SerializeField] private string accentHex = "8FD6DC";

        private readonly StringBuilder _text = new();
        private int _lastKey = -1;

        private void LateUpdate()
        {
            if (fills == null || rings == null)
                return;

            int filled = 0;
            int key = 0;
            for (int i = 0; i < fills.Length; i++)
            {
                bool on = fills[i] != null && fills[i].enabled && fills[i].sprite != null;
                if (on && filled == i)
                    filled++;
                key = key * 31 + (on ? IndexOf(fills[i].sprite) + 2 : 1);
            }
            if (key == _lastKey)
                return;
            _lastKey = key;

            for (int i = 0; i < rings.Length; i++)
            {
                if (rings[i] != null)
                    rings[i].color = i < filled ? filledColor : i == filled ? nextColor : emptyColor;
                if (dots != null && i < dots.Length && dots[i] != null)
                    dots[i].enabled = i >= filled;
            }

            if (route == null)
                return;
            if (filled == 0)
            {
                route.text = string.Empty;
                return;
            }

            _text.Clear();
            for (int i = 0; i < filled; i++)
            {
                int index = IndexOf(fills[i].sprite);
                _text.Append(index >= 0 && index < elementNames.Length ? elementNames[index] : "?");
                _text.Append(" → ");
            }
            _text.Append(filled < fills.Length ? $"<color=#{accentHex}>?</color>" : string.Empty);
            route.text = _text.ToString().TrimEnd(' ', '→');
        }

        private int IndexOf(Sprite sprite)
        {
            if (elementSprites == null || sprite == null)
                return -1;
            for (int i = 0; i < elementSprites.Length; i++)
                if (elementSprites[i] == sprite)
                    return i;
            return -1;
        }
    }
}
