using System.Collections;
using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.Audio;
using Assets.Members.HJH._02.Scripts.Char.Character;
using Assets.Members.HJH._02.Scripts.Char.TopDown;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using DG.Tweening;
using HJH.Fx;
using Members.JJH._02_Scripts.Agents.Enemies;
using Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills.DamageProjectiles;
using Members.JJH._02_Scripts.Systems.ObjectPoolSystem.Runtime;
using Members.KYR._01.Scripts.Currency;
using Members.KYR._01.Scripts.Player;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class BossClearOverlay : MonoBehaviour, IUiBake
    {
        [SerializeField, Tooltip("메인 화면 씬 이름 (빌드 설정에 있어야 함)")]
        private string menuScene = "MainMenu";

        [Header("쓰러지는 장면 (실제 초)")]
        [SerializeField, Range(0.05f, 1f)] private float slowScale = 0.25f;
        [SerializeField, Min(0f)] private float slowTime = 1.2f;
        [SerializeField, Min(0.5f), Tooltip("보스를 비추다가 화면이 어두워지기까지")] private float watchTime = 3.6f;
        [SerializeField, Min(0.05f)] private float cameraTime = 1.6f;
        [SerializeField, Min(3f), Tooltip("보스를 비출 때 카메라 거리")] private float cameraDistance = 12f;
        [SerializeField, Min(0.05f)] private float fadeTime = 1.6f;
        [SerializeField, Min(0f), Tooltip("어두워지기 이만큼 전에 마지막 대폭발")] private float finaleLead = 1f;
        [SerializeField] private Color burstColor = new(0.45f, 1f, 0.65f);

        [SerializeField, Tooltip("HJH/FX/보스 파티클 만들기 가 연결")] private BossFxSet effects;

        [Header("구워 둔 화면 (HJH/UI/결과 화면 굽기)")]
        [SerializeField] private GameObject screen;
        [SerializeField] private Image flash;
        [SerializeField] private RectTransform topBar;
        [SerializeField] private RectTransform bottomBar;
        [SerializeField] private CanvasGroup black;
        [SerializeField, Tooltip("검은 화면 위에 위에서부터 차례로 나타나는 것들")] private CanvasGroup[] reveals;
        [SerializeField] private CanvasGroup buttonGroup;
        [SerializeField] private RunStatsView stats;

        private static readonly int DeadState = Animator.StringToHash("DEAD");

        private readonly List<Canvas> _hidden = new();
        private AbstractEnemy _boss;
        private Vector3 _bossPosition;
        private bool _ready;
        private bool _leaving;

        public static bool IsPlaying { get; private set; }
        public bool IsReady => _ready;

        private void Awake()
        {
            IsPlaying = false;
            if (screen != null)
                screen.SetActive(false);
        }

        private void OnDestroy()
        {
            IsPlaying = false;
            foreach (Canvas canvas in _hidden)
            {
                if (canvas != null)
                    canvas.enabled = true;
            }
        }

        public void Show(AbstractEnemy boss)
        {
            if (IsPlaying)
                return;

            PlayerAgent player = FindFirstObjectByType<PlayerAgent>();
            if (player == null || !player.IsAlive)
                return;

            RunSoul.Settle();
            FirstRunReward.Pay();
            if (screen == null)
                return;

            _boss = boss;
            _bossPosition = boss != null ? boss.transform.position : player.transform.position;
            StartCoroutine(Play());
        }

        private void Update()
        {
            if (IsPlaying)
                UpdatePlaying();
        }

        private IEnumerator Play()
        {
            IsPlaying = true;
            UiFocusService.Acquire(this);
            HideOtherUi();

            screen.SetActive(true);
            black.alpha = 0f;
            black.blocksRaycasts = false;
            buttonGroup.interactable = false;
            foreach (CanvasGroup reveal in reveals)
                reveal.alpha = 0f;

            flash.color = new Color(1f, 0.97f, 0.9f, 0.85f);
            flash.DOFade(0f, 0.6f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(flash.gameObject);
            SlideIn(topBar, 1f);
            SlideIn(bottomBar, -1f);

            HitFeel.SlowMo(slowScale, slowTime);
            PlayBossDeath();
            ClearHazards();
            MoveCamera();

            Coroutine bursts = StartCoroutine(DeathBursts());

            yield return new WaitForSecondsRealtime(watchTime);

            black.blocksRaycasts = true;
            yield return black.DOFade(1f, fadeTime).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(black.gameObject).WaitForCompletion();

            StopCoroutine(bursts);
            ClearHazards();
            Time.timeScale = 0f;
            stats?.Refresh();
            HudUiKit.EnsureEventSystem();

            foreach (CanvasGroup reveal in reveals)
            {
                yield return new WaitForSecondsRealtime(0.35f);
                var rect = (RectTransform)reveal.transform;
                Vector2 home = rect.anchoredPosition;
                rect.anchoredPosition = home + Vector2.down * 24f;
                rect.DOAnchorPos(home, 0.7f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(rect.gameObject);
                yield return reveal.DOFade(1f, 0.7f).SetUpdate(true).SetLink(reveal.gameObject).WaitForCompletion();
            }

            buttonGroup.interactable = true;
            _ready = true;
        }

        private void UpdatePlaying()
        {
            Cursor.visible = _ready;
            if (!_ready || _leaving || Keyboard.current == null)
                return;

            Cursor.lockState = CursorLockMode.None;
            if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
                GoToMenu();
        }

        private void SlideIn(RectTransform bar, float direction)
        {
            bar.anchoredPosition = new Vector2(0f, direction * bar.sizeDelta.y);
            bar.DOAnchorPos(Vector2.zero, 0.7f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(bar.gameObject);
        }

        private void HideOtherUi()
        {
            foreach (AimCursorView aim in FindObjectsByType<AimCursorView>(FindObjectsSortMode.None))
                aim.gameObject.SetActive(false);

            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.enabled || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace || canvas.transform.IsChildOf(transform))
                    continue;
                canvas.enabled = false;
                _hidden.Add(canvas);
            }
        }

        private IEnumerator DeathBursts()
        {
            float start = Time.unscaledTime;
            float finale = Mathf.Max(0.5f, watchTime - finaleLead);
            float next = start + 0.25f;
            Vector3 center = _bossPosition + Vector3.up * 2f;

            while (Time.unscaledTime - start < finale)
            {
                if (Time.unscaledTime >= next)
                {
                    float progress = (Time.unscaledTime - start) / finale;
                    ClearHazards();
                    next = Time.unscaledTime + Mathf.Lerp(0.34f, 0.1f, progress);
                    Vector3 point = center + Vector3.Scale(Random.insideUnitSphere, new Vector3(2.2f, 1.6f, 2.2f));
                    if (effects != null)
                    {
                        BossFxSet.Spawn(BossFxSet.Pick(effects.deathPops), point, Mathf.Lerp(0.7f, 1.3f, progress), 3f);
                        BossFxSet.Spawn(BossFxSet.Pick(effects.hits), center + Random.insideUnitSphere * 2f, 1f, 3f);
                    }
                    if (_boss != null)
                        HitFlash.Flash(_boss, burstColor, 0.1f);
                    HitFeel.Shake(Mathf.Lerp(0.15f, 0.45f, progress), 0.2f);
                    if (SoundManager.Library != null)
                        SoundManager.Play(SoundManager.Library.hit, point, 1f, Mathf.Lerp(0.6f, 1.2f, progress));
                }
                yield return null;
            }

            if (_boss != null)
                Dissolve.Begin(_boss, burstColor, 0f, 0.8f);

            Vector3 ground = _bossPosition + Vector3.up * 0.15f;
            flash.DOKill();
            flash.color = new Color(1f, 0.98f, 0.9f, 0.7f);
            flash.DOFade(0f, 0.7f).SetEase(Ease.InQuad).SetUpdate(true).SetLink(flash.gameObject);
            if (effects != null)
            {
                BossFxSet.Spawn(effects.deathFinale, center, 1f, 8f);
                for (int i = 0; i < 6; i++)
                    BossFxSet.Spawn(effects.rootEruption, ground + Quaternion.Euler(0f, 60f * i, 0f) * Vector3.forward * 5f, 1f, 4f);
            }
            HitFeel.Shake(0.8f, 0.7f);
            ScreenPulse.ImpactFrame(0.08f);
            if (SoundManager.Library != null)
                SoundManager.Play(SoundManager.Library.heavyImpact, ground, 1.2f, 0.55f);
        }

        private void ClearHazards()
        {
            foreach (PoisonArea area in FindObjectsByType<PoisonArea>(FindObjectsSortMode.None))
                Destroy(area.gameObject);

            PoolInitializer pool = FindFirstObjectByType<PoolInitializer>();
            foreach (BossMovingRootProjectile root in FindObjectsByType<BossMovingRootProjectile>(FindObjectsSortMode.None))
            {
                if (pool != null)
                    pool.Push(root);
                else
                    root.gameObject.SetActive(false);
            }

            if (_boss != null && _boss.SkillModule != null && _boss.SkillModule.AreaVisualizer != null)
            {
                _boss.SkillModule.AreaVisualizer.Hide();
                _boss.SkillModule.AreaVisualizer.enabled = false;
            }
        }

        private void PlayBossDeath()
        {
            if (_boss == null)
                return;

            _boss.StopBehavior();
            Animator animator = _boss.GetComponentInChildren<Animator>();
            if (animator != null && animator.HasState(0, DeadState) && animator.GetCurrentAnimatorStateInfo(0).shortNameHash != DeadState)
                animator.CrossFadeInFixedTime(DeadState, 0.15f, 0);
        }

        private void MoveCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
                return;

            var brain = cam.GetComponent<CinemachineBrain>();
            var player = FindFirstObjectByType<TopDownCameraImpact>();
            if (brain == null || player == null)
                return;

            brain.IgnoreTimeScale = true;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, cameraTime);

            Transform view = cam.transform;
            Vector3 focus = _bossPosition + Vector3.up * 1.5f;
            Vector3 close = focus - view.forward * cameraDistance;
            Vector3 closer = focus - view.forward * (cameraDistance * 0.82f);

            var shotObject = new GameObject("CM Boss Death");
            shotObject.transform.SetPositionAndRotation(close, view.rotation);
            var shot = shotObject.AddComponent<CinemachineCamera>();
            shot.Lens = ((CinemachineCamera)player.ComponentOwner).Lens;
            shot.Priority = new PrioritySettings { Enabled = true, Value = 100 };

            shotObject.transform.DOMove(closer, Mathf.Max(0.1f, watchTime + fadeTime - cameraTime))
                .SetDelay(cameraTime)
                .SetEase(Ease.Linear)
                .SetUpdate(true)
                .SetLink(shotObject);
        }

        public void DebugGoToMenu() => GoToMenu();

        public void GoToMenu()
        {
            if (!_ready || _leaving)
                return;

            _leaving = true;
            buttonGroup.interactable = false;
            CharacterSelection.Clear();

            Sequence leave = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            foreach (CanvasGroup reveal in reveals)
                leave.Join(reveal.DOFade(0f, 0.35f));
            leave.OnComplete(() =>
            {
                Time.timeScale = 1f;
                UiFocusService.Release(this);
                SceneManager.LoadScene(menuScene);
            });
        }

        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            HudUiKit.ClearChildren(transform);

            var canvasGo = new GameObject("BossClearCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            screen = canvasGo;
            Transform root = canvasGo.transform;
            var middle = new Vector2(0.5f, 0.5f);

            topBar = Bar(root, "TopBar", 1f);
            bottomBar = Bar(root, "BottomBar", 0f);

            flash = HudUiKit.NewImage("Flash", root, null, new Color(1f, 1f, 1f, 0f));
            HudUiKit.Stretch(flash.rectTransform);

            Image back = HudUiKit.NewImage("Black", root, null, Color.black);
            HudUiKit.Stretch(back.rectTransform);
            back.raycastTarget = true;
            black = back.gameObject.AddComponent<CanvasGroup>();
            black.alpha = 0f;

            CanvasGroup heading = Group(root, "Heading", 250f, 100f);
            TMP_Text eyebrow = HudUiKit.NewText("Eyebrow", heading.transform, "STAGE 1 CLEAR", 28f, HudUiKit.Gold, TextAlignmentOptions.Center, 18f);
            HudUiKit.Place(eyebrow.rectTransform, middle, new Vector2(0f, 14f), new Vector2(1200f, 40f));
            Image line = HudUiKit.NewImage("Line", heading.transform, HudUiKit.Load("divider"), new Color(1f, 0.95f, 0.8f, 0.7f));
            HudUiKit.Place(line.rectTransform, middle, new Vector2(0f, -28f), new Vector2(640f, 16f));

            CanvasGroup first = Group(root, "Played", 150f, 80f);
            TMP_Text played = HudUiKit.NewText("Text", first.transform, "첫 번째 스테이지를 플레이하셨습니다", 54f, HudUiKit.Title, TextAlignmentOptions.Center, 4f);
            HudUiKit.Stretch(played.rectTransform);

            CanvasGroup second = Group(root, "Coming", 80f, 50f);
            TMP_Text coming = HudUiKit.NewText("Text", second.transform, "이후의 스테이지는 아직 개발 중입니다.", 28f, HudUiKit.Label, TextAlignmentOptions.Center, 2f);
            HudUiKit.Stretch(coming.rectTransform);

            CanvasGroup numbers = Group(root, "Result", -60f, 110f);
            stats = RunStatsView.Build(numbers.transform, Vector2.zero);

            buttonGroup = Group(root, "Leave", -210f, 76f);
            Image buttonBack = HudUiKit.NewImage("Button", buttonGroup.transform, HudUiKit.Load("button_hover"), Color.white);
            HudUiKit.Place(buttonBack.rectTransform, middle, Vector2.zero, new Vector2(520f, 76f));
            buttonBack.raycastTarget = true;
            TMP_Text label = HudUiKit.NewText("Label", buttonBack.transform, "메인 화면으로", 30f, HudUiKit.Title, TextAlignmentOptions.Center, 2f);
            HudUiKit.Stretch(label.rectTransform);
            var button = buttonBack.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonBack;
            button.transition = Selectable.Transition.None;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, GoToMenu);

            reveals = new[] { heading, first, second, numbers, buttonGroup };
            canvasGo.SetActive(false);
#endif
        }

#if UNITY_EDITOR
        private static RectTransform Bar(Transform parent, string name, float edge)
        {
            Image bar = HudUiKit.NewImage(name, parent, null, Color.black);
            RectTransform rect = bar.rectTransform;
            rect.anchorMin = new Vector2(0f, edge);
            rect.anchorMax = new Vector2(1f, edge);
            rect.pivot = new Vector2(0.5f, edge);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 120f);
            return rect;
        }

        private static CanvasGroup Group(Transform parent, string name, float y, float height)
        {
            RectTransform rect = HudUiKit.NewRect(name, parent);
            HudUiKit.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1400f, height));
            return rect.gameObject.AddComponent<CanvasGroup>();
        }
#endif
    }
}
