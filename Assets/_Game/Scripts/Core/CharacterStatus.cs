using System;
using UnityEngine;

namespace MineDemo.Progression
{
    public sealed class CharacterStatus
    {
        public string Name { get; }
        public float MaxHealth { get; private set; }
        public float MaxStamina { get; private set; }
        public float Health { get; private set; }
        public float Stamina { get; private set; }
        public event Action Changed;
        public CharacterStatus(string name,float health,float stamina)
        {
            if(string.IsNullOrWhiteSpace(name)||!Valid(health)||!Valid(stamina)||health<=0||stamina<=0)throw new ArgumentException("Configure a name and positive finite character maxima.");
            Name=name;Health=MaxHealth=health;Stamina=MaxStamina=stamina;
        }
        static bool Valid(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        public bool SetHealth(float value)
        {
            if(!Valid(value))return false;value=Mathf.Clamp(value,0,MaxHealth);
            if(Mathf.Approximately(value,Health))return false;Health=value;Changed?.Invoke();return true;
        }
        public bool SetStamina(float value)
        {
            if(!Valid(value))return false;value=Mathf.Clamp(value,0,MaxStamina);
            if(Mathf.Approximately(value,Stamina))return false;Stamina=value;Changed?.Invoke();return true;
        }
        public void SetMaxima(float health,float stamina)
        {
            if(!Valid(health)||!Valid(stamina)||health<=0||stamina<=0)return;
            float dh=health-MaxHealth,ds=stamina-MaxStamina;if(Mathf.Approximately(dh,0)&&Mathf.Approximately(ds,0))return;
            MaxHealth=health;MaxStamina=stamina;
            Health=Mathf.Clamp(Health+Mathf.Max(0,dh),0,MaxHealth);Stamina=Mathf.Clamp(Stamina+Mathf.Max(0,ds),0,MaxStamina);
            Changed?.Invoke();
        }
    }
}
