using System;
using UnityEngine;

namespace Members.KYR._01.Scripts.Currency
{
    // 런에서 얻은 영구 재화는 여기 모았다가, 죽거나 보스를 깼을 때만 지갑에 넣는다.
    public static class RunSoul
    {
        private static bool _settled;

        public static int Pending { get; private set; }

        public static void Add(int amount)
        {
            if (amount <= 0)
                return;

            if (_settled)
                GameBootstrap.Currency?.Add(CurrencyType.MetaSoul, amount);
            else
                Pending = (int)Math.Min((long)Pending + amount, int.MaxValue);
        }

        public static void Settle()
        {
            if (_settled || GameBootstrap.Currency == null)
                return;

            _settled = true;
            GameBootstrap.Currency.Add(CurrencyType.MetaSoul, Pending);
            Pending = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            _settled = false;
            Pending = 0;
        }
    }
}
