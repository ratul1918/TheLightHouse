using System;
using UnityEngine;

namespace TheLightHouse
{
    internal sealed class MiniGameRewards
    {
        internal enum State { Running, Repairing, Pouring, Playback, Committed, Rejected }
        readonly DeviceSession session;
        readonly Action<IInteractable> pose;
        readonly MiniGameDefinition definition;
        readonly float beginningChargeTotal;
        internal float EntryCharge { get; }
        internal float Delivered => transferred;
        internal static string OutputReading(float energy) => $"{Mathf.Max(0,energy):0.00} battery equivalents";
        float transferred, audibleAt;
        internal int RequiredLitres {get;set;}
        bool playing, crankHeld;
        internal State Status { get; private set; }
        internal string Detail { get; private set; }
        internal float ChargeGenerated => session.Owner is CrankStation crank && crank
            ? Mathf.Max(0, crank.GeneratedChargeTotal - beginningChargeTotal) : 0;
        internal bool TapePlaying => playing;
        internal bool CanFinishTape => playing && Time.time >= audibleAt &&
            session.Owner is RecordedTransmitter { ReconstructionPending: false };

        internal MiniGameRewards(DeviceSession session, MiniGameDefinition definition, Action<IInteractable> pose)
        {
            this.session = session;
            this.definition = definition;
            this.pose = pose;
            if (session.Owner is CrankStation crank)
            {
                beginningChargeTotal = crank.GeneratedChargeTotal;
                EntryCharge = crank.Charge;
            }
        }

        internal void Authorize()
        {
            if (Status != State.Running) return;
            switch (session.Owner)
            {
                case FusePanel fuse:
                    if (fuse.Ready || fuse.Cartridge != 2 && !fuse.HasSpare)
                    { Reject(fuse.Ready ? "The circuit has already been repaired." : "Collect the replacement cartridge first."); return; }
                    Status = State.Repairing;
                    AimRepair(fuse);
                    break;
                case LanternInteract fuel when fuel.CanTransferFuel:
                    Status = State.Pouring;
                    transferred = 0;
                    pose(fuel);
                    break;
                case Generator generator when generator.IsDead && !generator.RestartAttempted:
                    pose(generator);
                    generator.Interact();
                    generator.StopInteract();
                    if (generator.RestartAttempted) Commit(definition.Reward);
                    else Reject("The starter did not engage.");
                    break;
                case RadioSignalTracker radio when radio.RecoverSignal():
                    pose(radio);
                    Commit("Carrier located. " + radio.RecoveryHint);
                    break;
                case FuelStorageLock storage when storage.MatchesCombination:
                    pose(session.PoseFor(4));
                    session.Operate(4);
                    if (storage.Unlocked) Commit(definition.Reward);
                    else Reject("The shackle stayed closed.");
                    break;
                case RecordedTransmitter tape when tape.CanReconstruct:
                    Status = State.Playback;
                    PlayTape();
                    break;
                default: Reject("The device is unavailable or its prerequisites have changed."); break;
            }
        }

        int control;
        void AimRepair(FusePanel panel)
        {
            control = panel.NextRepairControl;
            Detail = control is >= 4 and <= 6
                ? $"Closing contact {(char)('A' + control - 4)} automatically…"
                : panel.RepairProgress.Caption;
            pose(session.PoseFor(control));
        }

        internal void AdvanceRepair()
        {
            if (Status != State.Repairing) return;
            if (session.Owner is not FusePanel panel || !panel || !panel.isActiveAndEnabled ||
                !panel.IsOpen || panel.NextRepairControl != control || control < 0 ||
                (control == 3 && panel.Cartridge == 1 && !panel.HasSpare))
            {
                Reject("Repair interrupted. Check slot C and the cover.");
                return;
            }
            float before = panel.RepairProgress.Fraction;
            session.Operate(control);
            if (panel.Ready) Commit(definition.Reward);
            else if (panel.RepairProgress.Fraction <= before) Reject("Contact failed. Check the cartridge.");
            else AimRepair(panel);
        }

        internal void RunPour()
        {
            if (Status != State.Pouring || session.Owner is not LanternInteract fuel) return;
            float before = fuel.ReceivingLamp.CurrentFuel;
            if (fuel.CanTransferFuel || fuel.Pouring)
            {
                if (RequiredLitres > 0) fuel.InteractUpTo(RequiredLitres - transferred);
                else fuel.Interact();
            }
            transferred += Mathf.Max(0f, fuel.ReceivingLamp.CurrentFuel - before);
            if(RequiredLitres>0){
                if (Mathf.Abs(RequiredLitres - transferred) <= .001f) transferred = RequiredLitres;
                CoastClient.Current.fuelTransferred=transferred;
                if(transferred>=RequiredLitres){StopPour();return;}
            }
            if (!fuel.CanTransferFuel && !fuel.Pouring) StopPour();
        }

        internal void StopPour()
        {
            if (Status != State.Pouring || session.Owner is not LanternInteract fuel) return;
            if (fuel) fuel.StopInteract();
            if (transferred<RequiredLitres){Reject("Transfer target missed.");return;}
            if (transferred <= .001f) { Reject("No fuel reached the tank."); return; }
            string next = fuel && fuel.ReceivingLamp.FirstWatch ? $" Close this panel and choose “{fuel.Prompt}”." : "";
            Commit($"{transferred:0.0} L transferred to the beacon tank.{next}");
        }

        internal void RunCrank(PowerRush game, bool assist)
        {
            if (session.Owner is not CrankStation crank || !crank.CanUse) return;
            if (assist)
            {
                if (!crankHeld) pose(crank);
                crankHeld = true;
                crank.Interact();
            }
            else
            {
                StopCrank();
                if (game.Stroke)
                {
                    pose(crank);
                    crank.PlayRhythmStroke(game.Perfect);
                }
            }
            game.Rotor = crank.PresentationAngle;
            game.Charge = crank.Charge;
            game.Stamina = crank.StaminaFraction;
        }

        internal void StopCrank()
        {
            if (!crankHeld) return;
            crankHeld = false;
            if (session.Owner is CrankStation crank && crank) crank.StopInteract();
        }

        internal void PlayTape()
        {
            if (Status != State.Playback || session.Owner is not RecordedTransmitter tape || playing || !tape.IsPowered) return;
            pose(session.PoseFor(1));
            playing = tape.PlayReconstruction(out float duration);
            audibleAt = Time.time + duration;
            if (!playing) Reject("The recorder could not play the recovered line.");
        }

        internal void ToggleTapePower()
        {
            if (Status != State.Playback || session.Owner is not RecordedTransmitter tape) return;
            if (playing) StopTape(false);
            pose(session.PoseFor(0));
            tape.ToggleReconstructionPower();
        }

        internal void StopTape(bool finish)
        {
            if (Status != State.Playback || session.Owner is not RecordedTransmitter tape || !playing) return;
            if (finish && !CanFinishTape) finish = false;
            pose(session.PoseFor(2));
            tape.EndReconstructionPlayback(finish);
            playing = false;
            if (finish && tape.HasDiscovered) Commit(definition.Reward);
        }

        internal void FinishPower()
        {
            if (Status != State.Running) return;
            StopCrank();
            if (ChargeGenerated > .001f) Commit($"Dynamo output this turn · {OutputReading(ChargeGenerated)}");
            else Reject("No charge was generated. Try a timed stroke or hold Assist.");
        }

        void Commit(string detail) { Status = State.Committed; Detail = detail; }
        void Reject(string reason) { Status = State.Rejected; Detail = reason; }

        internal void Interrupt()
        {
            StopCrank();
            if (Status == State.Pouring && session.Owner is LanternInteract fuel && fuel)
                fuel.StopInteract();
            if (Status == State.Playback && playing && session.Owner is RecordedTransmitter tape && tape)
            {
                playing = false;
                tape.EndReconstructionPlayback(false);
            }
        }
    }
}
