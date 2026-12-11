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

        internal static readonly MiniGameDefinition[] All =
        {
            new(DeviceKind.Fuse, "circuit-runner", "Circuit Runner", "Maze adventure", "Moderate", "Dodge shorts and collect power nodes.",
                "Energize three nodes and reach the output terminal.", "Move with WASD, arrows or your Move binding.",
                "CircuitRunner uses breadth-first search on Layout. position moves one cell at a time, nodes stores activation bits, and contact with a short costs a life.",
                "Circuit repaired"),
            new(DeviceKind.Fuel, "fuel-flow", "Fuel Flow", "Pipeline strategy", "Moderate", "Build a route with a finite pipe rack.",
                "Route the supply to the tank using the pieces on the rack.", "Select a pipe, then place it. Drag to place, R to rotate, X to remove. Move + Enter also works.",
                "FuelFlow compares reciprocal Ports masks and uses depth to animate flow. An open port fails the pressure test. LanternInteract meters the actual pour.",
                "Fuel transferred"),
            new(DeviceKind.Generator, "gear-factory", "Gear Factory", "Mechanical assembly", "Moderate", "Mesh a working transmission.",
                "Mesh a gear train from the drive shaft to the output.", "Select or drag a gear to a bearing. Move + Enter also works. X removes a gear.",
                "GearFactory checks mounted radii for overlap. Propagate assigns alternating rotation signs through the contact graph.",
                "Restart attempted. Generator flooded"),
            new(DeviceKind.Dynamo, "power-rush", "Power Rush", "Rhythm and reflex", "Live", "Match timed notes to feed the beacon.",
                "Strike the matching direction as each note crosses the timing line.", "Use WASD, arrows or Move. Hold Interact or the Assist button for continuous cranking.",
                "PowerRush judges noteIndex against the timing window. points and combo measure accuracy and streaks. CrankStation owns stamina, noise and charge.",
                "Beacon charge generated"),
            new(DeviceKind.Radio, "signal-escape", "Signal Escape", "Scrolling adventure", "Moderate", "Carry a signal through interference.",
                "Recover three fragments and carry the signal through three relay zones.", "Use up and down to steer between channels.",
                "SignalEscape crosses Route encounters using distance. Each collision or pickup resolves once and updates integrity, fragments or relays.",
                "Signal located"),
            new(DeviceKind.Padlock, "mechanical-labyrinth", "Mechanical Labyrinth", "Gravity maze", "Moderate", "Tilt the dial to release the shackle.",
                "Set the service combination, then roll the ball through three catches.", "Hold left or right to tilt, or drag around the dial. Let the ball settle at each junction.",
                "MechanicalLabyrinth projects gravity using angle. The ball moves along linked grooves and updates chamber and catches as it settles.",
                "Reserve unlocked. Supplies are available to collect"),
            new(DeviceKind.Tape, "lost-memories", "Lost Memories", "Evidence reconstruction", "Introductory", "Splice Marta’s original recording.",
                "Match the torn edges and recover Marta’s recording.", "Drag strips into the splicer, or use Move + Enter. Inspect plays the chosen fragment.",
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
