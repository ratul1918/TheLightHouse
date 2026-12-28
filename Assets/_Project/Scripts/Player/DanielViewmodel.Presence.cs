using UnityEngine;

namespace TheLightHouse
{
    public sealed partial class DanielViewmodel
    {
        [SerializeField, Range(.08f,.35f)] float releaseDuration=.16f;
        [SerializeField, Range(.06f,.2f)] float raiseSeconds=.12f;
        float unfold;

        enum Hold { Relaxed, Torch, Haft, Support, Key, Door, Can, Radio, Fuse, Crank, Paper }

        static Hold Shape(DanielCue cue) => cue switch
        {
            DanielCue.KeyInsert or DanielCue.KeyTurn or DanielCue.PadlockTurn => Hold.Key,
            DanielCue.FuseInsert or DanielCue.FuseRemove => Hold.Fuse,
            DanielCue.DoorOpen => Hold.Door,
            DanielCue.RadioTune => Hold.Radio,
            DanielCue.FuelPour => Hold.Can,
            DanielCue.HandCrank => Hold.Crank,
            DanielCue.JournalInspect or DanielCue.ItemInspect => Hold.Paper,
            _ => Hold.Relaxed
        };

        // Additional flexion from the scanned, already curled bind pose. Components are MCP, PIP and DIP.
        static Quaternion FingerTurn(Hold shape, Grip grip, int joint, float curl, float side)
        {
            int digit=joint/3, segment=joint%3;
            float t=Mathf.Clamp01(curl/.8f);
            // The scan has a deeply bent little finger and a straighter middle finger.
            // Fit each pad to the barrel or haft in the palm plane before applying draw weight.
            if (shape is Hold.Torch or Hold.Haft or Hold.Support or Hold.Crank)
            {
                bool barrel=shape is Hold.Torch or Hold.Crank;
                t=Mathf.Clamp01(curl/(barrel ? .75f : .84f));
                if (digit==0)
                {
                    float pitch=segment==0 ? (barrel ? 10 : 13) : 5;
                    Vector3 yawAngles=shape==Hold.Crank ? new(29,26,16) : barrel ? new(23,23,16) : new(21,23,17);
                    return Quaternion.Euler(pitch*t,yawAngles[segment]*side*t,segment==0 ? 13*t*side : 0);
                }
                Vector4 angles=digit switch
                {
                    1 => barrel ? new(27,42,22,-12) : new(21,39,22,-10),
                    2 => barrel ? new(52,28,17,-10) : new(48,27,14,-13),
                    3 => barrel ? new(35,30,16,-18) : new(30,30,17,-20),
                    _ => barrel ? new(-6,45,26,-17) : new(-10,42,27,-16)
                };
                if(shape==Hold.Crank)
                {
                    // The dynamo knob is narrower than the torch barrel.
                    angles.x+=digit==4 ? 1 : 4;
                    angles.y+=digit==4 ? 5 : digit==1 ? 9 : 10;
                    angles.z+=digit==1 ? 3 : 5;
                }
                return Quaternion.Euler(Mathf.Lerp(-8,angles[segment],t),segment==0 ? side*angles.w*t : 0,0);
            }
            bool pinch=grip==Grip.Pinch || shape==Hold.Paper;
            if (digit==0)
            {
                float opposition=pinch ? 1.4f : 1f;
                float yaw=new Vector3(21,18,13)[segment]*side*t*opposition;
                return Quaternion.Euler((segment==0 ? 18 : 5)*t,yaw,segment==0 ? 13*t*side : 0);
            }
            Vector3 flex=shape switch
            {
                Hold.Door => new(20,36,16),
                Hold.Can => new(22,43,21),
                Hold.Key => new(19,24,12),
                Hold.Radio => new(12,27,14),
                Hold.Fuse => new(16,30,15),
                Hold.Paper => new(5,6,3),
                _ => new(23,29,15)
            };
            if (digit==1 && grip==Grip.Index) t=0;
            float bend=Mathf.Lerp(new Vector3(-10,-19,-8)[segment],flex[segment],t);
            float spread=segment==0 ? (digit==1 && pinch ? -18 : -9)*side*t : 0;
            return Quaternion.Euler(bend,spread,0);
        }
    }
}
