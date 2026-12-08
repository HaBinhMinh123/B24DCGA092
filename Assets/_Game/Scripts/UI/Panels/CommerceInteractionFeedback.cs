using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class CommerceInteractionFeedback : MonoBehaviour
    {
        public CommercePanelDisplay view;
        public ActionPopup notification;
        Vector2 quantityHome;float tick=100;bool captured,awaiting;string before,beforeCoins;
        void OnEnable(){Capture();awaiting=false;tick=100;}
        void OnDisable(){awaiting=false;tick=100;if(captured&&view.quantityText)view.quantityText.rectTransform.anchoredPosition=quantityHome;if(notification)notification.Clear();}
        void Capture(){if(!captured&&view&&view.quantityText){quantityHome=view.quantityText.rectTransform.anchoredPosition;captured=true;}}
        void Update(){Advance(Time.unscaledDeltaTime);ObserveStatus();}
        public void Selection()
        {
            if(awaiting||!notification||view.items==null||view.items.Length==0)return;
            var item=view.items[view.SelectedIndex];notification.Show("ĐÃ CHỌN "+item.name.ToUpperInvariant(),item.status,ActionPopup.Tone.Neutral,item.icon);
        }
        public void QuantityChanged(){Capture();tick=0;}
        public void Requested()
        {
            before=view.statusText.text;beforeCoins=view.coinsText.text;awaiting=true;
            notification.Show("ĐANG XÁC NHẬN",view.selling?"Đã gửi yêu cầu bán vật phẩm.":"Đã gửi yêu cầu mua vật phẩm.");
        }
        public void ObserveStatus()
        {
            if(!awaiting||!view.statusText||view.statusText.text==before&&view.coinsText.text==beforeCoins)return;
            awaiting=false;notification.Show("PHẢN HỒI GIAO DỊCH",view.statusText.text);
        }
        public void Resolve(bool accepted,string message)
        {
            awaiting=false;notification.Show(accepted?(view.selling?"BÁN THÀNH CÔNG":"MUA THÀNH CÔNG"):"CHƯA THỂ GIAO DỊCH",message,accepted?ActionPopup.Tone.Success:ActionPopup.Tone.Warning);
        }
        public void Advance(float dt)
        {
            if(dt<0||!float.IsFinite(dt))return;Capture();tick=Mathf.Min(100,tick+dt);
            if(captured)view.quantityText.rectTransform.anchoredPosition=quantityHome+(MineDemo.UI.PanelMotion.ReduceMotion?Vector2.zero:new Vector2(0,Mathf.Round(Mathf.Sin(Mathf.Clamp01(tick/.24f)*Mathf.PI)*3)));
        }
    }
}
