using System.Text;
using Members.KYR._01.Scripts.Enchant.Data;
using Members.KYR._01.Scripts.Stats;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic
{
    public static class RelicText
    {
        public const string BadHex = "FF6B6B";

        public static Color RarityColor(RelicRarity rarity) => rarity switch
        {
            RelicRarity.Rare => new Color(0.3f, 0.6f, 1f),
            RelicRarity.Epic => new Color(0.72f, 0.38f, 1f),
            RelicRarity.Legendary => new Color(1f, 0.72f, 0.2f),
            _ => new Color(0.78f, 0.8f, 0.84f)
        };

        public static string RarityName(RelicRarity rarity) => rarity switch
        {
            RelicRarity.Rare => "레어",
            RelicRarity.Epic => "에픽",
            RelicRarity.Legendary => "전설",
            _ => "일반"
        };

        public static string Hex(Color color) => ColorUtility.ToHtmlStringRGB(color);

        public static string Name(RelicSo relic) =>
            relic != null ? $"<color=#{Hex(RarityColor(relic.Rarity))}>{relic.DisplayName}</color>" : string.Empty;

        public static string Rarity(RelicSo relic) =>
            relic != null ? $"<color=#{Hex(RarityColor(relic.Rarity))}>{RarityName(relic.Rarity)}</color>" : string.Empty;

        public static string Tags(RelicSo relic, string separator = ", ")
        {
            if (relic == null)
                return string.Empty;

            var sb = new StringBuilder();
            foreach (RelicTagSo tag in relic.Tags)
            {
                if (tag == null)
                    continue;

                if (sb.Length > 0)
                    sb.Append(separator);
                sb.Append($"<color=#{Hex(tag.Color)}>{tag.DisplayName}</color>");
            }

            return sb.ToString();
        }

        public static string Stat(RelicStatBonus bonus)
        {
            if (bonus.stat == PlayerStatId.None || Mathf.Approximately(bonus.value, 0f))
                return string.Empty;

            string line = $"{EnchantText.StatLabel(bonus.stat)} {EnchantText.Value(bonus.type, bonus.value)}";
            return IsBad(bonus) ? $"<color=#{BadHex}>{line}</color>" : line;
        }

        public static string Effects(RelicSo relic, string separator = "\n")
        {
            if (relic == null)
                return string.Empty;

            var sb = new StringBuilder();
            foreach (RelicStatBonus bonus in relic.StatBonuses)
                AppendLine(sb, Stat(bonus), separator);

            foreach (RelicEffect effect in relic.Effects)
            {
                if (effect != null)
                    AppendLine(sb, effect.Description, separator);
            }

            return sb.ToString();
        }

        public static string Describe(RelicSo relic, string separator = "\n")
        {
            if (relic == null)
                return string.Empty;

            var sb = new StringBuilder();
            string tags = Tags(relic);
            AppendLine(sb, string.IsNullOrEmpty(tags) ? Rarity(relic) : $"{Rarity(relic)} · {tags}", separator);
            AppendLine(sb, relic.Description, separator);
            AppendLine(sb, Effects(relic, separator), separator);
            return sb.ToString();
        }

        public static string TagLine(RelicTagSo tag, int stacks)
        {
            if (tag == null)
                return string.Empty;

            int next = tag.NextTierStacks(stacks);
            string progress = next > 0 ? $"{stacks}/{next}" : $"{stacks} (MAX)";
            string line = $"<color=#{Hex(tag.Color)}>{tag.DisplayName}</color> {progress}";

            RelicTagSo.Tier tier = tag.GetTier(stacks);
            if (tier == null)
                return line;

            var sb = new StringBuilder(line);
            if (!string.IsNullOrEmpty(tier.description))
                sb.Append($" · {tier.description}");

            foreach (RelicStatBonus bonus in tier.bonuses)
            {
                string stat = Stat(bonus);
                if (!string.IsNullOrEmpty(stat))
                    sb.Append($" · {stat}");
            }

            return sb.ToString();
        }

        private static bool IsBad(RelicStatBonus bonus)
        {
            bool lowerIsBetter = bonus.stat == PlayerStatId.IncomingDamageTaken;
            return lowerIsBetter ? bonus.value > 0f : bonus.value < 0f;
        }

        private static void AppendLine(StringBuilder sb, string line, string separator)
        {
            if (string.IsNullOrEmpty(line))
                return;

            if (sb.Length > 0)
                sb.Append(separator);
            sb.Append(line);
        }
    }
}
