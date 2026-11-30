using Assets.Members.HJH._02.Scripts.Char.Audio;
using Assets.Members.HJH._02.Scripts.Char.TopDown;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using HJH.Fx;
using DG.Tweening;
using Members.JJH._02_Scripts.Agents.Enemies;
using Members.KYR._01.Scripts.Player;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class BossFightFx : MonoBehaviour, IUiBake
    {
        [SerializeField, Min(5f), Tooltip("보스가 이 거리 안에 있고 조작이 가능해지면 전투 시작 연출")] private float engageDistance = 28f;
        [SerializeField, Tooltip("이 체력 비율 아래로 내려갈 때마다 휘청이는 연출")] private float[] breakRatios = { 0.75f, 0.25f };

        [Header("색")]
        [SerializeField] private Color introColor = new(0.55f, 1f, 0.6f);
        [SerializeField] private Color rageColor = new(1f, 0.28f, 0.18f);

        [Header("파티클 (HJH/FX/보스 파티클 만들기)")]
        [SerializeField] private BossFxSet effects;

        [Header("글자")]
        [SerializeField] private string introSubtitle = "숲의 수호자";
        [SerializeField] private string rageTitle = "광폭화";
        [SerializeField] private string rageSubtitle = "수호자가 분노합니다";
        [SerializeField] private string breakTitle = "균열";

        [Header("구워 둔 배너")]
        [SerializeField] private CanvasGroup banner;
        [SerializeField] private RectTransform bannerBody;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private Image line;

        private BossEnemy _boss;
        private PlayerAgent _player;
        private BossPhase _phase;
        private bool _engaged;
        private int _broken;
        private float _nextSearch;
        private float _nextPulse;
        private Sequence _show;
        private GameObject _rageAura;
        private GameObject _awakenAura;
        private PlayableDirector _director;
        private int _cue;
        private bool _awakened;
        private float _nextHit;
        private int _hitIndex;

        private static BossFightFx _active;

        public static bool PlayHit(Vector3 point, Vector3 direction, bool critical) =>
            _active != null && _active.Hit(point, direction, critical);

        private void Awake()
        {
            _active = this;
            if (banner != null)
                banner.alpha = 0f;
        }

        private void OnDestroy()
        {
            if (_active == this)
                _active = null;
        }

        private void Update()
        {
            if (BossClearOverlay.IsPlaying)
            {
                Hide();
                StopAuras();
                return;
            }

            if (_boss == null)
            {
                Find();
                return;
            }

            if (!_boss.IsAlive || Time.timeScale <= 0f)
                return;

            if (!_engaged)
            {
                WatchIntro();
                TryEngage();
                return;
            }

            WatchPhase();
            WatchHealth();

            if (_rageAura != null)
                _rageAura.transform.position = Ground();
        }

        private bool Hit(Vector3 point, Vector3 direction, bool critical)
        {
            if (effects == null || effects.hits == null || effects.hits.Length == 0)
                return false;

            if (!critical && Time.time < _nextHit)
                return true;

            _nextHit = Time.time + effects.hitInterval;
            GameObject prefab = critical ? effects.criticalHit : effects.hits[_hitIndex++ % effects.hits.Length];
            Camera cam = Camera.main;
            if (cam != null)
                point -= cam.transform.forward * 1.4f;
            BossFxSet.Spawn(prefab, point + Random.insideUnitSphere * 0.5f, Random.Range(0.85f, 1.15f), 3f);
            return true;
        }

        private void WatchIntro()
        {
            if (effects == null || !UiFocusService.IsUiFocused)
            {
                BossFxSet.StopAndDestroy(_awakenAura);
                _awakenAura = null;
                return;
            }

            if (_director == null)
                _director = FindFirstObjectByType<PlayableDirector>();
            if (_director == null || _director.state != PlayState.Playing)
                return;

            float now = (float)_director.time;
            if (!_awakened)
            {
                _awakened = true;
                _awakenAura = BossFxSet.Spawn(effects.awakenAura, Ground(), 1f, 0f);
                foreach (CinemachineCamera shot in FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (shot.GetComponent<TopDownCameraImpact>() == null)
                        shot.gameObject.AddComponent<TopDownCameraImpact>();
                }
            }

            if (_awakenAura != null && now >= effects.awakenStop)
            {
                BossFxSet.StopAndDestroy(_awakenAura, 5f);
                _awakenAura = null;
            }

            while (effects.intro != null && _cue < effects.intro.Length && now >= effects.intro[_cue].time)
                PlayCue(effects.intro[_cue++]);
        }

        private void PlayCue(BossFxSet.Cue cue)
        {
            Vector3 center = Ground() + cue.offset;
            if (cue.ringCount <= 0)
            {
                BossFxSet.Spawn(cue.prefab, center, cue.scale);
            }
            else
            {
                float turn = Random.Range(0f, 360f);
                for (int i = 0; i < cue.ringCount; i++)
                {
                    Vector3 side = Quaternion.Euler(0f, turn + 360f * i / cue.ringCount, 0f) * Vector3.forward;
                    BossFxSet.Spawn(cue.prefab, center + side * (cue.ringRadius * Random.Range(0.7f, 1.15f)), cue.scale * Random.Range(0.8f, 1.2f));
                }
            }

            if (cue.shake > 0f)
                HitFeel.Shake(cue.shake, 0.45f);
        }

        private void StopAuras()
        {
            BossFxSet.StopAndDestroy(_rageAura);
            BossFxSet.StopAndDestroy(_awakenAura);
            _rageAura = null;
            _awakenAura = null;
        }

        private void Find()
        {
            if (Time.unscaledTime < _nextSearch)
                return;

            _nextSearch = Time.unscaledTime + 0.5f;
            BossEnemy found = FindFirstObjectByType<BossEnemy>();
            if (found == null || !found.IsAlive)
                return;

            _boss = found;
            _phase = found.Phase;
            _engaged = false;
            _broken = 0;
        }

        private void TryEngage()
        {
            if (UiFocusService.IsUiFocused || Time.timeSinceLevelLoad < 0.5f)
                return;

            if (_player == null)
                _player = FindFirstObjectByType<PlayerAgent>();
            if (_player == null || Vector3.Distance(_player.transform.position, _boss.transform.position) > engageDistance)
                return;

            _engaged = true;
            Show(_boss.EnemyData.EnemyName, introSubtitle, introColor, 1.8f);
            Burst(introColor, 4f, 3);
            HitFeel.Shake(0.5f, 0.7f);
            ScreenPulse.Play(introColor, 0.35f, 0.5f);
            Sound(0.65f);
        }

        private void WatchPhase()
        {
            if (_boss.Phase != _phase)
            {
                _phase = _boss.Phase;
                if (_phase == BossPhase.Transition)
                {
                    Show(rageTitle, rageSubtitle, rageColor, 2f);
                    HitFeel.Play(0.14f, 0.7f);
                    HitFeel.SlowMo(0.3f, 1.1f, 0.5f);
                    HitFeel.Zoom(-0.18f, 2.2f, 0.55f);
                    ScreenPulse.Play(rageColor, 0.8f, 0.9f);
                    ScreenPulse.ImpactFrame(0.07f);
                    if (effects != null)
                    {
                        BossFxSet.Spawn(effects.rageBurst, Ground());
                        if (_rageAura == null)
                            _rageAura = BossFxSet.Spawn(effects.rageAura, Ground(), 1f, 0f);
                    }
                    Sound(0.5f);
                }
                else if (_phase == BossPhase.Phase2)
                {
                    if (effects != null)
                    {
                        BossFxSet.Spawn(effects.rageBurst, Ground(), 0.8f);
                        PlayCue(new BossFxSet.Cue { prefab = effects.rootEruption, scale = 1f, ringCount = 8, ringRadius = 6f });
                    }
                    HitFeel.Play(0.08f, 0.8f);
                    ScreenPulse.Play(rageColor, 0.5f, 0.5f);
                    Sound(0.6f);
                }
            }

            if (_phase == BossPhase.Phase1 || Time.time < _nextPulse)
                return;

            bool turning = _phase == BossPhase.Transition;
            _nextPulse = Time.time + (turning ? 0.28f : 0.45f);
            if (!turning)
                return;

            Fx.Shockwave(Ground(), rageColor, Random.Range(3f, 6f));
            HitFeel.Shake(0.22f, 0.2f);
            if (effects != null)
                PlayCue(new BossFxSet.Cue { prefab = effects.rootEruption, scale = 0.6f, ringCount = 1, ringRadius = Random.Range(3f, 7f) });
        }

        private void WatchHealth()
        {
            if (breakRatios == null || _broken >= breakRatios.Length || _boss.EnemyData.Health <= 0f)
                return;

            if (_boss.Health.CurrentHealth / _boss.EnemyData.Health > breakRatios[_broken])
                return;

            _broken++;
            Show(breakTitle, $"{_boss.EnemyData.EnemyName} 체력 {Mathf.RoundToInt(breakRatios[_broken - 1] * 100f)}%", Color.white, 1.1f);
            Vector3 body = Ground() + Vector3.up * 1.8f;
            if (effects != null)
                BossFxSet.Spawn(effects.breakBurst, body);
            HitFlash.Flash(_boss, Color.white, 0.25f);
            HitFeel.Play(0.12f, 0.6f);
            HitFeel.SlowMo(0.35f, 0.5f);
            ScreenPulse.ImpactFrame(0.06f);
            Sound(0.8f);
        }

        private Vector3 Ground() => _boss.transform.position + Vector3.up * 0.15f;

        private void Burst(Color color, float radius, int waves)
        {
            Vector3 ground = Ground();
            for (int i = 0; i < waves; i++)
            {
                float size = radius * (1f + 0.55f * i);
                Fx.After(0.12f * i, () => Fx.Shockwave(ground, color, size));
            }
        }

        private void Sound(float pitch)
        {
            if (SoundManager.Library != null)
                SoundManager.Play(SoundManager.Library.heavyImpact, Ground(), 1f, pitch);
        }

        private void Show(string head, string sub, Color color, float hold)
        {
            if (banner == null)
                return;

            title.text = head;
            subtitle.text = sub;
            title.color = Color.Lerp(Color.white, color, 0.55f);
            line.color = color;

            _show?.Kill();
            banner.alpha = 0f;
            bannerBody.localScale = Vector3.one * 1.45f;
            line.rectTransform.localScale = new Vector3(0f, 1f, 1f);
            _show = DOTween.Sequence().SetUpdate(true).SetLink(banner.gameObject)
                .Append(banner.DOFade(1f, 0.18f))
                .Join(bannerBody.DOScale(1f, 0.28f).SetEase(Ease.OutCubic))
                .Join(line.rectTransform.DOScaleX(1f, 0.45f).SetEase(Ease.OutCubic))
                .AppendInterval(hold)
                .Append(banner.DOFade(0f, 0.5f));
        }

        private void Hide()
        {
            _show?.Kill();
            if (banner != null)
                banner.alpha = 0f;
        }

        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            HudUiKit.ClearChildren(transform);

            var canvasGo = new GameObject("BossBannerCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var middle = new Vector2(0.5f, 0.5f);

            bannerBody = HudUiKit.NewRect("Banner", canvasGo.transform);
            HudUiKit.Place(bannerBody, middle, new Vector2(0f, 190f), new Vector2(1400f, 180f));
            banner = bannerBody.gameObject.AddComponent<CanvasGroup>();
            banner.alpha = 0f;
            banner.blocksRaycasts = false;
            banner.interactable = false;

            Image shade = HudUiKit.NewImage("Shade", bannerBody, HudUiKit.Load("soft_glow"), new Color(0f, 0f, 0f, 0.75f));
            HudUiKit.Place(shade.rectTransform, middle, Vector2.zero, new Vector2(1500f, 330f));

            title = HudUiKit.NewText("Title", bannerBody, "보스", 92f, HudUiKit.Title, TextAlignmentOptions.Center, 16f);
            HudUiKit.Place(title.rectTransform, middle, new Vector2(0f, 24f), new Vector2(1400f, 110f));
            line = HudUiKit.NewImage("Line", bannerBody, HudUiKit.Load("divider"), Color.white);
            HudUiKit.Place(line.rectTransform, middle, new Vector2(0f, -38f), new Vector2(760f, 20f));
            subtitle = HudUiKit.NewText("Subtitle", bannerBody, "숲의 수호자", 28f, HudUiKit.Label, TextAlignmentOptions.Center, 8f);
            HudUiKit.Place(subtitle.rectTransform, middle, new Vector2(0f, -70f), new Vector2(1200f, 40f));
#endif
        }
    }
}
