using System;
using UnityEngine;

namespace TheLightHouse
{
    [Serializable] public sealed class ChartLayer
    {
        public string title;
        public Vector2 origin;
        public float width, elevation;
        public Vector3 stair;
        public Vector2 Project(Vector3 point) => (new Vector2(point.x, point.z) - origin) / width;
    }

    [Serializable] public sealed class ChartRoom
    {
        public string id, title;
        public Bounds bounds;
        public int layer;
    }

    [Serializable] public sealed class IslandChartData
    {
        public ChartLayer[] layers;
        public ChartRoom[] rooms;

        public int Locate(Vector3 feet, int previous, out ChartRoom room)
        {
            room = null;
            var point = feet + Vector3.up * .8f;
            float smallest = float.PositiveInfinity;
            foreach (var candidate in rooms)
            {
                var size = candidate.bounds.size;
                float volume = size.x * size.y * size.z;
                if (volume >= smallest || !candidate.bounds.Contains(point)) continue;
                room = candidate;
                smallest = volume;
            }
            if (room != null) return room.layer;
            // Upper flights extend beyond the narrow room trigger volumes.
            if (feet.y < 1f || new Vector2(feet.x, feet.z).sqrMagnitude > 7f * 7f) return 0;
            int closest = 2;
            for (int i = 3; i < layers.Length; ++i)
                if (Mathf.Abs(feet.y - layers[i].elevation) < Mathf.Abs(feet.y - layers[closest].elevation)) closest = i;
            if (previous >= 2 && Mathf.Abs(feet.y - layers[previous].elevation) <= Mathf.Abs(feet.y - layers[closest].elevation) + .45f) return previous;
            return closest;
        }
    }
}
