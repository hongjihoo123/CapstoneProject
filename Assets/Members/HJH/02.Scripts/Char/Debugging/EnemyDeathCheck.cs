using System.Collections;
using System.Collections.Generic;
using Members.JJH._02_Scripts.Agents.Enemies;
using Members.KYR._01.Scripts.Player;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Character
{
    public sealed class EnemyDeathCheck : MonoBehaviour
    {
        public const string SessionKey = "HJH.EnemyDeathCheck";
        private const string Folder = "Assets/Members/JJH/03_Datas/02_Prefabs/Enemies/";
        private static readonly string[] Prefabs = { "Carnivorous_Plant_Enemy", "Slime_Enemy", "Mandrake_Enemy" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoSpawn()
        {
#if UNITY_EDITOR
            if (!UnityEditor.SessionState.GetBool(SessionKey, false))
                return;
            var go = new GameObject("EnemyDeathCheck");
            DontDestroyOnLoad(go);
            var check = go.AddComponent<EnemyDeathCheck>();
            check.StartCoroutine(check.Run());
#endif
        }

        private IEnumerator Run()
        {
#if UNITY_EDITOR
            PlayerAgent player = null;
            while (player == null)
            {
                player = FindFirstObjectByType<PlayerAgent>();
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1.5f);

            var died = new HashSet<AbstractEnemy>();
            System.Action<AbstractEnemy> onDied = e => died.Add(e);
            AbstractEnemy.AnyDied += onDied;

            var spawned = new List<AbstractEnemy>();
            for (int i = 0; i < Prefabs.Length; i++)
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Folder + Prefabs[i] + ".prefab");
                Vector3 at = player.transform.position + Quaternion.Euler(0f, 120f * i, 0f) * Vector3.forward * 6f;
                spawned.Add(Instantiate(prefab, at, Quaternion.identity).GetComponent<AbstractEnemy>());
            }
            yield return new WaitForSecondsRealtime(1.5f);

            foreach (AbstractEnemy enemy in spawned)
                if (enemy != null)
                    enemy.TakeDamage(99999f, null);
            yield return new WaitForSecondsRealtime(4f);

            AbstractEnemy.AnyDied -= onDied;
            for (int i = 0; i < spawned.Count; i++)
                Debug.Log($"[EnemyDeathCheck] {Prefabs[i]}: 사라짐={spawned[i] == null}, 죽음알림={died.Contains(spawned[i])}");
            Debug.Log("[EnemyDeathCheck] DONE");
#else
            yield break;
#endif
        }
    }
}
