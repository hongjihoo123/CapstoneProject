using System;
using System.Collections.Generic;
using Members.KYR._01.Scripts.Currency;

namespace Members.KYR._01.Scripts.Save
{
    // 영구 재화(MetaSoul)를 SaveSystem 에 저장/복원한다. 런 골드는 런마다 초기화되므로 저장하지 않는다.
    // GameBootstrap 이 CurrencyService 를 만들 때 Bind 를 부른다.
    public static class CurrencySave
    {
        public const string Key = "currency";

        // 저장할 재화 종류. 영구 재화가 늘면 여기에 추가.
        private static readonly CurrencyType[] Persistent = { CurrencyType.MetaSoul };

        [Serializable]
        private sealed class Data
        {
            public List<Amount> amounts = new List<Amount>();
        }

        [Serializable]
        private sealed class Amount
        {
            public string type;   // enum 이름으로 저장: enum 순서가 바뀌어도 안전
            public int value;
        }

        private static CurrencyService _bound;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _bound = null;

        public static void Bind(CurrencyService currency)
        {
            if (currency == null || _bound == currency)
                return;

            if (_bound != null)
                _bound.OnChanged -= HandleChanged;
            _bound = currency;

            Restore(currency);
            currency.OnChanged += HandleChanged;
        }

        private static void Restore(CurrencyService currency)
        {
            Data data = SaveSystem.Get(Key, new Data());
            if (data?.amounts == null)
                return;

            foreach (Amount amount in data.amounts)
            {
                if (amount == null || !Enum.TryParse(amount.type, out CurrencyType type) || !IsPersistent(type))
                    continue;

                int diff = amount.value - currency.Get(type);
                if (diff > 0)
                    currency.Add(type, diff);
                else if (diff < 0)
                    currency.TrySpend(type, -diff);
            }
        }

        // 영구 재화는 자주 바뀌지 않으므로 바뀔 때마다 바로 파일에 쓴다.
        private static void HandleChanged(CurrencyType type, int value)
        {
            if (!IsPersistent(type) || _bound == null)
                return;

            var data = new Data();
            foreach (CurrencyType persistent in Persistent)
                data.amounts.Add(new Amount { type = persistent.ToString(), value = _bound.Get(persistent) });

            SaveSystem.Set(Key, data);
            SaveSystem.Save();
        }

        private static bool IsPersistent(CurrencyType type) => Array.IndexOf(Persistent, type) >= 0;
    }
}
