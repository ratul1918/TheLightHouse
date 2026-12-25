using UnityEngine;

namespace TheLightHouse
{
    // The built-in text shader renders both faces. Only present lettering from the approach.
    internal sealed class EntranceLettering : MonoBehaviour
    {
        Renderer letters;
        Camera eye;
        void Awake()=>letters=GetComponent<Renderer>();
        void LateUpdate()
        {
            if(!eye || !eye.isActiveAndEnabled)eye=Camera.main;
            if(eye)letters.enabled=Vector3.Dot(eye.transform.position-transform.position,transform.forward)<0;
        }
    }
}
