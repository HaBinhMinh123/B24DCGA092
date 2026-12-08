using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class RestaurantShiftDisplay : MonoBehaviour
    {
        public enum Phase { Closed, Open, Closing, Summary }
        public TMP_Text countdown,units,stateTitle,stateDescription,servedValue,incomeValue;
        public Image fill,warningBorder;
        public Phase CurrentPhase{get;private set;}
        public float Remaining01{get;private set;}
        public bool IsUrgent{get;private set;}
        float visualTime;
        Color warning;
        static readonly CultureInfo Vietnamese=CultureInfo.GetCultureInfo("vi-VN");
        static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        public void SetSnapshot(Phase phase,float secondsLeft,float totalSeconds,int served,int income,int guestsRemaining=-1)
        {
            CurrentPhase=Enum.IsDefined(typeof(Phase),phase)?phase:Phase.Closed;
            bool finite=!float.IsNaN(secondsLeft)&&!float.IsInfinity(secondsLeft)&&!float.IsNaN(totalSeconds)&&!float.IsInfinity(totalSeconds)&&totalSeconds>0;
            float remaining=finite?Mathf.Clamp(secondsLeft,0,totalSeconds):0;
            bool running=CurrentPhase==Phase.Open;
            Remaining01=running&&finite?Mathf.Clamp01(remaining/totalSeconds):0;fill.fillAmount=Remaining01;
            IsUrgent=running&&finite&&remaining<=Mathf.Max(10,totalSeconds*.2f);
            bool critical=IsUrgent&&remaining<=10;
            warning=C(critical?"E78A72":"E5BA65");
            int seconds=Mathf.CeilToInt(Mathf.Clamp(remaining,0,5999));
            countdown.text=CurrentPhase==Phase.Closed||running&&!finite?"--:--":running?$"{seconds/60:00}:{seconds%60:00}":"00:00";
            countdown.color=C(CurrentPhase==Phase.Closing||critical?"F2A08A":IsUrgent?"F4D68C":CurrentPhase==Phase.Closed?"A99A83":"FFF0CE");
            units.text="phút : giây";fill.color=C(critical?"CE705A":IsUrgent?"DDB362":"93B76C");
            switch(CurrentPhase)
            {
                case Phase.Open:stateTitle.text=IsUrgent?"SẮP HẾT GIỜ":"ĐANG MỞ CỬA";stateTitle.color=C(IsUrgent?critical?"F2A08A":"F4D68C":"C6DFA3");stateDescription.text="Đang phục vụ\nVẫn nhận khách mới";break;
                case Phase.Closing:stateTitle.text="HẾT GIỜ";stateTitle.color=C("F2A08A");stateDescription.text=(guestsRemaining>0?$"Phục vụ nốt {guestsRemaining} khách":guestsRemaining==0?"Đang hoàn tất ca":"Phục vụ nốt khách")+"\nKhông nhận khách mới";break;
                case Phase.Summary:stateTitle.text="KẾT THÚC CA";stateTitle.color=C("E9CB8E");stateDescription.text="Đã hoàn tất phục vụ\nXem sổ tổng kết";break;
                default:stateTitle.text="ĐÓNG CỬA";stateTitle.color=C("BBAA91");stateDescription.text="Chọn thực đơn tại quầy\nđể bắt đầu ca mới";break;
            }
            servedValue.text=Math.Max(0,served).ToString("N0",Vietnamese)+" khách";
            incomeValue.text="+"+Math.Max(0,income).ToString("N0",Vietnamese)+" vàng";
            Sample();
        }
        void Update()=>Advance(Time.unscaledDeltaTime);
        public void Advance(float delta){if(delta<0||float.IsNaN(delta)||float.IsInfinity(delta))return;visualTime+=delta;Sample();}
        void Sample()
        {
            if(!warningBorder)return;warningBorder.enabled=IsUrgent;
            float alpha=MineDemo.UI.PanelMotion.ReduceMotion?.55f:.48f+.18f*Mathf.Sin(visualTime*4);
            warningBorder.color=new Color(warning.r,warning.g,warning.b,alpha);
        }
    }
}
