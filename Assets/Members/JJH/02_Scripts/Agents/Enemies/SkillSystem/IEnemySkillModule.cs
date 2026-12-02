using Assets.Members.HJH._02.Scripts.Char.Visual;
using Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills;
using System;
using UnityEngine;
using static Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.EnemySkillSO;

namespace Members.JJH._02_Scripts.Agents.Enemies.SkillSystem
{
    public interface IEnemySkillModule
    {
        float LastSkillEndTime { get; }

        AttackAreaVisualizer AreaVisualizer { get; }
        LayerMask TargetLayer { get; }
        AbstractEnemy enemy { get; }

        bool HasSkill();
        IEnemySkill GetTransitionSkill();
        bool UseSkill(Type skillType);
        void CancelAllSkills();
        bool IsSkillUsing();
        bool HasAvailableSkill(float distance);
        bool HasSkillInRange(float distance);
        EnemySkillSetting GetSkillSetting(EnemySkillSO skillData);
    }
}