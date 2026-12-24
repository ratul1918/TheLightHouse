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
            DeviceKind.Fuse => "Avoid the shorts. Light all three rings before entering the square.",
            DeviceKind.Fuel => "Check each joint for an open end. Delivered fuel stays in the tank.",
            DeviceKind.Generator => "Remove overlapping gears. Each pair of rims must touch.",
            DeviceKind.Dynamo => "Match the arrow at the brass line. Rest between bursts.",
            DeviceKind.Radio => "Steer through the green relays and collect three gold signals.",
            DeviceKind.Padlock => "Check the combination. Tilt gently and settle at each catch.",
            DeviceKind.Tape => "Listen to adjacent strips and match the torn edges before splicing.",
            _ => Controls
        };

        internal static readonly MiniGameDefinition[] All =
        {
            new(DeviceKind.Fuse, "circuit-runner", "Circuit Runner", "Maze adventure", "Moderate", "Restore the lamp circuit.",
                "Light all three brass rings. Reach the square terminal on the right.", "Move with WASD, arrows or your Move binding.",
                "CircuitRunner uses breadth-first search on Layout. position moves one cell at a time, nodes stores activation bits, and contact with a short costs a life.",
                "Lamp circuit restored"),
            new(DeviceKind.Fuel, "fuel-flow", "Fuel Flow", "Pipeline strategy", "Moderate", "Connect the can to the tank.",
                "Join the two arrows. Seal every open pipe before testing.", "Select a pipe, then place it. Drag to place, R to rotate, X to remove. Move + Enter also works.",
                "FuelFlow compares reciprocal Ports masks and uses depth to animate flow. An open port fails the pressure test. LanternInteract meters the actual pour.",
                "Fuel transferred"),
            new(DeviceKind.Generator, "gear-factory", "Gear Factory", "Mechanical assembly", "Moderate", "Test the stalled starter.",
                "Bridge the shafts. Gear teeth must touch without overlapping.", "Select or drag a gear to a bearing. Move + Enter also works. X removes a gear.",
                "GearFactory checks mounted radii for overlap. Propagate assigns alternating rotation signs through the contact graph.",
                "Generator flooded. Use the emergency crank."),
            new(DeviceKind.Dynamo, "power-rush", "Power Rush", "Rhythm and reflex", "Live", "Keep the beam turning.",
                "Match the direction at the brass line to charge the beacon.", "Use WASD, arrows or Move. Hold Interact or the Assist button for continuous cranking.",
                "PowerRush judges noteIndex against the timing window. points and combo measure accuracy and streaks. CrankStation owns stamina, noise and charge.",
                "Beacon charge generated"),
            new(DeviceKind.Radio, "signal-escape", "Signal Escape", "Scrolling adventure", "Moderate", "Trace the cellar signal.",
                "Catch three gold signals and cross all three green relays.", "Use up and down to steer between channels.",
                "SignalEscape crosses Route encounters using distance. Each collision or pickup resolves once and updates integrity, fragments or relays.",
                "Signal located"),
            new(DeviceKind.Padlock, "mechanical-labyrinth", "Mechanical Labyrinth", "Gravity maze", "Moderate", "Open the reserve store.",
                "Set the code. Roll through three brass catches to the white exit.", "Hold left or right to tilt, or drag around the dial. Let the ball settle at each junction.",
                "MechanicalLabyrinth projects gravity using angle. The ball moves along linked grooves and updates chamber and catches as it settles.",
                "Reserve unlocked. Supplies are available to collect"),
            new(DeviceKind.Tape, "lost-memories", "Lost Memories", "Evidence reconstruction", "Introductory", "Repair the archive reel.",
                "Rebuild Marta’s message from left to right. Match the torn edges.", "Drag strips into the splicer, or use Move + Enter. Inspect plays the chosen fragment.",
                "LostMemories compares slots against the recorded order. RecordedTransmitter owns playback and registers the evidence through Stop.",
                "Recording recovered")
        };

        internal static MiniGameDefinition For(DeviceKind kind) => Array.Find(All, game => game.Device == kind);
        internal ArcadeChallenge Create(float cadence = .85f) => Device switch
        {
            DeviceKind.Fuse => new CircuitRunner(),
            DeviceKind.Fuel => new FuelFlow(),
            DeviceKind.Generator => new GearFactory(),
            DeviceKind.Dynamo => new PowerRush(cadence),
            DeviceKind.Radio => new SignalEscape(),
            DeviceKind.Padlock => new MechanicalLabyrinth(),
            DeviceKind.Tape => new LostMemories(),
            _ => throw new ArgumentOutOfRangeException(nameof(Device))
        };
    }
}
