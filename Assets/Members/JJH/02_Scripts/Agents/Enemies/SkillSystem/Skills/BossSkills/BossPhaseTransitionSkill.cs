using Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills.DamageProjectiles;
using Members.JJH._02_Scripts.Systems.ObjectPoolSystem.Runtime;
using RobotWeapons;
using System.Collections;
using UnityEngine;

namespace Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills.BossSkills
{
    public class BossPhaseTransitionSkill : AbstractBossSkill, ITransitionSkill
    {
        [Header("Root Settings")]
        [SerializeField] private BossMovingRootProjectile rootPrefab;
        [SerializeField] private Transform rootSpawnPoint;
        [SerializeField] private Transform rootDirection;

        [SerializeField, Min(2)] private int rootCount = 5;
        [SerializeField] private float rootWidth = 1.5f;
        [SerializeField] private float rootSpeed = 2f;
        [SerializeField] private float rootMaxSpeed = 18f;
        [SerializeField] private float rootAcceleration = 8f;
        [SerializeField, Min(1)] private int rootRepeatCount = 3;
        [SerializeField] private float rootRepeatDelay = 1.5f;

        private PoolInitializer _poolInitializer;

        protected override IEnumerator Execute()
        {
            if (!IsTransition || Boss == null)
                yield break;

            Vector3 forward = (rootDirection.position - rootSpawnPoint.position).normalized;
            Quaternion rotation = Quaternion.LookRotation(forward);

            Vector3 origin = _enemy.transform.position;
            int safeLane = Random.Range(0, rootCount);

            ShowWarnings(origin, rotation, safeLane);

            yield return PlayAnimationAndWait(SkillSetting.PrepareAnimParam, timeout: SkillSetting.PrepareTime);

            yield return PlayAnimationAndWait(SkillSetting.AttackAnimParam,
                () => ExecuteRootAttacks(rotation, origin, safeLane));

            Boss.CompletePhaseTransition();
        }

        private IEnumerator ExecuteRootAttacks(Quaternion rotation, Vector3 origin, int safeLane)
        {
            for (int i = 0; i < rootRepeatCount; i++)
            {
                if (i > 0)
                {
                    yield return new WaitForSeconds(rootRepeatDelay);

                    origin = _enemy.transform.position;
                    safeLane = Random.Range(0, rootCount);

                    ShowWarnings(origin, rotation, safeLane);

                    yield return new WaitForSeconds(SkillSetting.PrepareTime);
                }

                FireRoots(origin, rotation, safeLane);
            }
        }

        private void ShowWarnings(Vector3 origin, Quaternion rotation, int safeLane)
        {
            float range = SkillSetting.Range;
            float laneWidth = rootWidth;

            Vector3 right = rotation * Vector3.right;
            Vector3 forward = rotation * Vector3.forward;

            for (int i = 0; i < rootCount; i++)
            {
                if (i == safeLane)
                    continue;

                float offset = (i - (rootCount - 1) * 0.5f) * laneWidth;
                Vector3 center = rootSpawnPoint.position + right * offset + forward * (range * 0.5f);

                _skillModule.AreaVisualizer.Show(AttackArea.Box(AttackAreaKind.EnemyWarning,
                    center, rotation, new Vector3(laneWidth, 0f, range), SkillSetting.PrepareTime));
            }
        }

        private void FireRoots(Vector3 origin, Quaternion rotation, int safeLane)
        {
            if (rootPrefab == null || rootSpawnPoint == null)
                return;

            Vector3 right = rotation * Vector3.right;
            Vector3 forward = rotation * Vector3.forward;

            for (int i = 0; i < rootCount; i++)
            {
                if (i == safeLane)
                    continue;

                float offset = (i - (rootCount - 1) * 0.5f) * rootWidth;
                Vector3 position = rootSpawnPoint.position + right * offset;

                if (_poolInitializer == null)
                    _poolInitializer = FindFirstObjectByType<PoolInitializer>();

                BossMovingRootProjectile root = _poolInitializer.Pop<BossMovingRootProjectile>(rootPrefab.PoolItem);
                root.transform.SetPositionAndRotation(position, rotation);
                root.Initialize(forward, rootSpeed, rootMaxSpeed, rootAcceleration,
                    SkillSetting.Damage, _enemy.gameObject);
            }
        }

        protected override void OnCancelled()
        {
            _skillModule.AreaVisualizer.Hide(AttackAreaKind.EnemyWarning);
        }
    }
}