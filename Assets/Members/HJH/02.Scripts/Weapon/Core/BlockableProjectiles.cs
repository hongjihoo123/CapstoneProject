using System.Collections.Generic;
using UnityEngine;

namespace RobotWeapons
{
    public interface IBlockableProjectile
    {
        Vector3 Position { get; }
        Vector3 Heading { get; }
        Transform Source { get; }
        void Block();
    }

    public static class BlockableProjectiles
    {
        private static readonly List<IBlockableProjectile> ActiveList = new();

        public static IReadOnlyList<IBlockableProjectile> Active => ActiveList;

        public static void Add(IBlockableProjectile projectile) => ActiveList.Add(projectile);

        public static void Remove(IBlockableProjectile projectile) => ActiveList.Remove(projectile);
    }
}
