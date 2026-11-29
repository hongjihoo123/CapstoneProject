using Members.JJH._02_Scripts.Systems.AnimatorSystem;
using RobotWeapons;
using System;
using System.Collections;
using UnityEngine;
using static Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.EnemySkillSO;

namespace Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills
{
    public abstract class AbstractEnemySkill : MonoBehaviour, IEnemySkill
    {
        [field: SerializeField] public EnemySkillSO SkillSO { get; private set; }
        protected EnemySkillSetting SkillSetting
        {
            get
            {
                if (SkillSO is NormalEnemySkillSO normal)
                    return normal.SkillSetting;

                if (SkillSO is BossEnemySkillSO boss &&
                    _enemy is BossEnemy bossEnemy)
                    return bossEnemy.Phase == BossPhase.Phase2
                                                            ? boss.Phase2SkillSetting
                                                            : boss.Phase1SkillSetting;

                return default;
            }
        }

        [Header("Warning Visual")]
        [SerializeField, Min(0.01f)] private float warningTickInterval = 0.05f;

        public bool IsUsing { get; protected set; }

        protected AbstractEnemy _enemy;
        protected IEnemySkillModule _skillModule;
        private EnemyRenderer _enemyRenderer;

        protected virtual bool followEnemy => true;

        private Coroutine _skillCoroutine;
        private Func<IEnumerator> _onAttack;
        private Vector3 _lastEnemyPos;
        private Vector3 _followOffset;

        private int _playingVfxHash;

        private bool _isAnimationEnd;
        private bool _isAttackSequenceEnd;
        private bool _hasAttackEvent;
        private bool _hasPlayingVfx;

        public virtual void Initialize(AbstractEnemy owner, EnemySkillModule skillModule)
        {
            _enemy = owner;
            _skillModule = skillModule;
            _enemyRenderer = owner.Renderer as EnemyRenderer;
        }

        protected virtual void LateUpdate()
        {
            if (!IsUsing || !followEnemy)
                return;

            Vector3 delta = _enemy.transform.position - _lastEnemyPos;
            delta.y = 0f;
            _lastEnemyPos = _enemy.transform.position;

            if (delta.sqrMagnitude < 0.000001f)
                return;

            _followOffset += delta;
            _skillModule.AreaVisualizer.Translate(delta);
        }

        public void UseSkill()
        {
            if (IsUsing || _enemy == null || SkillSO == null)
                return;

            _skillCoroutine = StartCoroutine(RunSkill());
        }

        protected abstract IEnumerator Execute();

        public void CancelSkill()
        {
            if (!IsUsing)
                return;

            StopAllCoroutines();
            _skillCoroutine = null;
            IsUsing = false;

            StopSkillVfx();
            OnCancelled();
        }

        protected virtual void OnCancelled() { }

        private IEnumerator RunSkill()
        {
            IsUsing = true;
            _followOffset = Vector3.zero;
            _lastEnemyPos = _enemy.transform.position;
            try
            {
                yield return Execute();
            }
            finally
            {
                IsUsing = false;
                _skillCoroutine = null;
                _hasPlayingVfx = false;
            }
        }

        protected void PlaySkillVfx(Vector3? position = null, Quaternion? rotation = null)
        {
            if (SkillSO == null || _skillModule.GetSkillSetting(SkillSO).VFXParam == null)
                return;

            _playingVfxHash = _skillModule.GetSkillSetting(SkillSO).VFXParam.HashValue;
            _hasPlayingVfx = true;

            _enemy.VFXModule.PlayVfx(_playingVfxHash,
                position ?? transform.parent.position,
                rotation ?? _enemy.transform.rotation);
        }

        private void StopSkillVfx()
        {
            if (!_hasPlayingVfx)
                return;

            _hasPlayingVfx = false;
        }

        protected virtual void OnDisable()
        {
            CancelSkill();
        }

        protected IEnumerator Tick(float duration, Action<float> onTick)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                onTick(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
        }

        #region  Play Animation

        protected IEnumerator PlayAnimationAndWait(AnimParamSO animParam, Func<IEnumerator> onAttack = null,
                                                                                                                                float timeout = -1f)
        {
            _isAnimationEnd = false;
            _isAttackSequenceEnd = onAttack == null;
            _hasAttackEvent = false;
            _onAttack = onAttack;

            _enemyRenderer.OnAnimationEndEvent += OnAnimationEnd;

            if (onAttack != null)
                _enemyRenderer.OnAttackEvent += OnAttack;

            try
            {
                _enemy.PlayAnimation(animParam, 0.1f);

                float endTime = timeout > 0f ? Time.time + timeout : float.MaxValue;

                yield return new WaitUntil(() =>
                    (_isAnimationEnd || Time.time >= endTime) && _isAttackSequenceEnd);
            }
            finally
            {
                ClearAnimationEvents();
            }
        }

        private void OnAttack()
        {
            if (_onAttack == null || _hasAttackEvent)
                return;

            _hasAttackEvent = true;
            StartCoroutine(RunAttackSequence());
        }

        private IEnumerator RunAttackSequence()
        {
            try
            {
                yield return _onAttack();
            }
            finally
            {
                _isAttackSequenceEnd = true;
            }
        }

        private void ClearAnimationEvents()
        {
            if (_enemyRenderer != null)
            {
                _enemyRenderer.OnAttackEvent -= OnAttack;
                _enemyRenderer.OnAnimationEndEvent -= OnAnimationEnd;
            }

            _onAttack = null;
            _isAnimationEnd = false;
            _isAttackSequenceEnd = false;
            _hasAttackEvent = false;
        }

        private void OnAnimationEnd()
            => _isAnimationEnd = true;

        #endregion

        #region Expand Warning

        protected IEnumerator ExpandWarning(Func<float, float, AttackArea> factory, float duration)
        {
            float life = warningTickInterval + 0.02f;
            float elapsed = 0f;
            float sinceShow = warningTickInterval;

            while (elapsed < duration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                sinceShow += dt;

                if (sinceShow >= warningTickInterval)
                {
                    sinceShow = 0f;
                    _skillModule.AreaVisualizer.Show(factory(Mathf.Clamp01(elapsed / duration), life));
                }
                yield return null;
            }
        }

        protected IEnumerator ExpandCircleWarning(Vector3 center, float maxRadius,
                                               float duration, float startRadius = 0.1f)
        {
            return ExpandWarning((t, life) => AttackArea.Circle(AttackAreaKind.EnemyWarning,
                center + _followOffset, Mathf.Lerp(startRadius, maxRadius, t), life), duration);
        }

        protected IEnumerator ExpandConeWarning(Vector3 center, Quaternion rotation, float maxRange,
                                                float angle, float duration, float startRange = 0.1f)
        {
            return ExpandWarning((t, life) => AttackArea.Cone(AttackAreaKind.EnemyWarning,
                center + _followOffset, rotation, Mathf.Lerp(startRange, maxRange, t), angle, life), duration);
        }

        #endregion

        #region Skill Gizmo (Editor)

#if UNITY_EDITOR //Gizmo

        private void OnDrawGizmosSelected()
        {
            if (SkillSO == null)
                return;

            DrawRangeGizmo();
        }

        protected virtual void DrawRangeGizmo()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.9f);
            DrawGizmoCircle(transform.position, SkillSetting.Range);
        }

        protected void DrawGizmoCircle(Vector3 center, float radius, int segments = 48)
        {
            Vector3 prev = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float rad = i * Mathf.PI * 2f / segments;
                Vector3 next = center + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * radius;
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }

        protected void DrawGizmoCone(Vector3 center, Quaternion rotation, float range, float angle, int segments = 24)
        {
            float half = angle * 0.5f;
            Vector3 prev = center + rotation * Quaternion.Euler(0f, -half, 0f) * Vector3.forward * range;

            Gizmos.DrawLine(center, prev);
            for (int i = 1; i <= segments; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)segments);
                Vector3 next = center + rotation * Quaternion.Euler(0f, a, 0f) * Vector3.forward * range;
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
            Gizmos.DrawLine(prev, center);
        }

        protected void DrawGizmoBox(Vector3 center, Quaternion rotation, Vector3 size)
        {
            Matrix4x4 old = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(center, rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, size);
            Gizmos.matrix = old;
        }

#endif

        #endregion

        #region Damage

        protected void DamageInCircle(Vector3 center, float range, bool ignoreSelf = false)
        {
            center += _followOffset;
            Collider[] hits = Physics.OverlapSphere(center, range, _skillModule.TargetLayer);
            foreach (Collider hit in hits)
            {
                if (ignoreSelf && hit.transform.IsChildOf(_enemy.transform))
                    continue;

                Vector3 dir = hit.transform.position - center;
                dir.y = 0f;
                if (dir.sqrMagnitude > range * range)
                    continue;

                ApplyDamage(hit);
            }
        }

        protected void DamageInCone(Vector3 center, Quaternion rotation, float range, float angle)
        {
            center += _followOffset;
            Vector3 forward = rotation * Vector3.forward;
            Collider[] hits = Physics.OverlapSphere(center, range, _skillModule.TargetLayer);
            foreach (Collider hit in hits)
            {
                Vector3 dir = hit.transform.position - center;
                dir.y = 0f;

                if (dir.sqrMagnitude > range * range ||
                    Vector3.Angle(forward, dir) > angle * 0.5f)
                    continue;

                ApplyDamage(hit);
            }
        }

        protected void ApplyDamage(Collider hit)
        {
            if (!hit.TryGetComponent<IDamageable>(out var damageable))
                damageable = hit.GetComponentInParent<IDamageable>();

            if (damageable == null || !damageable.IsAlive)
                return;

            damageable.TakeDamage(SkillSetting.Damage, _enemy.gameObject);
        }

        #endregion
    }
}