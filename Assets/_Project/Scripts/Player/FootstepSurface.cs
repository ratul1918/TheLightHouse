using UnityEngine;

namespace TheLightHouse
{
    public sealed class FootstepSurface : MonoBehaviour
    {
        public string SurfaceName { get; private set; } = "Default";
        public string AudioSurface => SurfaceName switch
        {
            "Wood" => "wood", "Metal" => "metal", "Sand" => "sand", "Water" => "water",
            "WetStone" or "Wet stone" => "wetstone", "Gravel" => "gravel", _ => "stone"
        };
        public float Multiplier { get; private set; } = 1f;
        public AudioClip[] Clips { get; private set; } = System.Array.Empty<AudioClip>();
        internal void Wet(float radius) { SurfaceName = "Water"; Multiplier = radius; }
        public void Detect(RaycastHit hit, PlayerMovementSettings settings)
        {
            SurfaceName = "Default";
            Multiplier = 1f;
            Clips = System.Array.Empty<AudioClip>();
            if (!hit.collider) return;
            string surfaceTag = hit.collider.tag;
            if (surfaceTag is "WetStone" or "Wet stone" or "Gravel") SurfaceName = surfaceTag;
            foreach (var surface in settings.surfaces)
            {
                if (surface == null || hit.collider.tag != surface.tag) continue;
                SurfaceName = surface.tag;
                Multiplier = surface.multiplier;
                Clips = surface.clips;
                return;
            }
        }
    }
}
