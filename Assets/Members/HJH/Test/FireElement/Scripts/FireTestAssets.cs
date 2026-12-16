using UnityEngine;

namespace Assets.Members.HJH.TEST.FireElement
{
    public static class FireTestAssets
    {
        public const string FireballPath = "Assets/Members/HJH/05.Data/Skill/Element/Fire/Fire_Fireball.asset";
        public const string FlameThrowerPath = "Assets/Members/HJH/05.Data/Skill/Element/Fire/Fire_FlameThrower.asset";
        public const string AuraPath = "Assets/Members/HJH/08.Effects/Element/Kit/Fire/FX_Fire_Aura.prefab";
        public const string RingPath = "Assets/Members/HJH/08.Effects/Element/Kit/Fire/FX_Fire_Ring.prefab";
        public const string ImpactPath = "Assets/Members/HJH/08.Effects/Element/Kit/Fire/FX_Fire_Impact.prefab";
        public const string ExplosionPath = "Assets/Members/HJH/08.Effects/Element/Fire/FX_Fire_Explosion.prefab";
        public const string TreePath = "Assets/Members/HJH/05.Data/Enchant/EnchantTree_Element.asset";
        public const string DummyPath = "Assets/Members/HJH/05.Data/Training/TrainingDummy.prefab";

        public static T Load<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
#else
            return null;
#endif
        }
    }
}
