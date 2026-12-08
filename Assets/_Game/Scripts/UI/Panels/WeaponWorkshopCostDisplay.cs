using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class WeaponWorkshopCostDisplay : MonoBehaviour
    {
        [Serializable] public sealed class Row
        {
            public RectTransform root;public Image icon;public TMP_Text label,quantity;
        }
        public TMP_Text price,wallet,hint,empty;
        public RectTransform content;
        public ScrollRect scroll;
        public Row template;
        readonly List<Row> rows=new List<Row>();
        public int VisibleRows=>rows.FindAll(r=>r.root.gameObject.activeSelf).Count;
        public void Set(int gold,int cost,WeaponWorkshopDisplay.Material[] materials,bool visible,string inactive)
        {
            price.text=visible?Mathf.Max(0,cost).ToString("N0")+" VÀNG":"—";
            price.color=visible&&gold<cost?new Color32(231,153,119,255):new Color32(234,199,120,255);
            wallet.text=visible?"Đang có: "+Mathf.Max(0,gold).ToString("N0")+" vàng":inactive;
            int count=visible&&materials!=null?materials.Length:0;
            if(empty){empty.text=visible?"Chỉ tiêu hao vàng":inactive;empty.gameObject.SetActive(count==0);}
            for(int i=0;i<count;i++)
            {
                if(i>=rows.Count)
                {
                    var r=Instantiate(template.root,content,false);r.name="Material "+i;
                    rows.Add(new Row{root=r,icon=r.Find("Icon").GetComponent<Image>(),label=r.Find("Name").GetComponent<TMP_Text>(),quantity=r.Find("Count").GetComponent<TMP_Text>()});
                }
                var row=rows[i];var item=materials[i]??new WeaponWorkshopDisplay.Material{name="Nguyên liệu chưa rõ",required=1};row.root.gameObject.SetActive(true);row.root.anchoredPosition=new Vector2(0,-i*32);
                row.icon.sprite=item.icon;row.icon.enabled=item.icon;row.label.text=PixelText.Normalize(item.name);
                row.quantity.text=Mathf.Max(0,item.owned)+" / "+Mathf.Max(0,item.required);
                row.quantity.color=item.owned>=item.required?new Color32(190,214,153,255):new Color32(231,153,119,255);
            }
            for(int i=count;i<rows.Count;i++)rows[i].root.gameObject.SetActive(false);
            content.sizeDelta=new Vector2(content.sizeDelta.x,Mathf.Max(96,count*32));scroll.vertical=count>3;
            hint.text=!visible?"":count==0?"Không cần nguyên liệu.":count>3?"Đang có / cần · Cuộn để xem hết":"Đang có / cần · Tiêu hao khi xác nhận";
        }
    }
}
