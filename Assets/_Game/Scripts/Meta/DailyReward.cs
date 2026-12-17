using System;
using JamOut.Services;

namespace JamOut.Meta
{
    public sealed class DailyReward
    {
        private static readonly int[] StreakRewards = { 25, 35, 50, 65, 80, 100, 250 }; // Day 7 big coin chest (G10)

        private readonly SaveManager _save;
        private readonly CoinsManager _coins;

        public DailyReward(SaveManager save, CoinsManager coins)
        {
            _save = save;
            _coins = coins;
        }

        public int CurrentStreakDay => _save.Data.dailyStreak % StreakRewards.Length;

        public int NextRewardAmount => StreakRewards[CurrentStreakDay];

        public bool CanClaimToday()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            return !string.Equals(_save.Data.lastDailyClaimDate, today, StringComparison.Ordinal);
        }

        public int TryClaim()
        {
            if (!CanClaimToday()) return 0;

            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (!string.IsNullOrEmpty(_save.Data.lastDailyClaimDate) &&
                DateTime.TryParse(_save.Data.lastDailyClaimDate, out DateTime prev))
            {
                double daysDiff = (DateTime.UtcNow.Date - prev.Date).TotalDays;
                if (daysDiff > 1.5)
                {
                    _save.Data.dailyStreak = 0;
                }
            }

            int amount = NextRewardAmount;
            _save.Data.dailyStreak = (_save.Data.dailyStreak + 1) % StreakRewards.Length;
            _save.Data.lastDailyClaimDate = today;
            _save.Save();

            _coins.AddCoins(amount);
            return amount;
        }
    }
}
