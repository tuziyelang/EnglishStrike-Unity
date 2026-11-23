using System;
using UnityEngine;

namespace EnglishStrike
{
    public sealed class Health : MonoBehaviour
    {
        public float maximum = 100;
        public float Current { get; private set; }
        public bool Dead => Current <= 0;
        public event Action<float> Damaged;
        public event Action Died;
        void Awake() => Current = maximum;
        public void Restore(float value) => Current = Mathf.Clamp(value, 0, maximum);
        public bool Hit(float amount)
        {
            if (Dead || amount <= 0) return false;
            Current = Mathf.Max(0, Current - amount);
            Damaged?.Invoke(amount);
            if (Dead) Died?.Invoke();
            return true;
        }
    }
}
