using System;
using UnityEngine;

namespace HJH.Fx
{
    [CreateAssetMenu(menuName = "HJH/Fx/Boss Fx Set")]
    public sealed class BossFxSet : ScriptableObject
    {
        [Serializable]
        public struct Cue
        {
            [Tooltip("인트로 타임라인 시간 (초)")] public float time;
            public GameObject prefab;
            [Tooltip("보스 위치 기준")] public Vector3 offset;
            public float scale;
            [Tooltip("보스 둘레에 몇 개 흩뿌릴지 (0 = 그 자리 1개)")] public int ringCount;
            public float ringRadius;
            [Min(0f)] public float shake;
        }

        [Header("보스 피격 (하나씩 번갈아)")]
        public GameObject[] hits;
        public GameObject criticalHit;
        [Min(0.02f)] public float hitInterval = 0.07f;

        [Header("전투")]
        public GameObject breakBurst;
        public GameObject rageBurst;
        public GameObject rageAura;
        public GameObject rootEruption;

        [Header("처치")]
        public GameObject[] deathPops;
        public GameObject deathFinale;

        [Header("등장 타임라인")]
        public GameObject awakenAura;
        [Tooltip("이 시간(초)에 등장 기운을 멈춤")] public float awakenStop = 8f;
        public Cue[] intro;

        public static GameObject Spawn(GameObject prefab, Vector3 position, float scale = 1f, float life = 6f, Quaternion? rotation = null)
        {
            if (prefab == null)
                return null;

            GameObject instance = Instantiate(prefab, position, rotation ?? prefab.transform.rotation);
            instance.transform.localScale *= scale;
            if (life > 0f)
                Destroy(instance, life);
            return instance;
        }

        public static void StopAndDestroy(GameObject instance, float after = 3f)
        {
            if (instance == null)
                return;

            foreach (ParticleSystem system in instance.GetComponentsInChildren<ParticleSystem>())
                system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(instance, after);
        }

        public static GameObject Pick(GameObject[] pool) =>
            pool == null || pool.Length == 0 ? null : pool[UnityEngine.Random.Range(0, pool.Length)];
    }
}
