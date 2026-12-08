using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class TimeSkipConfirmationDisplay : MonoBehaviour
    {
        public TMP_Text nowLabel,targetLabel,targetCaption,waitLabel,message,cancelLabel;
        public Button confirm,cancel,close;
        public Image nowIcon,targetIcon,waitPlate;
        public Sprite sun,moon;
        public ItemDetailMotion motion;
        public bool CanConfirm { get; private set; }
        public int TargetMinute { get; private set; }=-1;
        public bool IsPending { get; private set; }
        public event Action<int> ConfirmRequested;
        public event Action CancelRequested;
        bool bound;
        int version;
        public void Bind()
        {
            if(bound)return;bound=true;confirm.onClick.AddListener(Confirm);cancel.onClick.AddListener(Cancel);close.onClick.AddListener(Cancel);
        }
        void OnEnable()=>Bind();
        void OnDisable()
        {
            if(bound){confirm.onClick.RemoveListener(Confirm);cancel.onClick.RemoveListener(Cancel);close.onClick.RemoveListener(Cancel);}
            bound=false;IsPending=false;version++;
        }
        static string Clock(int minute)=>$"{minute/60:00}:{minute%60:00}";
        static bool Night(int minute)=>minute<6*60||minute>=18*60;
        public void SetState(int currentMinute,int targetMinute,bool serving=false)
        {
            version++;IsPending=false;int current=Mathf.Clamp(currentMinute,0,1439);
            CanConfirm=!serving&&targetMinute>current&&targetMinute<=1439;
            TargetMinute=CanConfirm?targetMinute:-1;
            nowLabel.text=Clock(current);nowIcon.sprite=Night(current)?moon:sun;
            targetIcon.sprite=CanConfirm&&Night(targetMinute)?moon:sun;targetIcon.color=CanConfirm?Color.white:new Color(1,1,1,.35f);
            targetLabel.text=CanConfirm?Clock(targetMinute):"--:--";
            targetCaption.text=CanConfirm?"CHUYỂN TỚI":serving?"CHƯA THỂ CHUYỂN":"HẾT MỐC HÔM NAY";
            if(CanConfirm)
            {
                int delta=targetMinute-current;waitLabel.text=delta>=60?$"Chờ thêm {delta/60} giờ {delta%60:00} phút":$"Chờ thêm {delta} phút";
                message.text="Bỏ qua khoảng thời gian còn lại?";waitPlate.color=new Color32(49,62,39,255);
            }
            else
            {
                waitLabel.text=serving?"ĐANG TRONG CA PHỤC VỤ":"KHÔNG CÒN MỐC CHUYỂN GIỜ";
                message.text=serving?"Hoàn thành ca phục vụ trước khi bỏ qua thời gian.":"Về nhà ngủ để bắt đầu ngày mới.";
                waitPlate.color=new Color32(73,49,35,255);
            }
            confirm.gameObject.SetActive(CanConfirm);confirm.interactable=CanConfirm;
            cancelLabel.text=CanConfirm?"ĐỂ SAU":"ĐÓNG";
            var cancelRect=(RectTransform)cancel.transform;cancelRect.anchoredPosition=new Vector2(CanConfirm?112:0,-132);
            if(motion&&motion.IsClosing&&gameObject.activeInHierarchy)motion.Show();
        }
        public void Confirm()
        {
            if(!CanConfirm||IsPending||!gameObject.activeInHierarchy)return;
            IsPending=true;confirm.interactable=false;int token=version,target=TargetMinute;
            motion.Hide(()=>{if(token!=version)return;ConfirmRequested?.Invoke(target);});
        }
        public void Cancel()
        {
            if(IsPending||!gameObject.activeInHierarchy)return;
            IsPending=true;int token=version;
            motion.Hide(()=>{if(token!=version)return;CancelRequested?.Invoke();});
        }
    }
}
