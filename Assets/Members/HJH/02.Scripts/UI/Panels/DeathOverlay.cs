using Assets.Members.HJH._02.Scripts.Char.Character;
using DG.Tweening;
using Members.KYR._01.Scripts.Currency;
using Members.KYR._01.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class DeathOverlay : MonoBehaviour, IUiBake
    {
        [SerializeField, Tooltip("메인 화면 씬 이름 (빌드 설정에 있어야 함)")]
        private string menuScene = "MainMenu";
        [SerializeField, Min(0f), Tooltip("죽은 뒤 (실제 초) 이만큼 지나면 나타남. 쓰러지는 슬로모션이 끝난 뒤")]
        private float showDelay = 1.6f;
        [SerializeField, Min(0.05f)] private float fadeTime = 0.6f;

        [SerializeField] private CanvasGroup group;
        [SerializeField] private RunStatsView stats;

        private PlayerAgent _agent;
        private float _deadSince = -1f;
        private bool _shown;
        private bool _seenAlive;
        private bool _leaving;

        private void Awake()
        {
            if (group == null)
                return;
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            HudUiKit.ClearChildren(transform);
            var rect = (RectTransform)transform;
            HudUiKit.Stretch(rect);
            rect.SetAsLastSibling();
            group = GetComponent<CanvasGroup>() ? GetComponent<CanvasGroup>() : gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var middle = new Vector2(0.5f, 0.5f);

            Image dim = HudUiKit.NewImage("Dim", transform, null, new Color(0.02f, 0.01f, 0.03f, 0.82f));
            HudUiKit.Stretch(dim.rectTransform);

            Image glow = HudUiKit.NewImage("RedGlow", transform, HudUiKit.Load("soft_glow"), new Color(0.8f, 0.1f, 0.1f, 0.35f));
            HudUiKit.Place(glow.rectTransform, middle, new Vector2(0f, 60f), new Vector2(1500f, 700f));

            TMP_Text title = HudUiKit.NewText("Title", transform, "쓰러졌습니다", 72f, new Color(0.95f, 0.85f, 0.85f), TextAlignmentOptions.Center, 10f);
            HudUiKit.Place(title.rectTransform, middle, new Vector2(0f, 170f), new Vector2(1200f, 110f));

            Image line = HudUiKit.NewImage("Line", transform, HudUiKit.Load("divider"), new Color(1f, 0.8f, 0.8f, 0.7f));
            HudUiKit.Place(line.rectTransform, middle, new Vector2(0f, 98f), new Vector2(560f, 18f));

            stats = RunStatsView.Build(transform, new Vector2(0f, 20f));

            Image buttonBack = HudUiKit.NewImage("Button", transform, HudUiKit.Load("button_hover"), Color.white);
            HudUiKit.Place(buttonBack.rectTransform, middle, new Vector2(0f, -120f), new Vector2(520f, 76f));
            buttonBack.raycastTarget = true;
            TMP_Text label = HudUiKit.NewText("Label", buttonBack.transform, "메인 화면으로", 30f, HudUiKit.Title, TextAlignmentOptions.Center, 2f);
            HudUiKit.Stretch(label.rectTransform);
            var button = buttonBack.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonBack;
            button.transition = Selectable.Transition.None;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, GoToMenu);
#endif
        }

        private void Update()
        {
            if (_leaving)
                return;

            if (!_shown)
            {
                if (_agent == null)
                    _agent = FindFirstObjectByType<PlayerAgent>();
                if (_agent == null || _agent.IsAlive || BossClearOverlay.IsPlaying)
                {
                    _seenAlive |= _agent != null && _agent.IsAlive;
                    _deadSince = -1f;
                    return;
                }

                if (_seenAlive)
                {
                    RunSoul.Settle();
                    FirstRunReward.Pay();
                }

                if (_deadSince < 0f)
                    _deadSince = Time.unscaledTime;
                if (Time.unscaledTime - _deadSince >= showDelay)
                    Show();
                return;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
                GoToMenu();
        }

        private void Show()
        {
            _shown = true;
            transform.SetAsLastSibling();
            stats?.Refresh();

            HudUiKit.EnsureEventSystem();

            foreach (AimCursorView aim in FindObjectsByType<AimCursorView>(FindObjectsSortMode.None))
                aim.gameObject.SetActive(false);

            group.blocksRaycasts = true;
            group.interactable = true;
            group.DOFade(1f, fadeTime).SetUpdate(true);
        }

        public bool IsShown => _shown;

        public void DebugGoToMenu() => GoToMenu();

        public void GoToMenu()
        {
            if (_leaving)
                return;

            _leaving = true;
            Time.timeScale = 1f;
            CharacterSelection.Clear();
            group.DOFade(0f, 0.2f).SetUpdate(true).OnComplete(() => SceneManager.LoadScene(menuScene));
        }
    }
}
