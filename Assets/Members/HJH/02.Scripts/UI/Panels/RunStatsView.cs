using System;
using Assets.Members.HJH._02.Scripts.Char.Character;
using TMPro;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.UI
{
    [Serializable]
    public sealed class RunStatsView
    {
        [SerializeField] private TMP_Text total;
        [SerializeField] private TMP_Text max;

        public void Refresh()
        {
            if (total != null)
                total.text = RunStats.Format(RunStats.TotalDamage);
            if (max != null)
                max.text = RunStats.Format(RunStats.MaxHit);
        }

#if UNITY_EDITOR
        public static RunStatsView Build(Transform parent, Vector2 position)
        {
            RectTransform root = HudUiKit.NewRect("RunStats", parent);
            HudUiKit.Place(root, new Vector2(0.5f, 0.5f), position, new Vector2(720f, 100f));
            return new RunStatsView
            {
                total = Column(root, "Total", "이번 런에 넣은 피해", -180f),
                max = Column(root, "Max", "최고 피해", 180f),
            };
        }

        private static TMP_Text Column(Transform root, string name, string label, float x)
        {
            var middle = new Vector2(0.5f, 0.5f);
            TMP_Text caption = HudUiKit.NewText(name + "Label", root, label, 20f, HudUiKit.Label, TextAlignmentOptions.Center, 2f);
            HudUiKit.Place(caption.rectTransform, middle, new Vector2(x, 28f), new Vector2(340f, 30f));
            TMP_Text value = HudUiKit.NewText(name + "Value", root, "0", 48f, HudUiKit.Gold, TextAlignmentOptions.Center, 2f);
            HudUiKit.Place(value.rectTransform, middle, new Vector2(x, -18f), new Vector2(340f, 60f));
            return value;
        }
#endif
    }
}
