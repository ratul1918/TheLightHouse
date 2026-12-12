using UnityEngine;

namespace TheLightHouse
{
    public sealed class LampBeamVisual : MonoBehaviour
    {
        [SerializeField] Transform beamPivot;
        [SerializeField] Light spotLight;
        [SerializeField] Renderer coneRenderer;
        [SerializeField] SpriteRenderer glowSprite;
        [SerializeField,Min(0f)] float rotationDegreesPerSecond=24f;
        [SerializeField,Min(0f)] float minimumIntensity=.2f;
        [SerializeField,Min(0f)] float maximumIntensity=18f;
        [SerializeField,Min(.1f)] float minimumLength=12f;
        [SerializeField,Min(.1f)] float maximumLength=42f;
        [SerializeField,Range(0f,1f)] float unlitGlow=.05f;
        [SerializeField,Min(.01f)] float responseSpeed=4f;
        [SerializeField] string shaderIntensityProperty="_BeamIntensity";
        [SerializeField] bool startLit=true;
        float targetCharge=1f,displayedCharge=1f;
        MaterialPropertyBlock properties;

        void OnEnable(){GameEvents.FuelChanged+=Fuel;GameEvents.LampChargeChanged+=ChargeChanged;GameEvents.LampStateChanged+=StateChanged;}
        void OnDisable(){GameEvents.FuelChanged-=Fuel;GameEvents.LampChargeChanged-=ChargeChanged;GameEvents.LampStateChanged-=StateChanged;}
        void Awake(){properties=new MaterialPropertyBlock();if(!startLit){targetCharge=0f;displayedCharge=0f;}}
        void ChargeChanged(float value)=>targetCharge=Mathf.Clamp01(value);
        bool burning;
        void Fuel(FuelChangedEvent value)
        {
            if(burning && value.Capacity>0) targetCharge=Mathf.Clamp01(value.Current/value.Capacity);
        }
        void StateChanged(LampStateChangedEvent change)
        {
            burning=change.Current is LampState.FuelLit or LampState.Failing;
            targetCharge=change.IsLit?Mathf.Clamp01(change.IntensityNormalized):0f;
        }
        void Update()
        {
            displayedCharge=Mathf.MoveTowards(displayedCharge,targetCharge,responseSpeed*Time.deltaTime);
            if(beamPivot)beamPivot.Rotate(Vector3.up,rotationDegreesPerSecond*Mathf.Lerp(.2f,1f,displayedCharge)*Time.deltaTime,Space.Self);
            float length=Mathf.Lerp(minimumLength,maximumLength,displayedCharge);
            if(spotLight){spotLight.enabled=displayedCharge>0f;spotLight.intensity=Mathf.Lerp(minimumIntensity,maximumIntensity,displayedCharge);spotLight.range=length;}
            if(coneRenderer)
            {
                coneRenderer.transform.localScale=new Vector3(length,length,length);
                if(properties==null)properties=new MaterialPropertyBlock();
                coneRenderer.GetPropertyBlock(properties);properties.SetFloat(shaderIntensityProperty,displayedCharge);coneRenderer.SetPropertyBlock(properties);
            }
            if(glowSprite){Color color=glowSprite.color;color.a=Mathf.Lerp(unlitGlow,1f,displayedCharge);glowSprite.color=color;}
        }
    }
}
