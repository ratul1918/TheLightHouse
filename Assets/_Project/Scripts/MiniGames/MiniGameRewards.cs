using System;
using UnityEngine;

namespace TheLightHouse
{
    internal sealed class MiniGameRewards
    {
        internal enum State { Running, Pouring, Playback, Committed, Rejected }
        readonly DeviceSession session;
        readonly Action<IInteractable> pose;
        readonly MiniGameDefinition definition;
        readonly float beginningChargeTotal;
        float transferred, audibleAt;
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
            if (session.Owner is CrankStation crank) beginningChargeTotal = crank.GeneratedChargeTotal;
        }

        internal void Authorize()
        {
            if (Status != State.Running) return;
            switch (session.Owner)
            {
                case FusePanel fuse:
                    if (fuse.Ready || fuse.Cartridge != 2 && !fuse.HasSpare)
                    { Reject(fuse.Ready ? "The circuit has already been repaired." : "Collect the replacement cartridge first."); return; }
                    while (fuse.NextRepairControl >= 0)
                    {
                        int control = fuse.NextRepairControl;
                        float progress = fuse.RepairProgress.Fraction;
                        pose(session.PoseFor(control));
                        session.Operate(control);
                        if (fuse.RepairProgress.Fraction <= progress) { Reject("The circuit could not accept the replacement."); return; }
                    }
                    Commit(definition.Reward);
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
                    Commit("Transmission recovered. " + radio.RecoveryHint);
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

        internal void RunPour()
        {
            if (Status != State.Pouring || session.Owner is not LanternInteract fuel) return;
            float before = fuel.ReceivingLamp.CurrentFuel;
            if (fuel.CanTransferFuel || fuel.Pouring) fuel.Interact();
            transferred += Mathf.Max(0f, fuel.ReceivingLamp.CurrentFuel - before);
            if (!fuel.CanTransferFuel && !fuel.Pouring) StopPour();
        }

        internal void StopPour()
        {
            if (Status != State.Pouring || session.Owner is not LanternInteract fuel) return;
            if (fuel) fuel.StopInteract();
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
            StopCrank();
            if (ChargeGenerated > .001f) Commit($"{ChargeGenerated * 100:0.0}% of beacon capacity generated during this run.");
            else Reject("No charge was generated. Try a timed stroke or hold Assist.");
        }

        void Commit(string detail) { Status = State.Committed; Detail = detail; }
        void Reject(string reason) { Status = State.Rejected; Detail = reason; }

        internal void Interrupt()
        {
            StopCrank();
            if (Status == State.Pouring) StopPour();
            if (Status == State.Playback && playing && session.Owner is RecordedTransmitter tape && tape)
                tape.EndReconstructionPlayback(false);
        }
    }
}
