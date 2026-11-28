using System;
using UnityEngine;

namespace PirateLegends.World
{
    [ExecuteAlways]
    public sealed class IslandLightRig : MonoBehaviour
    {
        [Serializable] public sealed class Lamp
        {
            public Light light; public Renderer bulb; public int emissionSlot=-1;
            public float intensity=2.8f; public bool shadows;
            [NonSerialized] public MaterialPropertyBlock block;
        }
        [SerializeField] private OceanWeather weather;
        [SerializeField] private Lamp[] lamps=Array.Empty<Lamp>();
        [SerializeField,Range(2,16)] private int maxActiveLights=8;
        [SerializeField] private float lightDistance=75;
        private Camera view;
        private void LateUpdate()
        {
            if (!view) view=Camera.main;
            RefreshForCamera(view?view.transform.position:transform.position);
        }
        public void RefreshForCamera(Vector3 position)
        {
            if (!weather) return;
            float night=weather.NightAmount;int shadowCount=0;
            foreach(var lamp in lamps)
            {
                if (!lamp.light) continue;
                float distance=(lamp.light.transform.position-position).sqrMagnitude;int closer=0;
                if (Application.isPlaying) foreach(var other in lamps)
                    if(other!=lamp&&other.light&&(other.light.transform.position-position).sqrMagnitude<distance)closer++;
                lamp.light.enabled=(!Application.isPlaying||closer<maxActiveLights&&distance<lightDistance*lightDistance)&&(night>.02f||distance<100);
                float phase=lamp.light.transform.position.x*.73f+lamp.light.transform.position.z*.37f;
                float flicker=1+.045f*Mathf.Sin(Time.realtimeSinceStartup*8.3f+phase)+.025f*Mathf.Sin(Time.realtimeSinceStartup*13.7f+phase);
                lamp.light.intensity=lamp.intensity*Mathf.Lerp(.10f,1,night)*flicker;
                bool shadow=lamp.shadows&&lamp.light.enabled&&distance<22*22&&shadowCount<2;
                lamp.light.shadows=shadow?LightShadows.Soft:LightShadows.None;if(shadow)shadowCount++;
                if(lamp.bulb&&lamp.emissionSlot>=0)
                {
                    if(lamp.block==null)lamp.block=new MaterialPropertyBlock();
                    lamp.block.SetColor("_EmissionColor",new Color(1,.31f,.035f)*Mathf.Lerp(1.4f,4.8f,night));
                    lamp.bulb.SetPropertyBlock(lamp.block,lamp.emissionSlot);
                }
            }
        }
    }
}
