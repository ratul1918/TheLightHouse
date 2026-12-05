using UnityEngine;

namespace TheLightHouse
{
    internal enum DeviceKind { Fuse, Fuel, Padlock, Generator, Dynamo, Radio, Tape, Key }
    internal enum DevicePhase { Inactive, Opening, Ready, Playing, Success, Failure, Cancelled, Closing }

    internal sealed class DeviceSession
    {
        internal readonly DeviceKind Kind;
        internal readonly MonoBehaviour Owner;
        internal DevicePhase Phase { get; set; }
        internal int Actions { get; set; }
        internal int Incorrect { get; set; }
        internal float Started { get; } = Time.unscaledTime;
        internal bool Finished { get; set; }
        internal LanternInteract RepairService { get; private set; }
        internal bool HoldDevice => Kind is DeviceKind.Fuel or DeviceKind.Dynamo or DeviceKind.Key;

        internal DeviceSession(DeviceKind kind, MonoBehaviour owner)
        {
            Kind = kind;
            Owner = owner;
        }

        internal static DeviceSession From(IInteractable focus)
        {
            if (focus is PhysicalControl control)
                return control.DeviceOwner switch
                {
                    FusePanel panel => new(DeviceKind.Fuse, panel),
                    FuelStorageLock padlock => new(DeviceKind.Padlock, padlock),
                    RecordedTransmitter tape when tape.CanOperate(0) => new(DeviceKind.Tape, tape),
                    _ => null
                };

            return focus switch
            {
                LanternInteract lamp when lamp.CanTransferFuel => new(DeviceKind.Fuel, lamp),
                LanternInteract lamp when lamp.RepairPanel => new(DeviceKind.Fuse, lamp.RepairPanel) { RepairService = lamp },
                Generator generator when generator.IsDead => new(DeviceKind.Generator, generator),
                CrankStation crank when crank.CanUse => new(DeviceKind.Dynamo, crank),
                RadioSignalTracker radio => new(DeviceKind.Radio, radio),
                RecordedTransmitter tape when tape.CanOperate(0) => new(DeviceKind.Tape, tape),
                LockedRoomDoor door when door.RequiresHold => new(DeviceKind.Key, door),
                _ => null
            };
        }

        internal void Operate(int control)
        {
            if (Owner is not IPhysicalControls physical || !physical.CanOperate(control)) return;
            if (RepairService && control != 0) RepairService.OperateRepairControl(control);
            else physical.Operate(control);
        }

        internal IInteractable PoseFor(int index)
        {
            foreach (var control in Owner.GetComponentsInChildren<PhysicalControl>(true))
                if (control.DeviceOwner == Owner && control.Index == index) return control;
            return Owner as IInteractable;
        }
    }

    internal static class DeviceCatalog
    {
        internal static readonly string[] Titles =
        {
            "Fuse Circuit Repair", "Fuel Transfer", "Combination Padlock", "Generator Restart",
            "Emergency Dynamo", "Radio Tuning", "Tape Recorder", "Physical Key Unlocking"
        };

        internal static readonly string[] Locations =
        {
            "Lantern room · auxiliary circuit", "Lantern room · fuel port", "Cellar · reserve cabinet",
            "Utility room · diesel generator", "Lantern room · emergency power", "Keeper's lodge · receiver",
            "Hidden cellar · Marta's recording", "Upper tower · Crane's room"
        };

        internal static readonly string[] Instructions =
        {
            "Remove the burned C cartridge. Take and fit the spare. Close switches A, B and C.",
            "Hold transfer to open the port and pour. Release to keep the fuel left in the can.",
            "Select a wheel and turn it. Inspect the service tag, then test the shackle.",
            "Operate the starter and check the response. Read the generator's status before leaving.",
            "Drag clockwise around the wheel or tap a steady rhythm. Hold for assisted cranking.",
            "Turn the dial until the signal peaks. Use the tuning bindings or the mouse wheel.",
            "Play the actual recording. Use Stop when you have heard the evidence.",
            "Hold the turn control to seat the key and unlock the door in one motion."
        };

        internal static readonly string[] Notes =
        {
            "FusePanel checks slot C, consumes one spare through Inventory and requires switches A, B and C. Five committed operations make the circuit ready.",
            "LanternInteract limits each transfer by time, can contents and remaining LampController capacity. Release commits the partial transfer.",
            "FuelStorageLock advances the selected wheel modulo ten and compares all four digits on a shackle attempt. The service tag supplies the authored code.",
            "Generator submits the restart attempt and plays the starter cue. The flooded state remains true and the existing failure signal supplies the campaign outcome.",
            "CrankStation checks cadence or assisted hold, spends stamina and drives charge through LampController. World noise still attracts Crane during the campaign.",
            "RadioSignalTracker compares the normalized dial position with its target and weights strength by proximity. The owner reports when tuning crosses its threshold.",
            "RecordedTransmitter gates transport by power and room access. Stop changes playback and reports discovery once. The recording is the original voice asset.",
            "LockedRoomDoor checks Inventory and accumulates hold time. Door validates the turn and owns unlock, sound and opening direction."
        };
    }
}
