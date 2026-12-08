using System;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class FieldReport : MonoBehaviour
    {
        [Serializable] public struct Day { public string label; public int income, expense; }
        [Serializable] public struct Loot { public string name; public Sprite icon; public int count; }
        public Text date, headline, caption, featured, featuredNote, total, pageText;
        public Image featuredIcon;
        public Text[] values, dayLabels, lootLabels;
        public Image[] incomeBars, expenseBars, lootIcons;
        public Button previous, next;
        public event Action Closed;
        [SerializeField] Loot[] items = Array.Empty<Loot>();
        int page;

        public void ShowService(string day, int served, int lost, int wasted, int income, int tips,
            int expense, string bestDish, Sprite dish, int sold, Day[] history)
        {
            gameObject.SetActive(true);
            date.text=day;
            int visits=served+lost;
            headline.text=visits>0 ? Mathf.RoundToInt(100f*served/visits)+"%" : "—";
            caption.text="khách được phục vụ";
            values[0].text=served.ToString(); values[1].text=lost.ToString(); values[2].text=wasted.ToString();
            values[3].text=(income-tips)+" vàng"; values[4].text=tips+" vàng";
            values[5].text=expense>=0 ? expense+" vàng" : "Chưa ghi";
            total.text=(income-Math.Max(0,expense))+" vàng";
            pageText.text=expense>=0 ? "THỰC NHẬN" : "TỔNG THU";
            Feature(bestDish,dish,sold>0 ? sold+" suất đã bán" : "");
            history=history??Array.Empty<Day>();
            int first=Math.Max(0,history.Length-dayLabels.Length), peak=1;
            for(int i=first;i<history.Length;i++) peak=Math.Max(peak,Math.Max(history[i].income,history[i].expense));
            for(int i=0;i<dayLabels.Length;i++)
            {
                int index=first+i;
                bool has=index<history.Length;
                dayLabels[i].text=has ? history[index].label : "·";
                Bar(incomeBars[i],has ? history[index].income : 0,peak);
                Bar(expenseBars[i],has ? history[index].expense : 0,peak);
            }
            PlayReveal();
        }
        static void Bar(Image bar,int amount,int peak)
        {
            bar.enabled=amount>0;
            bar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Max(2,79f*amount/peak));
        }
        public void ShowHunt(string day,string region,int seconds,int metres,int animals,float kg,
            string trophy,Sprite icon,string note,Loot[] collected)
        {
            gameObject.SetActive(true);
            date.text=day; headline.text=region;
            var t=TimeSpan.FromSeconds(Math.Max(0,seconds));
            values[0].text=((int)t.TotalMinutes).ToString("00")+":"+t.Seconds.ToString("00");
            values[1].text=metres+" m"; values[2].text=animals.ToString(); values[3].text=kg.ToString("0.#")+" kg";
            Feature(trophy,icon,note);
            items=collected??Array.Empty<Loot>(); page=0; RefreshLoot();
            PlayReveal();
        }
        void PlayReveal()
        {
            if (isActiveAndEnabled && TryGetComponent<FieldReportReveal>(out var reveal)) reveal.Play();
        }
        void Feature(string name,Sprite icon,string note)
        {
            featured.text=string.IsNullOrEmpty(name) ? "Chưa ghi nhận" : name;
            featuredNote.text=note; featuredIcon.sprite=icon; featuredIcon.enabled=icon!=null;
        }
        void RefreshLoot()
        {
            int pages=Math.Max(1,(items.Length+lootIcons.Length-1)/lootIcons.Length);
            page=Mathf.Clamp(page,0,pages-1);
            for(int i=0;i<lootIcons.Length;i++)
            {
                int index=page*lootIcons.Length+i;
                bool has=index<items.Length;
                lootIcons[i].sprite=has ? items[index].icon : null;
                lootIcons[i].enabled=has && items[index].icon!=null;
                lootLabels[i].text=has ? items[index].name+"  ×"+items[index].count : "";
            }
            pageText.text=items.Length==0 ? "Túi trống" : (page+1)+" / "+pages;
            previous.interactable=page>0; next.interactable=page+1<pages;
        }
        public void PreviousPage() { page--; RefreshLoot(); }
        public void NextPage() { page++; RefreshLoot(); }
        public void Close() { WindowMotion.CloseView(gameObject,()=>{gameObject.SetActive(false);Closed?.Invoke();}); }
    }
}
