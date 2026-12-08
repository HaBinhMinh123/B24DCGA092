using System;

namespace MineDemo.Progression
{
    public static class EarlyGameRules
    {
        public const int MerchantFirstDay = 3, MerchantInterval = 3;
        public const int BearLevel = 10, BearWeaponTier = 4;
        public static bool IsMerchantDay(int day) => day >= MerchantFirstDay && (day - MerchantFirstDay) % MerchantInterval == 0;
        public static int NextMerchantDay(int day)
        {
            int start = Math.Max(day, MerchantFirstDay);
            return start + (MerchantInterval - (start - MerchantFirstDay) % MerchantInterval) % MerchantInterval;
        }
        public static bool CanHuntBear(int level, int bow, int sword, int knife, bool ownsSet, bool broken) =>
            level >= BearLevel && bow >= BearWeaponTier && sword >= BearWeaponTier && knife >= BearWeaponTier && ownsSet && !broken;
        public static float TierDamageFactor(int weaponTier, int creatureTier) =>
            creatureTier <= weaponTier ? 1f : Math.Max(.15f, 1f - .25f * (creatureTier - weaponTier));
        public static bool MerchantCanSell(int day, int level, int requiredDay, int requiredLevel) =>
            IsMerchantDay(day) && day >= requiredDay && level >= requiredLevel;
        public static int XpToNext(int level) => 100 + (Math.Max(1, level) - 1) * 50;
        public static int TotalXpForLevel(int level)
        {
            int n = Math.Max(0, level - 1);
            return n * 100 + 25 * n * (n - 1);
        }
        public static int RequiredUpgradeLevel(int tier) => tier <= 2 ? 1 : tier == 3 ? 5 : tier == 4 ? 8 : 11;
    }
}
