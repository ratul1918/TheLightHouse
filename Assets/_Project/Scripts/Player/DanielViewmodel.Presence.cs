using UnityEngine;

namespace TheLightHouse
{
    public sealed partial class DanielViewmodel
    {
        [SerializeField, Range(.08f,.35f)] float releaseDuration=.16f;
        [SerializeField, Range(.06f,.2f)] float raiseSeconds=.12f;
        float unfold;

        // The source rig stores three joints per digit, thumb first.
        static float JointLimit(Grip grip, int joint)
        {
            int finger = joint / 3;
            int segment = joint % 3;
            if (grip == Grip.Axe)
                return finger == 0 ? 30f : segment switch { 0 => 67f, 1 => 78f, _ => 52f };
            if (finger == 0)
                return segment switch { 0 => grip == Grip.Pinch ? 39f : 30f, 1 => 26f, _ => 18f };
            if (grip == Grip.Pinch && finger == 1)
                return segment switch { 0 => 48f, 1 => 68f, _ => 38f };
            float closure = segment switch { 0 => 51f, 1 => 69f, _ => 36f };
            return closure * (grip == Grip.Pinch ? .68f : .94f + .04f * (finger - 1));
        }
    }
}
