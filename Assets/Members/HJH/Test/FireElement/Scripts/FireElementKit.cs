using Members.KYR._01.Scripts.Enchant.So;
using UnityEngine;

namespace Assets.Members.HJH.TEST.FireElement
{
    [CreateAssetMenu(menuName = "HJH/Fire Element Kit", fileName = "FireElementKit")]
    public sealed class FireElementKit : ScriptableObject
    {
        public const string ResourcePath = "HJH/FireElementKit";

        public EnchantTree tree;
        public GameObject aura;
        public GameObject stackPop;
        public GameObject crack;
        public GameObject reflux;
        public GameObject sparkBody;
        public GameObject zone;

        private static FireElementKit _cached;

        public static FireElementKit Instance
        {
            get
            {
                if (_cached == null)
                    _cached = Resources.Load<FireElementKit>(ResourcePath);
                return _cached;
            }
        }

        public GameObject Find(string prefabName) => prefabName switch
        {
            "FX_FireAura" => aura,
            "FX_FireStackPop" => stackPop,
            "FX_FireCrack" => crack,
            "FX_FireReflux" => reflux,
            "FX_FireSparkBody" => sparkBody,
            "FX_FireZone" => zone,
            _ => null,
        };
    }
}
