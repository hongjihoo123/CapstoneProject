using Members.KYR._01.Scripts.Save;
using UnityEngine;

namespace Members.KYR._01.Scripts.Currency
{
    public class GameBootstrap : MonoBehaviour
    {
        public static CurrencyService Currency { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (Currency != null)
                return;

            var go = new GameObject(nameof(GameBootstrap));
            go.AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            if (Currency != null)
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);
            Currency = new CurrencyService();
            CurrencySave.Bind(Currency);   // 영구 재화(MetaSoul)를 save.json 에서 복원하고, 바뀌면 저장
        }
    }
}
