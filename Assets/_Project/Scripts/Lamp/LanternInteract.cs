using System.Globalization;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class LanternInteract : MonoBehaviour, IInteractable, IDanielInteractionPose, IInteractionProgress
    {
        [SerializeField] LampController lamp;
        [SerializeField] Inventory inventory;
        [SerializeField] string fuelItem = "FuelCan";
        [SerializeField] float fuelAmount = 60;
        [SerializeField] float pourRate = 26f;
        [SerializeField, Min(.1f)] float prepareSeconds = .55f;
        [SerializeField, Min(.05f)] float stowSeconds = .28f;
        [SerializeField, Min(.2f)] float repairStepSeconds = .7f;
        [SerializeField] string fuelObjective = "Find fuel in the boat shed";
        [SerializeField] Transform serviceAnchor;
        [SerializeField] GameObject heldCanPrefab;
        [SerializeField] Vector3 cameraCarryGrip = new(.12f, -.18f, .60f);
        [SerializeField] Vector3 supportLimit = new(.32f, .29f, .74f);

        const string SaveKey = "fuel-pour";
        bool held, inspected, pouring, changed;
        bool servicingCircuit;
        float repairElapsed;
        float elapsed, remaining, stowTime;
        bool initialized;
        GameplayPropVisual can;
        DanielViewmodel hands;
        Transform grip, support, spout, capGrip;
        PlayerHealthState health;
        CampaignAxeEquipment weapons;
        LineRenderer stream;
        Material streamMaterial;
        Quaternion upright = Quaternion.Euler(3f, -12f, -16f);
        Quaternion tilted = Quaternion.Euler(-8f, -18f, 79f);

        bool HasFuel => inventory && inventory.Contains(fuelItem);
        bool CanPour => lamp && !lamp.ChargeMode && (!lamp.FirstWatch || lamp.CircuitReady) && HasFuel && lamp.CurrentFuel < lamp.FuelCapacity - .01f &&
            (pouring || !lamp.FirstWatch || (!lamp.Ignited && !lamp.AwaitingIgnition));
        bool CanServiceCircuit => lamp && !lamp.ChargeMode && !lamp.CircuitReady && !CanPour && !pouring;
        internal bool CanTransferFuel => CanPour;
        internal FusePanel RepairPanel => CanServiceCircuit ? lamp.IgnitionCircuit : null;
        internal LampController ReceivingLamp => lamp;
        internal bool Pouring => pouring;
        internal bool PartlyTransferred => initialized && remaining > 0 && remaining < fuelAmount;
        internal float FuelRemaining => HasFuel ? (initialized ? remaining : fuelAmount) : 0f;
        internal bool ServicingCircuit => servicingCircuit;
        internal int RepairControl => (servicingCircuit || CanServiceCircuit) ? lamp.IgnitionCircuit.NextRepairControl : -1;
        internal bool NeedsCan => lamp && lamp.FirstWatch && !lamp.Ignited && lamp.CircuitReady && lamp.NeedsIgnitionFuel && !HasFuel;
        /// <summary>The lamp itself has nothing to offer now. Only the crank feeds it.</summary>
        internal bool OnlyTheCrank => lamp && lamp.ChargeMode;
        public string Prompt => !lamp || lamp.ChargeMode ? "Use the emergency crank" :
            NeedsCan ? "Collect fuel from the boat shed" :
            pouring ? "Pouring fuel · release to stop" :
            lamp.AwaitingIgnition ? "Light lamp" :
            lamp.FirstWatch && lamp.Ignited ? "Lamp lit · check next task" :
            CanPour ? "Pour fuel" :
            servicingCircuit && lamp.CircuitReady ? "Auxiliary circuit restored" :
            CanServiceCircuit ? "Repair the auxiliary circuit" :
            lamp.CurrentState is LampState.FuelLit or LampState.Failing ? "Tend lamp" : "Light lamp";
        public bool RequiresHold => pouring || CanPour || CanServiceCircuit;
        InteractionProgress? IInteractionProgress.Progress
        {
            get
            {
                if (servicingCircuit || CanServiceCircuit)
                {
                    if (lamp.CircuitReady && lamp.NeedsIgnitionFuel && !HasFuel)
                        return new InteractionProgress(1f, "Circuit restored · " + fuelObjective);
                    return lamp.IgnitionCircuit.HeldProgress(repairElapsed / repairStepSeconds);
                }
                if (pouring && elapsed < prepareSeconds)
                    return new InteractionProgress(elapsed / prepareSeconds, "Preparing fuel can");
                if (!pouring && !CanPour) return null;
                float level = Mathf.Clamp01(lamp.CurrentFuel / Mathf.Max(.01f, lamp.FuelCapacity));
                return new InteractionProgress(level, $"Lamp fuel · {level:P0}");
            }
        }
        DanielCue IDanielInteractionPose.ViewmodelCue => RepairControl >= 0
            ? lamp.IgnitionCircuit.Pose(RepairControl) : CanPour ? DanielCue.FuelPour : DanielCue.SwitchToggle;
        Transform IDanielInteractionPose.ViewmodelAnchor => RepairControl >= 0 ? lamp.IgnitionCircuit.RepairGrip : serviceAnchor;

        internal void RestorePour()
        {
            string value = FindAnyObjectByType<SaveSystem>()?.ReadPhysicalState(SaveKey);
            remaining = float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float amount)
                ? Mathf.Clamp(amount, 0, fuelAmount) : fuelAmount;
            if (remaining <= .001f && HasFuel) remaining = fuelAmount;
            initialized = true;
            if (lamp && lamp.FirstWatch && HasFuel) GameEvents.RaiseStorySignal("lamp-service");
        }

        public void Interact() => InteractUpTo(float.PositiveInfinity);

        internal void InteractUpTo(float limit)
        {
            if (!lamp || !inventory) return;
            if (!initialized) RestorePour();
            if (servicingCircuit || (!held && CanServiceCircuit))
            {
                ServiceCircuit();
                return;
            }
            if (!held)
            {
                held = true;
                if (lamp.ChargeMode)
                {
                    if (!KeeperChoice.Pending) GameEvents.RequestDialogue(new("Daniel", "Only the crank can keep it lit now."));
                    return;
                }
                if (!inspected)
                {
                    inspected = true;
                    GameEvents.RequestDialogue(new("Daniel", "Warm."));
                }
                if (CanPour)
                {
                    weapons = FindAnyObjectByType<CampaignAxeEquipment>();
                    if (weapons && !weapons.BeginHandling()) { held = false; weapons = null; return; }
                    if (remaining <= .001f) remaining = fuelAmount;
                    pouring = true;
                    elapsed = 0;
                    ShowCan();
                    GameEvents.RaiseAudioCue(new("device.pour.cap", transform.position, .55f));
                }
                else IgniteOrReport();
            }
            if (!pouring) return;
            elapsed += Time.deltaTime;
            PoseCan();
            if (elapsed <= prepareSeconds) return;
            if (!HasFuel || lamp.ChargeMode) { Finish(); return; }
            float transfer = Mathf.Min(Mathf.Min(remaining, pourRate * Time.deltaTime),
                Mathf.Min(limit, lamp.FuelCapacity - lamp.CurrentFuel));
            if (transfer <= .001f) { Finish(); return; }
            ShowStream();
            if (!changed) GameEvents.RaiseAudioCue(new("device.pour", transform.position, .46f));
            if (SpatialAudio.Instance)
            {
                float fill=Mathf.Clamp01(remaining/Mathf.Max(.001f,fuelAmount));
                SpatialAudio.Instance.Loop("device.pour.stream",this,transform.position,
                    .50f*Mathf.SmoothStep(.31f,1,fill*3.4f),Mathf.Lerp(1.09f,.94f,fill));
            }
            changed = true;
            remaining -= transfer;
            lamp.AddFuel(transfer);
            if (remaining <= .001f)
            {
                remaining = 0f;
                inventory.Consume(fuelItem);
                Finish();
            }
            else if (lamp.CurrentFuel >= lamp.FuelCapacity - .01f) Finish();
        }

        void ServiceCircuit()
        {
            var panel = lamp.IgnitionCircuit;
            if (!servicingCircuit)
            {
                weapons = inventory.GetComponent<CampaignAxeEquipment>();
                if (weapons && !weapons.BeginHandling()) return;
                inventory.GetComponent<FirstPersonController>()?.FpvHands?.HolsterForHands();
                held = servicingCircuit = true;
                GameEvents.RaiseObjectiveChanged("Repair the auxiliary circuit at the fuse box");
            }
            if (panel.Ready) return;
            repairElapsed += Time.deltaTime;
            if (repairElapsed >= repairStepSeconds * .5f) panel.OpenForRepair();
            if (repairElapsed < repairStepSeconds) return;
            repairElapsed = 0f;
            OperateRepairControl(panel.NextRepairControl);
        }

        internal void OperateRepairControl(int control)
        {
            bool needsFuel = lamp.NeedsIgnitionFuel && !HasFuel;
            lamp.IgnitionCircuit.Operate(control, needsFuel ? fuelObjective : "Restore the lighthouse lamp");
            if (lamp.IgnitionCircuit.Ready && needsFuel) GameEvents.RaiseStorySignal("find-fuel");
        }

        void IgniteOrReport()
        {
            if (!lamp.CircuitReady)
            {
                GameEvents.RaiseObjectiveChanged("Repair the auxiliary circuit at the fuse box");
                return;
            }
            if (lamp.TryIgnite()) return;
            GameEvents.RequestDialogue(new("Daniel", "Not enough fuel."));
            GameEvents.RaiseObjectiveChanged(fuelObjective);
            GameEvents.RaiseStorySignal("find-fuel");
        }

        void Finish()
        {
            EndPour();
            if (!lamp.FirstWatch) IgniteOrReport();
        }

        void EndPour()
        {
            pouring = false;
            if (weapons) weapons.EndHandling();
            weapons = null;
            if (changed)
            {
                if (SpatialAudio.Instance)
                    SpatialAudio.Instance.Loop("device.pour.stream", this, transform.position, 0f);
                if (isActiveAndEnabled && gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene())
                    GameEvents.RaiseAudioCue(new("device.pour.stop", transform.position, remaining <= .001f ? .65f : .48f));
            }
            if (changed && gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene())
                FindAnyObjectByType<SaveSystem>()?.WritePhysicalState(SaveKey,
                    remaining.ToString("R", CultureInfo.InvariantCulture), fuelItem, lamp);
            changed = false;
            if (stream) stream.enabled = false;
            if (can && (health && health.IsCaught || Time.timeScale <= 0f)) HideCan();
        }

        internal void RemindAfterTransfer()
        {
            if (!lamp || !lamp.FirstWatch) return;
            if (lamp.Ignited || lamp.AwaitingIgnition) GameEvents.RaiseStorySignal("lamp-service");
            else GameEvents.RaiseObjectiveChanged(!lamp.CircuitReady ? "Repair the auxiliary circuit at the fuse box" :
                HasFuel ? "Restore the lighthouse lamp" : fuelObjective);
        }

        public void StopInteract()
        {
            EndPour();
            servicingCircuit = false;
            repairElapsed = 0f;
            held = false;
        }

        void OnDisable()
        {
            StopInteract();
            HideCan();
        }

        void OnDestroy()
        {
            if (streamMaterial) Destroy(streamMaterial);
        }

        void Update()
        {
            if (pouring && health && health.IsCaught) StopInteract();
            if (!can || pouring) return;
            stowTime += Time.deltaTime;
            elapsed = prepareSeconds * (1f - Mathf.Clamp01(stowTime / stowSeconds));
            PoseCan();
            if (stowTime >= stowSeconds) HideCan();
        }

        void HideCan()
        {
            if (!can) return;
            can.SetCap(0);
            if (hands) hands.EndEquipmentPose(support);
            Destroy(can.gameObject);
            can = null;
        }

        void ShowStream()
        {
            if (!stream || !serviceAnchor || !spout) return;
            Vector3 span = serviceAnchor.position - spout.position;
            stream.enabled = span.sqrMagnitude <= .0625f;
            if (!stream.enabled) return;
            stream.SetPosition(0, spout.position);
            stream.SetPosition(1, serviceAnchor.position);
        }

        void Start()
        {
            // The first valve operation otherwise loads and parses Unlit in DeviceTick.
            if (lamp && lamp.FirstWatch && !lamp.Ignited && heldCanPrefab &&
                LoadingScreenUI.Instance && LoadingScreenUI.Instance.IsVisible)
                EnsureStreamMaterial();
        }

        void EnsureStreamMaterial()
        {
            if (streamMaterial) return;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) return;
            streamMaterial = new Material(shader);
            streamMaterial.SetColor("_BaseColor", new Color(.48f, .33f, .14f));
        }

        void ShowCan()
        {
            HideCan();
            stowTime = 0;
            if (!heldCanPrefab) return;
            hands = FindAnyObjectByType<DanielViewmodel>();
            bool staged = DeviceShowcase.Active && serviceAnchor;
            if ((!hands || !hands.IsReady) && !staged) return;
            can = (staged ? Instantiate(heldCanPrefab, serviceAnchor) : Instantiate(heldCanPrefab))
                .GetComponent<GameplayPropVisual>();
            if (!can) return;
            grip = can.Anchor("CarryGrip");
            support = can.Anchor("CarrySupportGrip");
            spout = can.Anchor("PourAnchor");
            capGrip = can.Anchor("FuelCap");
            if (hands)
            {
                hands.AttachProp(can.transform, grip, false, upright);
                var player = hands.GetComponentInParent<FirstPersonController>();
                health = player ? player.GetComponent<PlayerHealthState>() : null;
                hands.BeginEquipmentPose(support);
            }
            EnsureStreamMaterial();
            if (!streamMaterial) return;
            var trickle = new GameObject("Fuel trickle");
            trickle.transform.SetParent(can.transform, false);
            var body = can.GetComponentInChildren<MeshRenderer>();
            if (body) trickle.layer = body.gameObject.layer;
            stream = trickle.AddComponent<LineRenderer>();
            stream.sharedMaterial = streamMaterial;
            stream.startWidth = .006f;
            stream.endWidth = .003f;
            stream.positionCount = 2;
            stream.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            stream.receiveShadows = false;
            stream.enabled = false;
        }

        void PoseCan()
        {
            if (!can || !grip) return;
            float phase = Mathf.Clamp01(elapsed / prepareSeconds);
            float cap = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .60f, phase));
            float tilt = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(.50f, 1f, phase));
            can.SetCap(cap);
            if (!hands)
            {
                if (serviceAnchor && spout)
                {
                    can.transform.localRotation = Quaternion.Slerp(upright, tilted, tilt);
                    Vector3 ready = serviceAnchor.TransformPoint(new Vector3(-.37f, .10f, .21f));
                    Vector3 inlet = serviceAnchor.position + Vector3.up * .12f;
                    can.transform.position += Vector3.Lerp(ready,inlet,tilt) - spout.position;
                }
                return;
            }
            DanielViewmodel.AlignProp(can.transform, grip, Quaternion.Slerp(upright, tilted, tilt));
            float capContact = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .20f, phase)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.56f, .85f, phase)));
            hands.AimEquipmentSupport(capGrip, capContact);
            if (spout)
            {
                Transform camera = hands.transform.parent;
                Vector3 ready = camera.TransformPoint(cameraCarryGrip);
                Vector3 pouringGrip = serviceAnchor ? serviceAnchor.position - (spout.position - grip.position) : ready;
                if (support)
                {
                    Vector3 offset = support.position - grip.position;
                    Vector3 local = camera.InverseTransformPoint(pouringGrip + offset);
                    var reachable = new Vector3(Mathf.Clamp(local.x, -supportLimit.x, supportLimit.x),
                        Mathf.Clamp(local.y, -supportLimit.y, supportLimit.y), Mathf.Min(local.z, supportLimit.z));
                    pouringGrip = camera.TransformPoint(reachable) - offset;
                }
                hands.AimHeldGrip(Vector3.Lerp(ready, pouringGrip, tilt), 1f);
            }
        }
    }
}
