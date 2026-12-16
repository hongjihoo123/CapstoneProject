using System;
using System.Collections.Generic;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    [Serializable]
    public class TreeNode
    {
        public string id;
        public string name;
        public string fx;
        public string kind;
        public int max = 1;
        public int cost;
        public string tag;
        public string[] keys;
        public float[] values;
        public string tab;
        public string tabName;
        public string branch;
        public string branchName;
        public string slot;
        public string group;
    }

    [Serializable]
    public class TreeRoute
    {
        public string id;
        public string name;
        public string fun;
        public string check;
        public string[] els;
        public string[] ids;
        public int[] ranks;
    }

    [Serializable]
    public class TreeData
    {
        public List<TreeNode> nodes;
        public List<TreeRoute> routes;
        public string[] cores;
    }

    public static class El
    {
        public const int Fire = 0, Water = 1, Wind = 2, Earth = 3, Bolt = 4, Count = 5;
        public static readonly string[] Ids = { "fire", "water", "wind", "earth", "bolt" };
        public static readonly string[] Names = { "불", "물", "바람", "바위", "번개" };
        public static readonly UnityEngine.Color[] Colors =
        {
            new(1f, 0.52f, 0.2f), new(0.35f, 0.7f, 1f), new(0.5f, 0.92f, 0.8f), new(0.85f, 0.66f, 0.4f), new(0.75f, 0.65f, 1f)
        };
    }
}
