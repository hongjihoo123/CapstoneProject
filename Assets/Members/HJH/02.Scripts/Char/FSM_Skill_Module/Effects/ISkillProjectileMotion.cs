using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Effects
{
    public enum SkillProjectileStep
    {
        Move,
        Release,
        Finish,
    }

    public interface ISkillProjectileMotion
    {
        SkillProjectileStep Step(float deltaTime, Vector3 position, out Vector3 next, out Vector3 direction);
    }
}
