using Members.JJH._02_Scripts.Agents.Enemies.SkillSystem;
using Members.JJH._02_Scripts.Systems.AnimatorSystem;
using System.Collections.Generic;
using UnityEngine;

namespace Members.JJH._02_Scripts.Agents.Enemies
{
    [CreateAssetMenu(fileName = "Enemy Data", menuName = "SO/Enemy/Enemy Data", order = 0)]
    public class EnemyDataSO : ScriptableObject
    {
        [Header("Information")]
        [field: SerializeField] public string EnemyName { get; private set; }
        [field: SerializeField] public float Health { get; private set; }
        [field: SerializeField] public int Gold { get; private set; }
        [field: SerializeField] public int Soul { get; private set; }

        [Header("NavMesh")]
        [field: SerializeField] public float Speed { get; private set; }
        [field: SerializeField] public float Acceleration { get; private set; }

        [Header("Combat")]
        [field: SerializeField] public bool CanNormalAttack { get; private set; }
        [field: SerializeField] public float AttackSight { get; private set; }
        [field: SerializeField] public float DetectRange { get; private set; }
        [field: SerializeField] public float AttackRange { get; private set; }
        [field: SerializeField] public float AttackCooltime { get; private set; }
        [field: SerializeField] public float AttackDamage { get; private set; } = 10f;
        [field: SerializeField] public List<EnemySkillSO> EnemySkills { get; private set; }
        [field: SerializeField] public AnimParamSO NormalAttackParam;
    }
}