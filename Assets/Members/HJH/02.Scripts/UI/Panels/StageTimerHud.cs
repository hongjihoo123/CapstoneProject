using System;
using Members.JJH._02_Scripts.Map;
using Members.JJH._02_Scripts.Systems.EventChannelSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem.Events;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class StageTimerHud : MonoBehaviour, IUiBake
    {
        [Serializable]
        public struct SceneTitle
        {
            public string scene;
            public string title;
        }

        [SerializeField] private string stageName;
        [SerializeField, Tooltip("맵 선택 카드에 없는 씬의 표시 이름")]
        private SceneTitle[] extraTitles = { new() { scene = "Map_Training", title = "왕국 훈련장" } };
        [SerializeField, Min(0f)] private float mapWait = 0.5f;
        [SerializeField] private TMP_Text time;
        [SerializeField] private TMP_Text stage;
        [SerializeField] private bool showHundredths;
        [SerializeField] private EventChannelSO mapChannel;

        private const string SubHex = "93A3B5";

        private bool _named;

        private void Awake()
        {
            if (stage != null)
                stage.text = "";
            TryName(false);
        }

        private void Update()
        {
            if (!_named)
                TryName(Time.timeSinceLevelLoad >= mapWait);

            if (time == null)
                return;
            float now = Time.timeSinceLevelLoad;
            int total = Mathf.FloorToInt(now);
            time.text = showHundredths
                ? $"{total / 60:00}:{total % 60:00}<size=45%><voffset=1.1em><color=#{SubHex}> {Mathf.FloorToInt((now - total) * 100f):00}</color></voffset></size>"
                : $"{total / 60:00}:{total % 60:00}";
        }

        private void TryName(bool giveUp)
        {
            if (stage == null)
            {
                _named = true;
                return;
            }

            string title = Resolve(SceneManager.GetActiveScene().name, giveUp);
            if (title == null)
                return;
            stage.text = title;
            _named = true;
        }

        private string Resolve(string scene, bool giveUp)
        {
            if (!string.IsNullOrEmpty(stageName))
                return stageName;

            MapNameRequestedEvent request =
                MapEvents.MapNameRequestedEvent.Init(scene);
            mapChannel.RaiseEvent(request);

            if (!string.IsNullOrEmpty(request.MapName))
                return request.MapName;

            foreach (SceneTitle extra in extraTitles)
                if (extra.scene == scene && !string.IsNullOrEmpty(extra.title))
                    return extra.title;

            return giveUp ? scene : null;
        }
        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            HudUiKit.ClearChildren(transform);
            HudUiKit.Place((RectTransform)transform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(520f, 48f));

            time = HudUiKit.NewText("Time", transform, "00:00", 32f, HudUiKit.Title, TextAlignmentOptions.MidlineRight, 2f);
            HudUiKit.Place(time.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-18f, 0f), new Vector2(200f, 48f), new Vector2(1f, 0.5f));

            var line = HudUiKit.NewImage("Divider", transform, null, new Color(0.75f, 0.85f, 0.92f, 0.5f));
            HudUiKit.Place(line.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1.5f, 30f));

            stage = HudUiKit.NewText("Stage", transform, "Stage", 22f, HudUiKit.Title, TextAlignmentOptions.MidlineLeft);
            HudUiKit.Place(stage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(18f, 0f), new Vector2(300f, 48f), new Vector2(0f, 0.5f));
#endif
        }
    }
}
