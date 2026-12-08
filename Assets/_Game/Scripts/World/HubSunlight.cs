using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MineDemo.World
{
    [ExecuteAlways,DisallowMultipleComponent]
    public sealed class HubSunlight : MonoBehaviour
    {
        [Serializable] public sealed class Caster
        {
            public SpriteRenderer source,contact;
            public Transform feet;
            public ShadowCaster2D realtimeCaster;
            public Vector2 contactSize=new Vector2(1,.3f);
            public Transform lean;
            public SpriteRenderer silhouette;
        }
        [SerializeField] private Caster[] casters=Array.Empty<Caster>();
        [SerializeField] private Light2D realtimeSun;
        [SerializeField] private Camera sceneCamera;
        [SerializeField] private SpriteRenderer atmosphere;
        [SerializeField,Range(.2f,.9f)] private float lowSunAmbientFraction=.58f;
        [SerializeField,Range(.2f,.9f)] private float noonAmbientFraction=.68f;
        [SerializeField,Range(0,1)] private float lowSunShadow=.94f,noonShadow=.82f;
        [SerializeField,Range(0,.15f)] private float lowSunSoftness=.012f,noonSoftness=.025f;
        [SerializeField,Range(.1f,2)] private float lowSunLength=1.15f,noonLength=.25f;
        [SerializeField,Range(0,.05f)] private float glowStrength=.008f,rayStrength=.005f;
        [Header("Silhouette shadows")]
        [SerializeField,Range(0,1)] private float silhouetteOpacity=.3f;
        [Tooltip("Sideways lean of the shadow per unit of height: morning (sun in the east) and evening.")]
        [SerializeField,Range(0,2)] private float silhouetteLean=.8f;
        [Tooltip("Shadow length per unit of height: low sun and noon.")]
        [SerializeField,Range(.05f,1.5f)] private float silhouetteLowSun=.62f,silhouetteNoon=.3f;
        [Tooltip("Casters farther than this outside the camera view are switched off (large maps). 0 = never cull.")]
        [SerializeField,Min(0)] private float cullMargin=10;
        private MaterialPropertyBlock properties;
        private float hour=8,daylight,altitude;
        public float AmbientFraction=>Mathf.Lerp(1,Mathf.Lerp(lowSunAmbientFraction,noonAmbientFraction,altitude),daylight);
        public float SunIntensity=>realtimeSun!=null&&realtimeSun.enabled?realtimeSun.intensity:0;
        public float ShadowOpacity=>realtimeSun!=null?realtimeSun.shadowIntensity*daylight:0;
        public int CasterCount=>casters.Length;
        public Light2D RealtimeSun=>realtimeSun;
        public float ShadowLengthScale=>Mathf.Lerp(lowSunLength,noonLength,altitude);
        public Color AmbientColor(Color authored)=>Color.Lerp(authored,new Color(.76f,.85f,1),daylight*.20f);
        private void OnEnable(){properties??=new MaterialPropertyBlock();ApplyHour(hour);}
        public void ApplyHour(float value)
        {
            hour=Mathf.Repeat(value,24);float t=Mathf.InverseLerp(6,18,hour);altitude=Mathf.Sin(t*Mathf.PI);
            daylight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.5f,7,hour))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(17.7f,19.2f,hour)));
            Shader.SetGlobalFloat("_HubSunLength",ShadowLengthScale);
            if(realtimeSun!=null)
            {
                realtimeSun.transform.localPosition=new Vector3(Mathf.Lerp(36,-36,t),20+altitude*22,0);
                realtimeSun.enabled=daylight>.001f;realtimeSun.shadowsEnabled=true;
                realtimeSun.shadowIntensity=Mathf.Lerp(lowSunShadow,noonShadow,altitude);
                realtimeSun.shadowSoftness=Mathf.Lerp(lowSunSoftness,noonSoftness,altitude);
            }
            UpdateCasters();UpdateAtmosphere();
        }
        public void SetLighting(Color color,float authoredIntensity)
        {
            if(realtimeSun==null)return;
            realtimeSun.color=Color.Lerp(color,new Color(1,.94f,.83f),.12f);
            realtimeSun.intensity=authoredIntensity*(1-AmbientFraction);
        }
        public void RefreshVisuals()
        {
            ApplyHour(hour);foreach(var caster in casters)if(caster.realtimeCaster!=null&&caster.realtimeCaster.enabled)caster.realtimeCaster.Update();
            if(realtimeSun!=null)realtimeSun.SendMessage("LateUpdate",SendMessageOptions.DontRequireReceiver);
        }
        private void LateUpdate(){UpdateCasters();UpdateAtmosphere();}
        private void UpdateCasters()
        {
            bool cull=Application.isPlaying&&cullMargin>0&&sceneCamera!=null&&sceneCamera.orthographic;
            var view=default(Rect);
            if(cull){float h=sceneCamera.orthographicSize+cullMargin,w=sceneCamera.orthographicSize*sceneCamera.aspect+cullMargin;var c=sceneCamera.transform.position;view=Rect.MinMaxRect(c.x-w,c.y-h,c.x+w,c.y+h);}
            float sunX=Mathf.InverseLerp(6,18,hour);
            Lean(silhouetteLean*Mathf.Lerp(-1,1,sunX),Mathf.Lerp(silhouetteLowSun,silhouetteNoon,altitude),out float outer,out var scale2,out float inner);
            var shade=new Color(.05f,.07f,.10f,silhouetteOpacity*daylight);
            foreach(var caster in casters)
            {
                if(caster.source==null||caster.feet==null)continue;
                bool active=caster.source.enabled&&caster.source.gameObject.activeInHierarchy&&(!cull||view.Contains(caster.feet.position));
                if(caster.realtimeCaster!=null)
                {
                    caster.realtimeCaster.enabled=active&&daylight>.001f;
                    caster.realtimeCaster.transform.SetPositionAndRotation(caster.feet.position,caster.feet.rotation);
                    var scale=caster.feet.lossyScale;scale.z=Mathf.Clamp(caster.source.bounds.size.y*.68f,.25f,5);
                    caster.realtimeCaster.transform.localScale=scale;
                }
                if(caster.contact!=null)
                {
                    caster.contact.enabled=active;caster.contact.transform.position=caster.feet.position+Vector3.up*.04f;
                    caster.contact.transform.localScale=new Vector3(caster.contactSize.x,caster.contactSize.y,1);caster.contact.color=new Color(.08f,.10f,.12f,Mathf.Lerp(.08f,.19f,daylight));
                }
                if(caster.silhouette!=null&&caster.lean!=null)
                {
                    bool on=active&&daylight>.001f;caster.silhouette.enabled=on;if(!on)continue;
                    caster.lean.SetPositionAndRotation(caster.feet.position,Quaternion.Euler(0,0,outer));
                    var middle=caster.lean.GetChild(0);middle.localScale=new Vector3(scale2.x,scale2.y,1);
                    middle.GetChild(0).localRotation=Quaternion.Euler(0,0,inner);
                    caster.silhouette.color=shade;
                    if(caster.silhouette.sprite!=caster.source.sprite)caster.silhouette.sprite=caster.source.sprite;
                    if(caster.silhouette.flipX!=caster.source.flipX)caster.silhouette.flipX=caster.source.flipX;
                }
            }
        }

        private static void Lean(float lean,float length,out float outer,out Vector2 scale,out float inner)
        {
            float e=(1+length)*.5f,f=(1-length)*.5f,g=lean*.5f,h=-lean*.5f;
            float q=Mathf.Sqrt(e*e+h*h),r=Mathf.Sqrt(f*f+g*g);
            float a1=Mathf.Atan2(g,f),a2=Mathf.Atan2(h,e);
            scale=new Vector2(q+r,q-r);
            outer=(a2+a1)*.5f*Mathf.Rad2Deg;inner=(a2-a1)*.5f*Mathf.Rad2Deg;
        }
        private void UpdateAtmosphere()
        {
            if(atmosphere==null||sceneCamera==null)return;properties??=new MaterialPropertyBlock();
            atmosphere.enabled=daylight>.001f;if(!atmosphere.enabled)return;
            atmosphere.transform.position=new Vector3(sceneCamera.transform.position.x,sceneCamera.transform.position.y,0);atmosphere.transform.localScale=new Vector3(sceneCamera.orthographicSize*2*sceneCamera.aspect,sceneCamera.orthographicSize*2,1);
            properties.Clear();properties.SetVector("_Sun",new Vector4(Mathf.Lerp(1.12f,-.12f,Mathf.InverseLerp(6,18,hour)),1.12f,daylight,sceneCamera.aspect));properties.SetColor("_SunColor",Color.Lerp(new Color(1,.74f,.48f),new Color(1,.95f,.82f),altitude));properties.SetFloat("_Glow",glowStrength);properties.SetFloat("_Rays",rayStrength);atmosphere.SetPropertyBlock(properties);
        }
        private void OnDisable()
        {Shader.SetGlobalFloat("_HubSunLength",0);if(realtimeSun!=null)realtimeSun.enabled=false;if(atmosphere!=null)atmosphere.enabled=false;foreach(var caster in casters){if(caster.realtimeCaster!=null)caster.realtimeCaster.enabled=false;if(caster.contact!=null)caster.contact.enabled=false;if(caster.silhouette!=null)caster.silhouette.enabled=false;}}
    }
}
