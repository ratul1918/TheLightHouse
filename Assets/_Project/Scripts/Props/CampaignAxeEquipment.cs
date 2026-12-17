using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    [DisallowMultipleComponent]
    public sealed class CampaignAxeEquipment : MonoBehaviour
    {
        public const string ItemId = "FireAxe";

        [SerializeField] Inventory inventory;
        [SerializeField] AxeCombat combat;
        [SerializeField] FirstPersonController player;
        [SerializeField] string equipBinding = "<Keyboard>/2";
        InputAction equipAction;
        Interactor interactor;
        PlayerHealthState health;
        bool handling;
        bool resumeAfterHandling;

        void Awake()
        {
            interactor = GetComponent<Interactor>();
            health = GetComponent<PlayerHealthState>();
        }

        void OnEnable()
        {
            equipAction = new InputAction("Equip Fire Axe", InputActionType.Button, equipBinding);
            equipAction.performed += Equip;
            equipAction.Enable();
        }

        void OnDisable()
        {
            if (equipAction != null)
            {
                equipAction.performed -= Equip;
                equipAction.Dispose();
                equipAction = null;
            }
            if (combat) combat.enabled = false;
            handling = resumeAfterHandling = false;
        }

        void Update()
        {
            if (!combat || !inventory) return;
            if (!inventory.Contains(ItemId) || (health && health.IsCaught))
            {
                combat.enabled = false;
                resumeAfterHandling = false;
                return;
            }
            if (resumeAfterHandling && !handling && player && !player.InteractionBlocked)
            {
                resumeAfterHandling = false;
                combat.enabled = true;
            }
        }

        internal bool BeginHandling()
        {
            if (handling) return true;
            bool wasEquipped = IsEquipped;
            if (!TryHolster()) return false;
            resumeAfterHandling |= wasEquipped;
            handling = true;
            return true;
        }

        internal void EndHandling() => handling = false;

        internal bool TryHolster()
        {
            if (combat && combat.enabled && !combat.CanHolster) return false;
            if (combat) combat.enabled = false;
            return true;
        }

        internal bool IsEquipped => combat && combat.enabled;

        void Equip(InputAction.CallbackContext _) => TryToggle(null);

        internal bool TryToggle(JournalUI journal)
        {
            if (!handling && !(interactor && interactor.OwnsAxePickupHands) &&
                combat && inventory && player && inventory.Contains(ItemId) &&
                (journal ? player.AllowsInventoryAction(journal) : !player.InteractionBlocked) && combat.CanHolster &&
                !(player.GetComponentInChildren<DanielViewmodel>() is { UsesBothHands: true }))
            {
                if (!combat.enabled) player.FpvHands?.HolsterForHands();
                combat.enabled = !combat.enabled;
                GameEvents.RaiseAudioCue(new(combat.enabled ? "axe.draw" : "axe.stow", transform.position, .42f));
                return true;
            }
            return false;
        }
    }
}
