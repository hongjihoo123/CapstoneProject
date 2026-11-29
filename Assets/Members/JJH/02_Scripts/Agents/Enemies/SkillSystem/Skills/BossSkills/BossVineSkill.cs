using Assets.Members.HJH._02.Scripts.Char.Audio;
using Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills.DamageProjectiles;
using RobotWeapons;
using System.Collections;
using UnityEngine;

namespace Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills.BossSkills
{
    public class BossVineSkill : AbstractBossSkill
    {
        [Header("Vine Settings")]
        [SerializeField] private BossDamageProjectile vinePrefab;
        [SerializeField] private Transform projectileSpawnPoint;
        [field: SerializeField] public SoundCue sound { get; private set; }

        [Header("Phase 1")]
        [SerializeField] private int phase1SwingCount = 1;
        [SerializeField] private float phase1SwingInterval = 0.4f;
        [SerializeField] private float phase1Angle = 120f;

        [Header("Phase 2")]
        [SerializeField] private int phase2SwingCount = 2;
        [SerializeField] private float phase2SwingInterval = 0.4f;
        [SerializeField] private float phase2Angle = 120f;
        [SerializeField] private int projectileCount = 5;
        [SerializeField] private float projectileSpeed = 7f;
        [SerializeField] private float projectileSpread = 100f;

        protected override IEnumerator Execute()
        {
            if (IsTransition)
                yield break;

            int swingCount = IsPhase2 ? phase2SwingCount : phase1SwingCount;
            float swingInterval = IsPhase2 ? phase2SwingInterval : phase1SwingInterval;
            float angle = IsPhase2 ? phase2Angle : phase1Angle;

            Vector3 center = _enemy.transform.position;
            Quaternion rotation = _enemy.transform.rotation;

            _skillModule.AreaVisualizer.Show(
                AttackArea.Cone(AttackAreaKind.EnemyWarning,
                    center, rotation, SkillSetting.Range, angle, SkillSetting.PrepareTime),
                _enemy.transform,
                true);

            yield return PlayAnimationAndWait(SkillSetting.PrepareAnimParam, timeout: SkillSetting.PrepareTime);

            _skillModule.AreaVisualizer.Hide(AttackAreaKind.EnemyWarning);

            yield return PlayAnimationAndWait(SkillSetting.AttackAnimParam,
                () => ExecuteVineAttacks(swingCount, swingInterval, angle));
        }

        private IEnumerator ExecuteVineAttacks(int swingCount, float swingInterval, float angle)
        {
            for (int i = 0; i < swingCount; i++)
            {
                if (i > 0)
                    yield return new WaitForSeconds(swingInterval);

                Vector3 center = _enemy.transform.position;
                Quaternion rotation = _enemy.transform.rotation;

                DamageInCone(center, rotation, SkillSetting.Range, angle);
                SoundManager.Play(sound, center);

                if (IsPhase2)
                    FireVines();
            }
        }

        private void FireVines()
        {
            if (vinePrefab == null || projectileCount <= 0)
                return;

            Vector3 origin = projectileSpawnPoint != null
                ? projectileSpawnPoint.position
                : _enemy.transform.position + Vector3.up;

            for (int i = 0; i < projectileCount; i++)
            {
                float angle = projectileCount == 1 ? 0f :
                    Mathf.Lerp(-projectileSpread * 0.5f, projectileSpread * 0.5f,
                        i / (float)(projectileCount - 1));

                Vector3 direction = _enemy.transform.rotation *
                    Quaternion.Euler(0f, angle, 0f) * Vector3.forward;

                BossDamageProjectile projectile = Instantiate(vinePrefab, origin, Quaternion.identity);
                projectile.Initialize(direction, projectileSpeed, SkillSetting.Damage, _enemy.gameObject);
            }
        }
    }
}