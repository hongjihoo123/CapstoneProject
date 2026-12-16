using Members.KYR._01.Scripts.Enchant.So;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    public sealed class SkillNodeKit : ScriptableObject
    {
        public const string ResourcePath = "HJH/SkillNodeKit";

        public TextAsset treeJson;
        public EnchantTree knightTree;
        public EnchantTree elementTree;
        public GameObject[] impactFx;
        public GameObject[] effects;
        public Mesh blade;
        public Material bladeMaterial;

        private static SkillNodeKit _cached;

        public static SkillNodeKit Instance
        {
            get
            {
                if (_cached == null)
                    _cached = Resources.Load<SkillNodeKit>(ResourcePath);
                return _cached;
            }
        }

        public GameObject Effect(string prefabName)
        {
            foreach (GameObject effect in effects)
                if (effect != null && effect.name == prefabName)
                    return effect;
            return null;
        }
    }
}
