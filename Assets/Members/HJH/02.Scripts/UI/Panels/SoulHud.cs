using Members.KYR._01.Scripts.Currency;
using TMPro;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class SoulHud : MonoBehaviour, IUiBake
    {
        [SerializeField] private TMP_Text text;
        [SerializeField, Tooltip("값이 바뀔 때 톡 커지는 묶음")] private RectTransform pop;

        private int _shown = -1;
        private float _popUntil;

        private void Update()
        {
            int value = RunSoul.Pending;
            if (value != _shown && text != null)
            {
                if (_shown >= 0)
                    _popUntil = Time.unscaledTime + 0.2f;
                _shown = value;
                text.text = value.ToString();
            }

            if (pop != null)
            {
                float t = Mathf.Clamp01((_popUntil - Time.unscaledTime) / 0.2f);
                pop.localScale = Vector3.one * (1f + 0.15f * t);
            }
        }

        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            HudUiKit.ClearChildren(transform);

            pop = HudUiKit.NewRect("Pop", transform);
            HudUiKit.Stretch(pop);

            UnityEngine.UI.Image icon = HudUiKit.NewImage("Icon", pop, HudUiKit.Load("soul_icon"), Color.white);
            HudUiKit.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(40f, 40f));

            text = HudUiKit.NewText("Text", pop, "0", 30f, new Color(0.84f, 0.76f, 1f, 1f), TextAlignmentOptions.MidlineLeft);
            HudUiKit.Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(54f, 0f), new Vector2(160f, 44f));
            text.fontStyle = FontStyles.Bold;
#endif
        }
    }
}
