using System;
using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.ElementSkill
{
    internal static class ProjectileBlock
    {
        public static void Sweep(ElementSkillCast cast, Func<Vector3, bool> inside, FxSlot blockFx)
        {
            IReadOnlyList<IBlockableProjectile> active = BlockableProjectiles.Active;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                IBlockableProjectile projectile = active[i];
                if (projectile.Source == cast.Context.Transform || !inside(projectile.Position))
                    continue;

                Vector3 point = projectile.Position;
                Vector3 back = -projectile.Heading;
                projectile.Block();
                if (blockFx != null)
                    cast.Play(blockFx, point, back);
                Fx.Hit(point, back, cast.Color, false);
            }
        }
    }
}
