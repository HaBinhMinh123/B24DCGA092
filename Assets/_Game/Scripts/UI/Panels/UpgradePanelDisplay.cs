using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class UpgradePanelDisplay : MonoBehaviour
    {
        public Button[] categoryButtons;
        public Button purchase,close;
        public Image currentIcon,nextIcon;
        public TMP_Text currentName,nextName,currentStat,nextStat,price,status,coins,currentTier,nextTier;
        public RectTransform costContent,costRowTemplate;
        public Image[] currentTierPips,nextTierPips;
        public void SetTierLevels(int current,int next)
        {
            if(currentTier)currentTier.text="HIỆN TẠI · LV "+current;
            if(nextTier)nextTier.text=next>0?"SAU NÂNG CẤP · LV "+next:"CẤP TỐI ĐA";
            for(int i=0;currentTierPips!=null&&i<currentTierPips.Length;i++)currentTierPips[i].color=i<current?new Color(.85f,.72f,.45f):new Color(.35f,.31f,.22f);
            for(int i=0;nextTierPips!=null&&i<nextTierPips.Length;i++)nextTierPips[i].color=i<next?new Color(.77f,.86f,.55f):new Color(.35f,.31f,.22f);
        }
        public event Action<int> CategoryRequested;
        public event Action UpgradeRequested,CloseRequested;
        UnityAction[] actions;
        void OnEnable(){actions=new UnityAction[categoryButtons.Length];for(int i=0;i<actions.Length;i++){int index=i;actions[i]=()=>CategoryRequested?.Invoke(index);categoryButtons[i].onClick.AddListener(actions[i]);}purchase.onClick.AddListener(Purchase);close.onClick.AddListener(Close);}
        void OnDisable(){if(actions!=null)for(int i=0;i<actions.Length;i++)categoryButtons[i].onClick.RemoveListener(actions[i]);purchase.onClick.RemoveListener(Purchase);close.onClick.RemoveListener(Close);}
        void Purchase(){if(purchase.interactable)UpgradeRequested?.Invoke();}void Close()=>WindowMotion.CloseView(gameObject,()=>CloseRequested?.Invoke());
        public void SetStatus(string message,bool available){status.text=message;purchase.interactable=available;}
    }
}
