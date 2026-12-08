using System;
using UnityEngine;

namespace MineDemo.UI
{
    public static class GamePreferences
    {
        const string Prefix="MachDa.Settings.";
        public static event Action Changed;
        public static float Volume { get; private set; } = 1;
        public static bool Muted { get; private set; }
        public static bool ShowHubMap { get; private set; } = true;
        public static bool ShowControls { get; private set; }
        public static bool Fullscreen { get; private set; }
        public static bool ReducedMotion => PanelMotion.ReduceMotion;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            Changed=null;
            Volume=Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"Volume",1));
            Muted=PlayerPrefs.GetInt(Prefix+"Mute",0)!=0;
            ShowHubMap=PlayerPrefs.GetInt(Prefix+"HubMap",1)!=0;
            ShowControls=PlayerPrefs.GetInt(Prefix+"Controls",0)!=0;
            PanelMotion.ReduceMotion=PlayerPrefs.GetInt(Prefix+"ReduceMotion",0)!=0;
            AudioListener.volume=Muted?0:Volume;
            Fullscreen=PlayerPrefs.HasKey(Prefix+"Fullscreen")?PlayerPrefs.GetInt(Prefix+"Fullscreen")!=0:Screen.fullScreen;
            if(PlayerPrefs.HasKey(Prefix+"Fullscreen"))Screen.fullScreen=Fullscreen;
        }
        static void Notify()=>Changed?.Invoke();
        public static void Save()=>PlayerPrefs.Save();
        public static void SetVolume(float value)
        {
            Volume=Mathf.Clamp01(value);AudioListener.volume=Muted?0:Volume;
            PlayerPrefs.SetFloat(Prefix+"Volume",Volume);Notify();
        }
        public static void SetMuted(bool value)
        {Muted=value;AudioListener.volume=Muted?0:Volume;PlayerPrefs.SetInt(Prefix+"Mute",value?1:0);Notify();}
        public static void SetReducedMotion(bool value)
        {PanelMotion.ReduceMotion=value;PlayerPrefs.SetInt(Prefix+"ReduceMotion",value?1:0);Notify();}
        public static void SetHubMap(bool value)
        {ShowHubMap=value;PlayerPrefs.SetInt(Prefix+"HubMap",value?1:0);Notify();}
        public static void SetControls(bool value)
        {ShowControls=value;PlayerPrefs.SetInt(Prefix+"Controls",value?1:0);Notify();Save();}
        public static void SetFullscreen(bool value)
        {Fullscreen=value;Screen.fullScreen=value;PlayerPrefs.SetInt(Prefix+"Fullscreen",value?1:0);Notify();}
    }
}
