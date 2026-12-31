using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    /// <summary>Deals hundreds of boards of every mini-game and plays each one through its own controls.</summary>
    public static class MiniGameBoardValidation
    {
        const float Frame = 1 / 60f;

        [MenuItem("TheLightHouse/Validation/Mini-game Boards")]
        public static void Validate() => Debug.Log(Run(400));

        public static string Run(int boards)
        {
            var report = new StringBuilder();
            long slowest = 0;
            Play("Circuit Runner", boards, seed =>
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var game = CircuitRunner.Deal(seed);
                slowest = Math.Max(slowest, clock.ElapsedMilliseconds);
                Require(game.Whole, "a wire is cut off or ends");
                return Expert(game, 74);
            });
            report.Append("Slowest circuit to deal ").Append(slowest).Append(" ms\n");
            Play("Fuel Flow", boards, seed =>
            {
                var game = new FuelFlow(seed);
                game.Solve();
                float seconds = Wait(game, 8);
                Require(game.Score is >= 5 and <= 20, "score " + game.Score);
                return seconds;
            });
            int fewest = int.MaxValue;
            Play("Gear Factory", boards, seed =>
            {
                fewest = Mathf.Min(fewest, new GearFactory(seed).Answers());
                foreach (bool lower in new[] { true, false })
                {
                    var game = new GearFactory(seed);
                    game.Solve(lower);
                    Wait(game, 5);
                }
                return 0;
            });
            Require(fewest >= 2, "a gear board has fewer than two answers");
            report.Append("Fewest gear answers ").Append(fewest).Append("\n");
            Play("Power Rush", boards, seed =>
            {
                var game = new PowerRush(.85f, seed);
                for (float t = 0; t < 12; t += Frame) game.Update(Frame, Vector2.zero, Vector2Int.zero);
                Require(game.Outcome == ChallengeOutcome.Failed, "an idle crank should stop the drill");
                return 0;
            });
            Play("Signal Escape", boards, seed => Expert(new SignalEscape(seed), 99));
            Play("Mechanical Labyrinth", boards, seed => Expert(new MechanicalLabyrinth(seed), 120));
            Play("Lost Memories", boards, seed =>
            {
                Require(new LostMemories(seed).FitsByShape() > 1, "shape alone settles the order");
                var game = new LostMemories(seed);
                Require(game.Score < LostMemories.Strips, "dealt already solved");
                game.Solve();
                Require(game.Outcome == ChallengeOutcome.Won, "the true order was refused");
                return 0;
            });
            foreach (var definition in MiniGameDefinition.All)
                Require(Sketch(definition, 77) == Sketch(definition, 77), definition.Title + " deals two boards from one seed");
            return report.Append("PASS").ToString();

            void Play(string title, int count, Func<int, float> solve)
            {
                var times = new List<float>();
                for (int seed = 1; seed <= count; seed++)
                    try { times.Add(solve(seed)); }
                    catch (Exception problem) { throw new InvalidOperationException($"{title}, board {seed}: {problem.Message}", problem); }
                times.Sort();
                report.Append(title).Append("   ").Append(count).Append(" boards");
                if (times[^1] > 0) report.Append($"   median {times[count / 2]:0.0} s, slowest {times[^1]:0.0} s");
                report.Append("\n");
            }
        }

        static float Expert(ArcadeChallenge game, float limit)
        {
            for (float t = 0; t < limit; t += Frame)
            {
                var (direction, step) = game.Expert(Frame);
                game.Update(Frame, direction, step);
                if (game.Outcome == ChallengeOutcome.Won) return t;
                Require(game.Outcome == ChallengeOutcome.Playing, $"lost at {t:0.0} s. {game.Status}");
            }
            throw new InvalidOperationException("out of time. " + game.Status);
        }

        static float Wait(ArcadeChallenge game, float limit)
        {
            for (float t = 0; t < limit; t += Frame)
            {
                game.Update(Frame, Vector2.zero, Vector2Int.zero);
                if (game.Outcome == ChallengeOutcome.Won) return t;
                Require(game.Mistakes == 0, game.Status);
            }
            throw new InvalidOperationException("the known answer was refused. " + game.Status);
        }

        // Every private number in the board, so any difference between two deals shows.
        static string Sketch(MiniGameDefinition definition, int seed)
        {
            var text = new StringBuilder();
            var game = definition.Create(.85f, seed);
            foreach (var field in game.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
                Write(field.GetValue(game));
            return text.ToString();

            void Write(object value)
            {
                if (value is System.Collections.IEnumerable items and not string) foreach (var item in items) Write(item);
                else if (value != null && (value.GetType().IsPrimitive || value.GetType().Namespace == "UnityEngine")) text.Append(value).Append(' ');
            }
        }

        static void Require(bool passed, string problem)
        {
            if (!passed) throw new InvalidOperationException(problem);
        }
    }
}
