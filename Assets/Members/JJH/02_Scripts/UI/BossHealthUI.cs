using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Members.JJH._02_Scripts.Agents.Enemies;

namespace Members.JJH._02_Scripts.UI
{
    public class BossHealthUI : MonoBehaviour
    {
        [Header("Boss")]
        [SerializeField] private AbstractEnemy boss;

        [Header("UI")]
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Slider delayedHealthSlider;
        [SerializeField] private TextMeshProUGUI bossNameText;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Settings")]
        [SerializeField] private float delayedHealthDelay = 0.5f;
        [SerializeField] private float delayedHealthDuration = 0.8f;
        [SerializeField] private float fadeDelay = 3f;
        [SerializeField] private float fadeDuration = 1.5f;
        [SerializeField] private float healthTweenDuration = 0.2f;
        [SerializeField] private float introFillDuration = 0.4f;

        private Tween _healthTween;
        private Tween _fadeTween;
        private Tween _delayedHealthTween;
        private Tween _delayedHealthDelayTween;

        private bool _isDead;

        private bool _isIntroFilling;
        private float _lastHealth;
        private float _delayedTargetHealth;

        private void Awake()
        {
            healthSlider.maxValue = boss.EnemyData.Health;
            healthSlider.value = boss.EnemyData.Health;
            bossNameText.text = boss.EnemyData.EnemyName;
            delayedHealthSlider.maxValue = boss.EnemyData.Health;
            delayedHealthSlider.value = boss.EnemyData.Health;
            canvasGroup.alpha = 1f;
        }

        private void Start()
        {
            boss.Health.OnDeathEvent?.AddListener(HandleOnDeath);
            _lastHealth = boss.Health.CurrentHealth;
        }

        private void OnDestroy()
        {
            if (boss != null && boss.Health != null)
                boss.Health.OnDeathEvent?.RemoveListener(HandleOnDeath);

            _healthTween?.Kill();
            _delayedHealthTween?.Kill();
            _delayedHealthDelayTween?.Kill();
            _fadeTween?.Kill();
        }

        private void HandleOnDeath()
        {
            if (_isDead)
                return;

            _isDead = true;
            _isIntroFilling = false;
            _lastHealth = 0f;

            _healthTween?.Kill();
            _delayedHealthTween?.Kill();
            _delayedHealthDelayTween?.Kill();

            _healthTween = healthSlider.DOValue(0f, healthTweenDuration);
            _delayedHealthTween = delayedHealthSlider
                .DOValue(0f, healthTweenDuration);

            _fadeTween = DOVirtual.DelayedCall(fadeDelay, () =>
            {
                _fadeTween = canvasGroup.DOFade(0f, fadeDuration)
                    .OnComplete(() => gameObject.SetActive(false));
            });
        }

        private void Update()
        {
            if (_isDead)
                return;

            if (boss == null || !boss.gameObject.activeInHierarchy)
            {
                HandleOnDeath();
                return;
            }

            float currentHealth = boss.Health.CurrentHealth;

            if (Mathf.Approximately(_lastHealth, currentHealth))
                return;

            _lastHealth = currentHealth;

            if (_isIntroFilling)
            {
                _isIntroFilling = false;

                _healthTween?.Kill();
                _delayedHealthTween?.Kill();

                _healthTween = healthSlider.DOValue(currentHealth, 0.05f);
                _delayedHealthTween = delayedHealthSlider.DOValue(currentHealth, 0.05f);

                return;
            }

            _healthTween?.Kill();
            _healthTween = healthSlider.DOValue(currentHealth, healthTweenDuration);

            if (currentHealth < delayedHealthSlider.value)
            {
                _delayedTargetHealth = currentHealth;

                if (_delayedHealthDelayTween == null || !_delayedHealthDelayTween.IsActive())
                {
                    _delayedHealthDelayTween = DOVirtual.DelayedCall(delayedHealthDelay, () =>
                    {
                        _delayedHealthDelayTween = null;
                        UpdateDelayedHealth();
                    });
                }
            }
            else
            {
                _delayedHealthDelayTween?.Kill();
                _delayedHealthDelayTween = null;

                _delayedHealthTween?.Kill();
                _delayedHealthTween = null;

                delayedHealthSlider.value = currentHealth;
            }
        }

        private void UpdateDelayedHealth()
        {
            _delayedHealthTween?.Kill();

            _delayedHealthTween = delayedHealthSlider
                .DOValue(_delayedTargetHealth, delayedHealthDuration)
                .OnComplete(() =>
                {
                    if (!Mathf.Approximately(delayedHealthSlider.value, _delayedTargetHealth))
                        UpdateDelayedHealth();
                });
        }

        public void ShowHealthBar()
        {
            gameObject.SetActive(true);

            _isDead = false;
            _isIntroFilling = true;
            _lastHealth = boss.Health.CurrentHealth;

            canvasGroup.alpha = 1f;

            healthSlider.value = 0f;
            delayedHealthSlider.value = 0f;

            _healthTween?.Kill();
            _delayedHealthTween?.Kill();
            _delayedHealthDelayTween?.Kill();

            float maxHealth = boss.EnemyData.Health;

            _healthTween = healthSlider.DOValue(maxHealth, introFillDuration)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    _isIntroFilling = false;

                    float currentHealth = boss.Health.CurrentHealth;

                    if (!Mathf.Approximately(currentHealth, maxHealth))
                    {
                        _lastHealth = currentHealth;

                        healthSlider.DOValue(currentHealth, 0.05f);
                        delayedHealthSlider.DOValue(currentHealth, 0.05f);
                    }
                });

            _delayedHealthTween = delayedHealthSlider
                .DOValue(maxHealth, introFillDuration)
                .SetEase(Ease.OutQuad);
        }
    }
}