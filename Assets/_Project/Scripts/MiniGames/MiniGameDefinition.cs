using System;

namespace TheLightHouse
{
    internal sealed class MiniGameDefinition
    {
        internal readonly DeviceKind Device;
        internal readonly string Id, Title, Genre, Difficulty, Summary, Objective, Controls, Implementation, Reward;

        MiniGameDefinition(DeviceKind device, string id, string title, string genre, string difficulty,
            string summary, string objective, string controls, string implementation, string reward)
        {
            Device = device;
            Id = id;
            Title = title;
            Genre = genre;
            Difficulty = difficulty;
            Summary = summary;
            Objective = objective;
            Controls = controls;
            Implementation = implementation;
            Reward = reward;
        }

        internal string Recovery => Device switch
        {
            DeviceKind.Fuse => "Keep moving. Every wire leads on, so lead the sparks round and take another way.",
            DeviceKind.Fuel => "Check each joint for an open end. Delivered fuel stays in the tank.",
            DeviceKind.Generator => "Rims must touch. Try the bearings over the shaft or the ones under it.",
            DeviceKind.Dynamo => "Match the arrow at the brass line. Rest between bursts.",
            DeviceKind.Radio => "Listen before you settle. Her words come in short bursts. The other thing breathes.",
            DeviceKind.Padlock => "Check the combination. Tilt gently and turn before the ball leaves a corner.",
            DeviceKind.Tape => "Match the tears, turn any strip punched along the bottom, then listen across the joins.",
            _ => Controls
        };

        internal static readonly MiniGameDefinition[] All =
        {
            new(DeviceKind.Fuse, "circuit-runner", "Circuit Runner", "Maze adventure", "Moderate", "Restore the lamp circuit.",
                "Light all three brass rings, then reach the square. The sparks hunt your path.", "Move with WASD, arrows or your Move binding.",
                "A depth-first walk weaves new wiring from a seed, then joins every loose end. One spark follows your trail. The others use breadth-first search to reach you.",
                "Lamp circuit restored"),
            new(DeviceKind.Fuel, "fuel-flow", "Fuel Flow", "Pipeline strategy", "Moderate", "Connect the can to the tank.",
                "Join the two arrows. Seal every open pipe before testing.", "Select a pipe, then place it. Drag to place, R to rotate, X to remove. Move + Enter also works.",
                "A route is laid first and blocked cells are placed around it. The test compares the ports of neighbouring pipes and follows the fuel through them in order.",
                "Fuel transferred"),
            new(DeviceKind.Generator, "gear-factory", "Gear Factory", "Mechanical assembly", "Moderate", "Test the stalled starter.",
                "Carry the drive to the output. Rims must touch. There is more than one answer.", "Select or drag a gear to a bearing. Move + Enter also works. X removes a gear.",
                "Two gear trains are built by geometry so that both reach the output. The test passes rotation from gear to gear and reverses it at every contact.",
                "Generator flooded. Use the emergency crank."),
            new(DeviceKind.Dynamo, "power-rush", "Power Rush", "Rhythm and reflex", "Live", "Keep the beam turning.",
                "Match the direction at the brass line to charge the beacon.", "Use WASD, arrows or Move. Hold Interact or the Assist button for continuous cranking.",
                "Each stroke is judged against a timing window around the beat. The crank itself owns stamina, noise and charge.",
                "Beacon charge generated"),
            new(DeviceKind.Radio, "signal-escape", "Signal Escape", "Listening", "Moderate", "Trace the cellar signal.",
                "Find three voices under the static and hold still on each. Something else is speaking.", "Turn the dial left and right, or drag the needle. Tap for a fine move.",
                "Five carriers sit on the band. Loudness follows the distance to the nearest one. Three carry a voice, two carry something else, and holding still picks one.",
                "Signal located"),
            new(DeviceKind.Padlock, "mechanical-labyrinth", "Mechanical Labyrinth", "Gravity maze", "Moderate", "Open the reserve store.",
                "Roll through three brass catches to the white exit. Red wells swallow the ball.", "Hold left or right to tilt, or drag around the dial. Let the ball settle at each junction.",
                "The route is a random walk that never crosses itself. Gravity is projected onto the groove, so the ball gains speed, coasts and slows by friction.",
                "Reserve unlocked. Supplies are available to collect"),
            new(DeviceKind.Tape, "lost-memories", "Lost Memories", "Evidence reconstruction", "Moderate", "Repair the archive reel.",
                "Rebuild the message from left to right. Match the tears, then trust your ears.", "Drag strips into the splicer, or use Move + Enter. R turns a strip. Listen plays it into the next.",
                "Two strips share the same tear, so shape allows more than one order. Listening splices the chosen pieces of the recording and plays a reversed strip backward.",
                "Recording recovered")
        };

        internal static MiniGameDefinition For(DeviceKind kind) => Array.Find(All, game => game.Device == kind);
        internal ArcadeChallenge Create(float cadence, int seed) => Device switch
        {
            DeviceKind.Fuse => CircuitRunner.Deal(seed),
            DeviceKind.Fuel => new FuelFlow(seed),
            DeviceKind.Generator => new GearFactory(seed),
            DeviceKind.Dynamo => new PowerRush(cadence, seed),
            DeviceKind.Radio => new SignalEscape(seed),
            DeviceKind.Padlock => new MechanicalLabyrinth(seed),
            DeviceKind.Tape => new LostMemories(seed),
            _ => throw new ArgumentOutOfRangeException(nameof(Device))
        };
    }
}
