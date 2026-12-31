using System;
using UnityEngine;

namespace TheLightHouse.Editor
{
    public static class CampaignDeviceChecks
    {
        public static void Run()
        {
            Require(!MiniGameRewards.OutputReading(6.779f).Contains("%"), "work across discharge cycles is distinct from stored percent");
            var turn = new PowerRush(.85f, 7) { Campaign = true };
            turn.Update(15f, default, default);
            Require(turn.ManualAttempts == 0 && turn.Score == 0 && turn.Mistakes == 0 &&
                    turn.Outcome == ChallengeOutcome.Playing, "resting is unscored");
            turn.Assisted = true;
            turn.Update(2f, default, Vector2Int.left);
            turn.Assisted = false;
            turn.Update(10f, default, default);
            Require(turn.Source == "Assisted" && turn.ManualAttempts == 0 &&
                    !turn.ManualReading.Contains("%"), "assisted output has no manual accuracy");

            var manual = new PowerRush(.85f, 7) { Campaign = true };
            manual.Update(1.5f, default, manual.Due);
            Require(manual.Stroke && manual.Perfect && manual.ManualAttempts == 1 && manual.Score == 2,
                "correct deliberate stroke");
            manual.Update(.85f, default, -manual.Due);
            Require(!manual.Stroke && manual.ManualAttempts == 2 && manual.Mistakes == 1 &&
                    manual.ManualReading.Contains("50%"), "wrong direction counts once");
            manual.Assisted = true;
            manual.Update(1f, default, default);
            Require(manual.Source == "Mixed" && manual.Score == 2, "assist cannot increase manual score");

            var race = new PowerRush(.85f, 7);
            race.Update(15f, default, default);
            Require(race.Outcome == ChallengeOutcome.Failed, "arcade deadlines retained");
            var failed = new PowerRush(.85f, 7) { Campaign = true };
            for (int i = 0; i < 8; i++) failed.Update(.02f, default, Vector2Int.up);
            Require(failed.Outcome == ChallengeOutcome.Failed && failed.Score == 0, "eight bad inputs fail");
            Require(new PowerRush(.85f, 7).Score == 0, "new attempt starts empty");
        }

        static void Require(bool valid, string label)
        {
            if (!valid) throw new InvalidOperationException("Device check failed at " + label);
            Debug.Log("DEVICE PASS " + label);
        }
    }
}
