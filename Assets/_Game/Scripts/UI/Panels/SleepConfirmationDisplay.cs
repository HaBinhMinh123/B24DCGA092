using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class SleepConfirmationDisplay : MonoBehaviour
    {
        public TMP_Text message,wakeDay;
        public Button sleep,later,close;
        public event Action SleepRequested,CancelRequested;
        void OnEnable(){sleep.onClick.AddListener(Confirm);later.onClick.AddListener(Cancel);close.onClick.AddListener(Cancel);}
        void OnDisable(){sleep.onClick.RemoveListener(Confirm);later.onClick.RemoveListener(Cancel);close.onClick.RemoveListener(Cancel);}
        void Confirm()=>WindowMotion.CloseView(gameObject,()=>SleepRequested?.Invoke());void Cancel()=>WindowMotion.CloseView(gameObject,()=>CancelRequested?.Invoke());
        public void SetWakeDay(int day){wakeDay.text="SÁNG NGÀY "+day;message.text="Nghỉ lại đêm nay?\nBạn sẽ thức dậy vào sáng ngày "+day+" với máu và thể lực hồi đầy.";}
    }
}
