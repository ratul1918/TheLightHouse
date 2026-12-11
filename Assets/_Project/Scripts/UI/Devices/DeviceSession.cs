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
        internal LanternInteract RepairService { get; private set; }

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
        internal static readonly string[] Locations =
        {
            "Lantern room · auxiliary circuit", "Lantern room · fuel port", "Cellar · reserve cabinet",
            "Utility room · diesel generator", "Lantern room · emergency power", "Keeper's lodge · receiver",
            "Hidden cellar · Marta's recording", "Upper tower · Crane's room"
        };

    }
}
