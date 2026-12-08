using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class WeaponWorkshopDisplay : MonoBehaviour
    {
        public enum Operation { Repair, Upgrade }
        [Serializable] public sealed class Material
        {
            public string id,name;public Sprite icon;public int owned,required;
        }
        [Serializable] public sealed class Weapon
        {
            public string id,name,currentStat,nextStat,repairReason,upgradeReason;
            public Sprite icon,nextIcon;
            public int tier=1,maxTier=5,durability,maxDurability,nextMaxDurability,repairCost,upgradeCost,revision;
            public bool owned=true,repairAvailable=true,upgradeAvailable=true;
            public Material[] repairMaterials=Array.Empty<Material>(),upgradeMaterials=Array.Empty<Material>();
        }
        public readonly struct Request
        {
            public readonly int token,revision,expectedTier;public readonly string weaponId;public readonly Operation operation;
            public Request(int token,Weapon w,Operation op){this.token=token;revision=w.revision;expectedTier=w.tier;weaponId=w.id;operation=op;}
        }
        [Serializable] public sealed class TraySlot
        {
            public Button button;public Image icon;public TMP_Text label,tier;public WeaponWorkshopDragItem drag;
        }
        public TraySlot[] tray;
        public Image currentIcon,nextIcon,durabilityFill,dropRim;
        public TMP_Text currentName,nextName,currentTier,nextTier,currentStat,nextStat,durabilityText,nextDurability,coins,status,emptyHint;
        public Button repair,upgrade,close;
        public WindowMotion motion;
        public ActionPopup feedback;
        public WeaponWorkshopCostDisplay repairCosts,upgradeCosts;
        public event Action<Request> OperationRequested;
        public event Action<string> SelectionChanged;
        public event Action CloseRequested;
        Weapon[] weapons=Array.Empty<Weapon>();
        int selected=-1,serial,gold;Request pending;
        bool bound;
        UnityAction[] pickers;
        public bool IsPending { get; private set; }
        public string SelectedWeaponId=>Current?.id;
        public Weapon Current=>selected>=0&&selected<weapons.Length?weapons[selected]:null;
        void OnEnable()=>Bind();
        void Update(){if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();}
        void OnDisable(){Unbind();IsPending=false;if(feedback)feedback.Clear();}
        public void Bind()
        {
            if(bound||tray==null||!repair||!upgrade||!close)return;
            pickers=new UnityAction[tray.Length];
            for(int i=0;i<tray.Length;i++){int index=i;pickers[i]=()=>{if(index<weapons.Length)SelectWeapon(weapons[index].id);};tray[i].button.onClick.AddListener(pickers[i]);}
            repair.onClick.AddListener(Repair);upgrade.onClick.AddListener(Upgrade);close.onClick.AddListener(Close);bound=true;Refresh();
        }
        public void Unbind()
        {
            if(!bound)return;for(int i=0;i<tray.Length;i++)tray[i].button.onClick.RemoveListener(pickers[i]);
            repair.onClick.RemoveListener(Repair);upgrade.onClick.RemoveListener(Upgrade);close.onClick.RemoveListener(Close);bound=false;
        }
        public void SetWeapons(int gold,Weapon[] quotes)
        {
            string keep=SelectedWeaponId;weapons=quotes==null?Array.Empty<Weapon>():(Weapon[])quotes.Clone();
            this.gold=Mathf.Max(0,gold);
            selected=string.IsNullOrEmpty(keep)?-1:Array.FindIndex(weapons,w=>w!=null&&w.id==keep);coins.text=Mathf.Max(0,gold).ToString("N0")+" vàng";Refresh();
        }
        public bool SelectWeapon(string id)
        {
            if(IsPending)return false;
            int index=Array.FindIndex(weapons,w=>w!=null&&w.id==id&&w.owned);
            if(index<0){RejectDrop();return false;}selected=index;Refresh();
            foreach(var costs in new[]{repairCosts,upgradeCosts})if(costs){costs.scroll.StopMovement();costs.content.anchoredPosition=Vector2.zero;}
            feedback.Show("ĐÃ CHỌN "+Current.name.ToUpperInvariant(),"Chọn sửa độ bền hoặc nâng cấp vũ khí.",ActionPopup.Tone.Neutral,Current.icon);
            SelectionChanged?.Invoke(id);return true;
        }
        public void RejectDrop()=>feedback.Show("CHƯA NHẬN VŨ KHÍ","Kéo một vũ khí bạn đang sở hữu vào ô.",ActionPopup.Tone.Warning);
        public void SetDropHighlight(bool active){if(dropRim)dropRim.color=active?new Color32(188,214,137,255):new Color32(147,114,67,255);}
        void Repair()=>RequestOperation(Operation.Repair);
        void Upgrade()=>RequestOperation(Operation.Upgrade);
        public void RequestOperation(Operation op)
        {
            if(IsPending||!Enum.IsDefined(typeof(Operation),op))return;var w=Current;
            bool allowed=w!=null&&w.owned&&(op==Operation.Repair?CanRepair(w):CanUpgrade(w));
            if(!allowed||OperationRequested==null)
            {
                feedback.Show("CHƯA THỂ THỰC HIỆN",w==null?"Chọn vũ khí trước.":op==Operation.Repair?RepairReason(w):UpgradeReason(w),ActionPopup.Tone.Warning,w?.icon);return;
            }
            IsPending=true;pending=new Request(++serial,w,op);Refresh();
            feedback.Show("ĐANG XÁC NHẬN",op==Operation.Repair?"Đang chờ kết quả sửa vũ khí…":"Đang chờ kết quả nâng cấp…",ActionPopup.Tone.Neutral,w.icon);
            OperationRequested.Invoke(pending);
        }
        public bool Resolve(int token,bool accepted,string message)
        {
            if(!IsPending||pending.token!=token)return false;
            IsPending=false;Refresh();
            feedback.Show(accepted?(pending.operation==Operation.Repair?"ĐÃ SỬA VŨ KHÍ":"NÂNG CẤP THÀNH CÔNG"):"CHƯA THỂ THỰC HIỆN",message,accepted?ActionPopup.Tone.Success:ActionPopup.Tone.Warning,Current?.icon);return true;
        }
        static bool Enough(Material[] rows)=>rows==null||Array.TrueForAll(rows,r=>r!=null&&r.owned>=r.required);
        bool CanRepair(Weapon w)=>w.repairAvailable&&w.maxDurability>0&&w.durability<w.maxDurability&&gold>=w.repairCost&&Enough(w.repairMaterials);
        bool CanUpgrade(Weapon w)=>w.upgradeAvailable&&w.tier<w.maxTier&&gold>=w.upgradeCost&&Enough(w.upgradeMaterials);
        string RepairReason(Weapon w)=>w.maxDurability>0&&w.durability>=w.maxDurability?"Vũ khí đã đầy độ bền.":gold<w.repairCost?"Thiếu vàng để sửa vũ khí.":!Enough(w.repairMaterials)?"Thiếu nguyên liệu sửa vũ khí.":string.IsNullOrEmpty(w.repairReason)?"Chưa đủ điều kiện sửa vũ khí.":w.repairReason;
        string UpgradeReason(Weapon w)=>w.tier>=w.maxTier?"Vũ khí đã đạt cấp tối đa.":gold<w.upgradeCost?"Thiếu vàng để nâng cấp.":!Enough(w.upgradeMaterials)?"Thiếu nguyên liệu nâng cấp.":string.IsNullOrEmpty(w.upgradeReason)?"Chưa đủ vàng hoặc nguyên liệu.":w.upgradeReason;
        void Close()
        {
            if(motion.IsClosing)return;
            IsPending=false;motion.Hide(()=>{gameObject.SetActive(false);CloseRequested?.Invoke();});
        }
        public void Refresh()
        {
            if(tray==null||!currentName)return;
            for(int i=0;i<tray.Length;i++)
            {
                bool exists=i<weapons.Length&&weapons[i]!=null;tray[i].button.gameObject.SetActive(exists);
                if(!exists)continue;var w=weapons[i];tray[i].icon.sprite=w.icon;tray[i].icon.enabled=w.icon;tray[i].label.text=w.name;tray[i].tier.text="LV "+w.tier;
                tray[i].button.interactable=!IsPending&&w.owned;tray[i].drag.owner=this;tray[i].drag.weaponId=w.id;
            }
            var value=Current;bool has=value!=null&&value.owned;emptyHint.gameObject.SetActive(!has);
            currentIcon.enabled=has&&value.icon;nextIcon.enabled=has&&value.tier<value.maxTier&&value.nextIcon;
            currentIcon.sprite=has?value.icon:null;nextIcon.sprite=has?value.nextIcon:null;
            currentName.text=has?value.name:"CHƯA CHỌN VŨ KHÍ";currentTier.text=has?"HIỆN TẠI • LV "+value.tier:"Ô VŨ KHÍ";
            nextTier.text=has&&value.tier<value.maxTier?"SAU NÂNG • LV "+(value.tier+1):has?"CẤP TỐI ĐA":"CẤP TIẾP THEO";
            nextName.text=has?(value.tier<value.maxTier?value.name+" +1":"ĐÃ ĐẠT GIỚI HẠN"):"Xem trước sau khi chọn";
            currentStat.text=has?value.currentStat:"";nextStat.text=has?value.nextStat:"";
            int maximum=has?Mathf.Max(0,value.maxDurability):0,now=has?Mathf.Clamp(value.durability,0,maximum):0;
            float fraction=maximum>0?now/(float)maximum:0;durabilityFill.fillAmount=fraction;
            durabilityFill.color=fraction<.25f?new Color32(191,107,80,255):new Color32(157,184,112,255);
            durabilityText.text=has?$"ĐỘ BỀN  {now} / {maximum}":"ĐỘ BỀN  —";
            nextDurability.text=has&&value.tier<value.maxTier?"Độ bền tối đa: "+value.nextMaxDurability:"";
            repair.interactable=has&&!IsPending&&CanRepair(value);upgrade.interactable=has&&!IsPending&&CanUpgrade(value);
            if(repairCosts)repairCosts.Set(gold,has?value.repairCost:0,has?value.repairMaterials:null,has, "Chọn vũ khí trước");
            if(upgradeCosts)upgradeCosts.Set(gold,has?value.upgradeCost:0,has?value.upgradeMaterials:null,has&&value.tier<value.maxTier,has?"Đã đạt cấp tối đa":"Chọn vũ khí trước");
            status.text=IsPending?"Đang chờ xác nhận…":!has?"Kéo vũ khí vào ô hoặc nhấp vũ khí trong khay.":!CanUpgrade(value)?UpgradeReason(value):"Sửa để hồi độ bền.\nNâng cấp để tăng sức mạnh.";
        }
    }
}
