using Members.KYR._01.Scripts.Modules;
using Members.KYR._01.Scripts.Player;

namespace Members.KYR._01.Scripts.Relic
{
    public sealed class RelicContext
    {
        public PlayerAgent Player { get; }
        public PlayerStatsModule Stats { get; }
        public RelicInventory Inventory { get; }

        public RelicContext(PlayerAgent player, PlayerStatsModule stats, RelicInventory inventory)
        {
            Player = player;
            Stats = stats;
            Inventory = inventory;
        }
    }
}
