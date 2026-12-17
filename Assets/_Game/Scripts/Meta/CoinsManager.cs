using System;
using JamOut.Services;

namespace JamOut.Meta
{
    public sealed class CoinsManager
    {
        private readonly SaveManager _save;

        public event Action<int> OnCoinsChanged;

        public int Balance => _save.Data.coins;

        public CoinsManager(SaveManager save)
        {
            _save = save;
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            _save.Data.coins += amount;
            _save.Save();
            OnCoinsChanged?.Invoke(_save.Data.coins);
        }

        public bool TrySpendCoins(int amount)
        {
            if (amount <= 0) return true;
            if (_save.Data.coins < amount) return false;
            _save.Data.coins -= amount;
            _save.Save();
            OnCoinsChanged?.Invoke(_save.Data.coins);
            return true;
        }
    }
}
