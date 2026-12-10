using UnityEngine;

namespace Members.JJH._02_Scripts.Map
{
    public class ShrineRandomSpawner : MonoBehaviour
    {
        [Header("Shrine Prefab")]
        [SerializeField] private GameObject skillShrinePrefab;
        [SerializeField] private GameObject healShrinePrefab;

        [Header("Spawn Positions")]
        [SerializeField] private Transform[] spawnPoints;

        [Header("Spawn Rate")]
        [SerializeField, Range(0f, 1f)] private float spawnChance = 0.5f;

        private void Start()
        {
            if (Random.value >= spawnChance)
                return;

            GameObject shrinePrefab = ChooseShrinePrefab();
            Transform spawnPoint = ChooseSpawnPoint();

            if (shrinePrefab == null || spawnPoint == null)
            {
                Debug.LogWarning($"[ShrineRandomSpawner] 석상 프리팹 또는 스폰 위치가 설정되지 않았습니다.", this);
                return;
            }

            Instantiate(shrinePrefab, spawnPoint.position, spawnPoint.rotation);
        }

        private Transform ChooseSpawnPoint()
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
                return null;

            int validCount = 0;
            foreach (Transform point in spawnPoints)
            {
                if (point != null)
                    validCount++;
            }

            if (validCount == 0)
                return null;

            int choice = Random.Range(0, validCount);
            foreach (Transform point in spawnPoints)
            {
                if (point == null)
                    continue;
                if (choice-- == 0)
                    return point;
            }

            return null;
        }

        private GameObject ChooseShrinePrefab()
        {
            if (skillShrinePrefab == null)
                return healShrinePrefab;
            if (healShrinePrefab == null)
                return skillShrinePrefab;

            return Random.value < 0.5f ? skillShrinePrefab : healShrinePrefab;
        }

    }
}
