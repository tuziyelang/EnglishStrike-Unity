using System;

namespace EnglishStrike
{
    // Pure gameplay model: one shot consumes one round; reload conserves total ammo.
    public sealed class AmmoState
    {
        public int Capacity { get; }
        public int Magazine { get; private set; }
        public int Reserve { get; private set; }
        public bool Reloading { get; private set; }
        public AmmoState(int capacity, int magazine, int reserve)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
            Magazine = Math.Min(capacity, Math.Max(0, magazine));
            Reserve = Math.Max(0, reserve);
        }
        public bool Fire()
        {
            if (Reloading || Magazine <= 0) return false;
            Magazine--;
            return true;
        }
        public bool BeginReload()
        {
            if (Reloading || Magazine == Capacity || Reserve == 0) return false;
            Reloading = true;
            return true;
        }
        public int CompleteReload()
        {
            if (!Reloading) return 0;
            int transfer = Math.Min(Capacity - Magazine, Reserve);
            Magazine += transfer;
            Reserve -= transfer;
            Reloading = false;
            return transfer;
        }
        public void CancelReload() => Reloading = false;
        public void AddReserve(int amount) => Reserve += Math.Max(0, Math.Min(amount, 9999 - Reserve));
    }
}
