using UnityEngine;

namespace TheLightHouse
{
    public sealed class PlayerStamina : MonoBehaviour
    {
        PlayerMovementSettings settings;
        [SerializeField] Vector2 storyRates = new(.7f,1.25f);
        [SerializeField] Vector2 nightmareRates = new(1.35f,.8f);
        float exhaustedUntil;
        float exertionUntil;
        public void Spend(float amount,float recovery)
        {
            exertionUntil=Time.time+Mathf.Max(Time.deltaTime*2f,.05f);
            Current=Mathf.Max(0f,Current-amount);
            if(Current<=0)exhaustedUntil=Time.time+recovery;
            Publish();
        }
        public float Current { get; private set; }
        public float Normalized => settings ? Current / settings.staminaCapacity : 1f;
        public bool CanSprint => settings && Current > 0f && Time.time >= exhaustedUntil;
        public void Initialize(PlayerMovementSettings value)
        {
            settings = value;
            Current = settings.staminaCapacity;
            Publish();
        }
        internal float RemainingLock => Mathf.Max(0, exhaustedUntil - Time.time);
        internal void Restore(float fraction, float remaining)
        {
            if (!settings) return;
            Current = settings.staminaCapacity * Mathf.Clamp01(fraction);
            exhaustedUntil = Time.time + remaining;
            exertionUntil = 0;
            Publish();
        }

        public void Tick(bool sprinting, float deltaTime)
        {
            float previous = Current;
            var difficulty = GameSettingsManager.Instance?.CurrentOptions?.difficulty ?? 1;
            Vector2 rates = difficulty switch { 0=>storyRates, 2=>nightmareRates, _=>Vector2.one };
            Current = Mathf.Clamp(Current + (sprinting ? -settings.sprintDrain*rates.x : Time.time<exertionUntil ? 0f : settings.staminaRegeneration*rates.y) * deltaTime,
                0f, settings.staminaCapacity);
            if (Current <= 0f && previous > 0f) exhaustedUntil = Time.time + settings.exhaustionLockout;
            if (!Mathf.Approximately(previous, Current)) Publish();
        }
        public bool TryJump()
        {
            if (!CanSprint || Current < settings.jumpCost) return false;
            Current -= settings.jumpCost;
            if (Current <= 0f) exhaustedUntil = Time.time + settings.exhaustionLockout;
            Publish();
            return true;
        }
        void Publish() => GameEvents.RaiseStaminaChanged(new(Current, settings.staminaCapacity, Time.time < exhaustedUntil));
    }
}
