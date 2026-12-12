using UnityEngine;

namespace TheLightHouse
{
    public sealed class FusePanel : MonoBehaviour, IPhysicalControls, IInteractionProgress
    {
        internal const string SaveKey = "beacon-circuit";
        public const string SpareId = "AuxiliarySpareFuse";

        [SerializeField] GameplayPropVisual visual;
        [SerializeField] Inventory inventory;
        [SerializeField] GameObject contacts, spare, serviceTag;
        [SerializeField] Transform auxiliary;
        [SerializeField] Renderer faultLens;
        [SerializeField] Color damagedTint = new(.18f, .07f, .045f);
        [SerializeField] Color restoredTint = new(.32f, .65f, .29f);

        int fuse;
        int switches;
        bool open;
        string feedback;
        int feedbackControl = -1;
        float feedbackUntil;
        readonly string[] circuit = { "A Lantern", "B Rotation", "C Auxiliary" };
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock tint;
        [SerializeField,Min(.05f)] float coverSeconds = .29f;
        [SerializeField,Min(.05f)] float cartridgeSeconds = .21f;
        float auxiliaryTravel;
        float doorTravel = 1f;

        void Update()
        {
            if (!visual) return;
            float desired = fuse == 1 ? 1f : 0f;
            auxiliaryTravel = Mathf.MoveTowards(auxiliaryTravel, desired, Time.deltaTime / cartridgeSeconds);
            visual.SetFuse(2, Mathf.SmoothStep(0,1,auxiliaryTravel));
            doorTravel = Mathf.MoveTowards(doorTravel, open ? 1f : 0f, Time.deltaTime / coverSeconds);
            visual.SetDoor(Mathf.SmoothStep(0,1,doorTravel));
            if (auxiliary) auxiliary.gameObject.SetActive(fuse != 1 || auxiliaryTravel < .999f);
        }

        internal bool IsOpen => open;
        internal bool HasSpare => inventory && inventory.Contains(SpareId);
        internal int Cartridge => fuse;
        internal bool SwitchOn(int index) => (switches & (1 << index)) != 0;
        public bool Ready => fuse == 2 && switches == 7;
        internal int NextRepairControl
        {
            get
            {
                if (Ready) return -1;
                if (fuse == 0) return 3;
                if (fuse == 1) return inventory && inventory.Contains(SpareId) ? 3 : 8;
                if ((switches & 1) == 0) return 4;
                return (switches & 2) == 0 ? 5 : 6;
            }
        }

        internal Transform RepairGrip => NextRepairControl switch
        {
            8 when spare => spare.transform,
            4 => visual ? visual.Anchor("SwitchAGrip") : transform,
            5 => visual ? visual.Anchor("SwitchBGrip") : transform,
            6 => visual ? visual.Anchor("SwitchCGrip") : transform,
            _ => auxiliary ? auxiliary : transform
        };

        internal void OpenForRepair()
        {
            if (!open && !Ready) Operate(0);
        }

        internal InteractionProgress HeldProgress(float stepFraction)
        {
            var progress = RepairProgress;
            if (Ready) return progress;
            bool fittingSpare = fuse == 1 && NextRepairControl == 3;
            float start = progress.Fraction + (fittingSpare ? .1f : 0f);
            float weight = fuse == 1 ? .1f : .2f;
            return new InteractionProgress(start + weight * Mathf.Clamp01(stepFraction), progress.Caption);
        }
        InteractionProgress? IInteractionProgress.Progress => RepairProgress;
        internal InteractionProgress RepairProgress
        {
            get
            {
                int completed = fuse + (switches & 1) + ((switches >> 1) & 1) + ((switches >> 2) & 1);
                string next = Ready ? "Circuit restored · light the lamp" :
                    !open ? "Open the fuse box" :
                    fuse == 0 ? "Remove the burned C cartridge" :
                    fuse == 1 ? (inventory && inventory.Contains(SpareId) ? "Fit the spare in slot C" : "Take the spare from inside the cover") :
                    switches switch
                    {
                        1 => "Switch on B and C",
                        2 => "Switch on A and C",
                        3 => "Switch on C",
                        4 => "Switch on A and B",
                        5 => "Switch on B",
                        6 => "Switch on A",
                        _ => "Switch on A, B and C"
                    };
                return new InteractionProgress(completed / 5f, $"{completed}/5 steps · {next}");
            }
        }
        int State => (fuse << 3) | switches;

        void Start() => Restore();
        internal void Restore()
        {
            fuse = switches = 0;
            var save = FindAnyObjectByType<SaveSystem>();
            if (save && int.TryParse(save.ReadPhysicalState(SaveKey), out var state))
            {
                fuse = Mathf.Clamp(state >> 3, 0, 2);
                switches = fuse == 2 ? state & 7 : 0;
            }
            else if (!DeviceShowcase.Active && save && save.HasCommittedStoryFlag("A1-B06"))
            {
                fuse = 2;
                switches = 7;
            }
            open = false;
            feedbackControl = -1;
            doorTravel = 0f;
            auxiliaryTravel = fuse == 1 ? 1f : 0f;
            Paint();
        }

        internal void Paint()
        {
            if (visual)
            {
                visual.SetDoor(Mathf.SmoothStep(0,1,doorTravel));
                visual.SetFuse(2, Mathf.SmoothStep(0,1,auxiliaryTravel));
                for (int i = 0; i < 3; i++) visual.SetSwitch(i, (switches & (1 << i)) != 0);
                visual.SetWarning(!Ready);
            }
            if (auxiliary)
            {
                auxiliary.gameObject.SetActive(fuse != 1 || auxiliaryTravel < .999f);
                foreach (var renderer in auxiliary.GetComponentsInChildren<Renderer>(true))
                {
                    tint ??= new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(tint);
                    tint.SetColor(BaseColor, fuse == 0 ? damagedTint : Color.white);
                    renderer.SetPropertyBlock(tint);
                }
            }
            if (faultLens)
            {
                tint ??= new MaterialPropertyBlock();
                faultLens.GetPropertyBlock(tint);
                tint.SetColor(BaseColor, Ready ? restoredTint : Color.red);
                faultLens.SetPropertyBlock(tint);
            }
            if (contacts) contacts.SetActive(open);
            if (serviceTag) serviceTag.SetActive(open);
            if (spare) spare.SetActive(open && fuse != 2 && inventory && !inventory.Contains(SpareId));
        }

        public bool CanOperate(int control) => control == 0 || open && !Ready && (control switch
        {
            1 or 2 => true,
            3 => fuse < 2,
            4 or 5 or 6 => true,
            8 => inventory && !inventory.Contains(SpareId),
            _ => false
        });

        public string Describe(int control)
        {
            if (control == feedbackControl && Time.unscaledTime < feedbackUntil) return feedback;
            if (control == 0) return open ? "Close fuse box" : Ready ? "Open fuse box · circuit restored" : "Open fuse box";
            if (!open) return null;
            if (control == 8) return "Take spare C cartridge";
            if (control == 7) return "Service card: replace scorched C cartridge, then switch A, B and C on";
            if (control <= 3)
                return control != 3 ? circuit[control - 1] + " · intact" : fuse switch
                {
                    0 => "C Auxiliary · remove burned cartridge",
                    1 => "C Auxiliary · fit spare cartridge",
                    _ => "C Auxiliary · cartridge fitted"
                };
            var bit = 1 << (control - 4);
            return circuit[control - 4] + ((switches & bit) != 0 ? " · On" : " · Off");
        }

        void Feedback(int control, string message)
        {
            feedbackControl = control;
            feedback = message;
            feedbackUntil = Time.unscaledTime + 2f;
        }

        public void Operate(int control) => Operate(control, "Restore the lighthouse lamp");

        internal void Operate(int control, string completionObjective)
        {
            if (control == 0)
            {
                open = !open;
                GameEvents.RaiseAudioCue(new("device.fuse.hinge", transform.position, .5f, open ? .94f : 1.08f));
                Paint();
                return;
            }
            if (!open || Ready || control == 7) return;
            if (control == 8)
            {
                if (!inventory || inventory.Contains(SpareId)) return;
                GameEvents.RaiseItemCollected(new(SpareId));
            }
            else if (control is 1 or 2)
            {
                Feedback(control, "Intact cartridge · spare fits C only");
                GameEvents.RaiseAudioCue(new("device.fuse.pull", transform.position, .26f));
                return;
            }
            else if (control == 3)
            {
                if (fuse == 0) fuse = 1;
                else if (fuse == 1)
                {
                    if (!inventory || !inventory.Consume(SpareId))
                    {
                        Feedback(control, "C cartridge missing · spare inside cover");
                        GameEvents.RaiseAudioCue(new("device.fuse.pull", transform.position, .34f));
                        return;
                    }
                    fuse = 2;
                }
                else return;
            }
            else if (control >= 4 && control <= 6)
            {
                if (fuse != 2)
                {
                    Feedback(control, "Auxiliary fault · replace C before closing switches");
                    GameEvents.RaiseAudioCue(new("device.fuse.fault", transform.position, .54f));
                    return;
                }
                switches ^= 1 << (control - 4);
            }
            feedbackControl = -1;
            if (Ready) GameEvents.RaiseObjectiveChanged(completionObjective);
            FindAnyObjectByType<SaveSystem>()?.WritePhysicalState(SaveKey, State.ToString(), SpareId);
            string cue = control == 3 && fuse == 1 ? "device.fuse.pull" :
                control is 3 or 8 ? "device.fuse.seat" : Ready ? "device.fuse.live" : "device.fuse.switch";
            GameEvents.RaiseAudioCue(new(cue, transform.position, .48f));
            Paint();
        }

        public DanielCue Pose(int control) => control switch
        {
            0 => DanielCue.DoorOpen,
            3 => fuse == 0 ? DanielCue.FuseRemove : DanielCue.FuseInsert,
            4 or 5 or 6 => DanielCue.SwitchToggle,
            8 => DanielCue.Pickup,
            _ => DanielCue.ItemInspect
        };
    }
}
