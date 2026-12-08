using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class HuntingHUDDisplay : MonoBehaviour
    {
        public enum Action { PreviousWeapon, NextWeapon, Backpack, Journal, Map, Settings, Guide, Character, Clock }
        [Serializable] public sealed class Binding { public Button button;public Action action; }
        public Binding[] bindings=Array.Empty<Binding>();
        public event System.Action<Action> Requested;
        public TMP_Text day,healthValue,energyValue,weaponName,goldValue,xpCaption,xpValue,weightValue,weekday;
        public Image healthFill,energyFill,xpFill,weightFill,weapon;
        public GameObject notification,overweight,blocked,minimapFallback;
        public RawImage minimap;
        public AfternoonClockDisplay clock;
        public HuntingHUDMotion motion;
        UnityAction[] listeners;
        static readonly CultureInfo Culture=CultureInfo.GetCultureInfo("vi-VN");
        static float Safe(float v)=>float.IsNaN(v)||float.IsInfinity(v)?0:Mathf.Max(0,v);
        static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        public void BindInputs()
        {
            if(listeners!=null)return;listeners=new UnityAction[bindings.Length];
            for(int i=0;i<bindings.Length;i++)
            {
                var binding=bindings[i];
                if(!binding.button)continue;
                listeners[i]=()=>
                {
                    if(motion && (binding.action==Action.PreviousWeapon || binding.action==Action.NextWeapon))
                        motion.PulseKey(binding.action==Action.NextWeapon);
                    Requested?.Invoke(binding.action);
                };
                binding.button.onClick.AddListener(listeners[i]);
            }
        }
        public void UnbindInputs()
        {
            if(listeners==null)return;for(int i=0;i<listeners.Length;i++)if(bindings[i].button&&listeners[i]!=null)bindings[i].button.onClick.RemoveListener(listeners[i]);listeners=null;
        }
        void OnEnable()=>BindInputs();
        void OnDisable()=>UnbindInputs();
        public void SetVitals(float health,float maxHealth,float energy,float maxEnergy)
        {
            maxHealth=Safe(maxHealth);maxEnergy=Safe(maxEnergy);health=Mathf.Min(Safe(health),maxHealth);energy=Mathf.Min(Safe(energy),maxEnergy);
            float healthRatio=maxHealth>0?health/maxHealth:0;
            float energyRatio=maxEnergy>0?energy/maxEnergy:0;
            if(motion)motion.SetVitals(healthRatio,energyRatio);
            else { healthFill.fillAmount=healthRatio;energyFill.fillAmount=energyRatio; }
            healthValue.text=$"{Mathf.CeilToInt(health)} / {Mathf.CeilToInt(maxHealth)}";energyValue.text=$"{Mathf.CeilToInt(energy)} / {Mathf.CeilToInt(maxEnergy)}";
        }
        public void SetGold(int gold)
        {
            goldValue.text=gold.ToString("N0",Culture);
            if(motion)motion.SetGold(gold);
        }
        public void SetExperience(int level,int current,int next,bool maxLevel=false)
        {
            level=Math.Max(1,level);current=Math.Max(0,current);next=Math.Max(0,next);xpCaption.text="KINH NGHIỆM · CẤP "+level;
            xpValue.text=maxLevel?"MAX":current.ToString("N0",Culture)+" / "+next.ToString("N0",Culture)+" XP";
            float ratio=maxLevel?1:next>0?Mathf.Clamp01(current/(float)next):0;
            if(motion&&motion.xp.fill)motion.SetExperience(ratio,level);
            else xpFill.fillAmount=ratio;
        }
        public void SetLoad(float current,float capacity)
        {
            current=Safe(current);capacity=Safe(capacity);float ratio=capacity>0?current/capacity:0;
            weightValue.text=current.ToString("0.#",Culture)+" / "+(capacity>0?capacity.ToString("0.#",Culture):"-")+" kg";
            if(motion&&motion.load.fill)motion.SetLoad(Mathf.Clamp01(ratio));
            else weightFill.fillAmount=Mathf.Clamp01(ratio);
            weightFill.color=C(ratio>1?"CD735C":ratio>=.9f?"E5B862":"B9A166");weightValue.color=C(ratio>1?"F4A58C":"F2E2BD");overweight.SetActive(ratio>1);
        }
        public void SetWeapon(Sprite icon,string label,bool unavailable=false,float angle=-20)
        {
            bool changed=weapon.sprite!=icon || blocked.activeSelf!=unavailable;
            weapon.sprite=icon;weapon.enabled=icon;weapon.rectTransform.localRotation=Quaternion.Euler(0,0,angle);weaponName.text=label??"";blocked.SetActive(unavailable);
            if(motion)motion.WeaponChanged(changed,icon,unavailable);
        }
        public void SetClock(int number,string weekdayName,float hour)
        {day.text="NGÀY "+Math.Max(1,number);weekday.text=weekdayName??"";clock.SetHour(hour);}
        public void SetMapTexture(Texture texture,Rect uv)
        {minimap.texture=texture;minimap.uvRect=uv;minimap.enabled=texture;minimapFallback.SetActive(!texture);}
        public void SetNotification(bool visible)=>notification.SetActive(visible);
    }
}
