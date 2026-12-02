using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    public static class UpgradeHint
    {
        private const string PendingKey = "HJH.UpgradeHint.Pending";
        private const string SeenKey = "HJH.UpgradeHint.Seen";

        public static bool Pending => PlayerPrefs.GetInt(PendingKey, 0) == 1 && PlayerPrefs.GetInt(SeenKey, 0) == 0;

        public static void Request()
        {
            if (PlayerPrefs.GetInt(PendingKey, 0) == 1)
                return;
            PlayerPrefs.SetInt(PendingKey, 1);
            PlayerPrefs.Save();
        }

        public static void MarkSeen()
        {
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.DeleteKey(SeenKey);
        }
    }
}
