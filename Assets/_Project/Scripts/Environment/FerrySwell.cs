using UnityEngine;

namespace TheLightHouse
{
    internal static class FerrySwell
    {
        static readonly int SeaState = Shader.PropertyToID("_CampaignSeaState");
        // Match HarrowSea.GerstnerWave at the keel. The hull filters short capillary waves.
        static Vector3 Sample(Vector3 p, float time, Vector2 axis, float length, float speed, float weight)
        {
            float k = 2 * Mathf.PI / length;
            Vector2 d = axis.normalized;
            float phase = k * (p.x*d.x + p.z*d.y - time * Mathf.Sqrt(9.8f/k)*speed);
            return new Vector3(d.x,0,d.y) * (Mathf.Cos(phase)*weight) +
                Vector3.up * (Mathf.Sin(phase)*weight/k);
        }

        internal static void Float(Transform hull, Vector3 point, Quaternion heading, float weight,
            float maximumHeave, float maximumRoll, Material surface)
        {
            Vector3 field = Field(point,surface);
            Vector3 slope = Quaternion.Inverse(heading) * field;
            point.y += weight * Mathf.Clamp(field.y,-maximumHeave,maximumHeave);
            float Lean(float gradient) => weight * Mathf.Clamp(Mathf.Atan(gradient)*Mathf.Rad2Deg,-maximumRoll,maximumRoll);
            hull.SetPositionAndRotation(point,heading * Quaternion.Euler(-Lean(slope.z),0,Lean(slope.x)));
        }

        internal static Vector3 Field(Vector3 point, Material surface)
        {
            float amplitude = surface ? surface.GetFloat("_WaveHeight") : .13f;
            float time = Time.time * (surface ? surface.GetFloat("_WaveSpeed") : 1.05f);
            float inlet = Mathf.InverseLerp(7,18,Vector2.Distance(new(point.x,point.z),new(-4,-30)));
            float shelter = Mathf.SmoothStep(surface ? surface.GetFloat("_Shelter") : .22f,1,inlet);
            Vector3 field = Sample(point,time,new(.82f,.48f),24,.82f,.70f)
                          + Sample(point,time,new(-.52f,.85f),14,1.05f,.40f)
                          + Sample(point,time,new(.38f,-.92f),6,1.35f,.20f);
            field *= amplitude * (1 + Shader.GetGlobalFloat(SeaState)) * shelter;
            return field;
        }
    }
}
