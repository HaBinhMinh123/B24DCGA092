using System;
using System.Collections.Generic;
using System.Linq;
using MineDemo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class TavernLedger : MonoBehaviour
    {
        public RecipeDefinition[] recipes;
        public string serviceNote;
        public Sprite binding, journal, gold, leaf;
        public Sprite roundedPaper, roundedButton;
        public event Action<IReadOnlyDictionary<string,int>> Accepted;
        public event Action Closed;
        readonly Dictionary<string,int> orders = new Dictionary<string,int>();
        readonly Dictionary<string,int> stock = new Dictionary<string,int>();
        RectTransform page;
        Font font;
        int selected, quantity;
        bool readyOnly, animateNextOpen;
        enum Screen { Menu, Recipes, Quantity }
        Screen screen;
        const string Ink="392B20", Muted="715B41", Paper="ECDDB7", Card="F7EBCC", Gold="B68A48", Green="314D3B", White="FFF3D6";

        void Start() { if (!page) OpenDemo(); }

        public void OpenDemo()
        {
            var pantry = new Dictionary<string,int>();
            foreach (var r in recipes)
                foreach (var i in r.Ingredients)
                    pantry[i.resource.Id] = r.Id == "boar_steak" && i.amount == 2 ? 0 : 8;
            Open(pantry, new Dictionary<string,int> { { recipes[0].Id, 2 } });
        }

        public void Open(IReadOnlyDictionary<string,int> pantry, IReadOnlyDictionary<string,int> planned)
        {
            animateNextOpen=true;
            gameObject.SetActive(true);
            stock.Clear(); orders.Clear();
            foreach (var item in pantry) stock[item.Key] = Math.Max(0,item.Value);
            foreach (var r in recipes)
                if (!r.IsDrink && planned.TryGetValue(r.Id, out int n) && n > 0)
                    orders[r.Id] = Math.Min(n, Limit(r));
            selected=0; readyOnly=false; ShowMenu();
        }

        int Count(RecipeDefinition r) => orders.TryGetValue(r.Id,out int n) ? n : 0;
        int Free(string id, RecipeDefinition editing)
        {
            stock.TryGetValue(id,out int n);
            foreach (var r in recipes.Where(r => r != editing))
                foreach (var i in r.Ingredients)
                    if (i.resource.Id == id) n -= i.amount * Count(r);
            return Math.Max(0,n);
        }
        int Limit(RecipeDefinition r) => r.Ingredients.Length == 0 ? 0 :
            r.Ingredients.Min(i => Free(i.resource.Id,r) / i.amount);
        RecipeDefinition Dish => recipes[selected];
        public void ShowMenu() { screen=Screen.Menu; Draw(); }
        public void Browse(int index) { selected=index; screen=Screen.Recipes; Draw(); }
        public void Portion() { if (Limit(Dish)<1) return; quantity=Mathf.Clamp(Count(Dish),1,Limit(Dish)); screen=Screen.Quantity; Draw(); }
        void Change(int n) { quantity=Mathf.Clamp(n,1,Limit(Dish)); Draw(); }
        void Confirm() { orders[Dish.Id]=quantity; ShowMenu(); }

        static Color Tint(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out var c); return c; }
        RectTransform Rect(Transform p,string name,float x,float y,float w,float h)
        {
            var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(p,false); rt.pivot=rt.anchorMax=rt.anchorMin=new Vector2(0,1);
            rt.anchoredPosition=new Vector2(x,-y); rt.sizeDelta=new Vector2(w,h); return rt;
        }
        Image Box(Transform p,string name,int x,int y,int w,int h,string color,Sprite sprite=null)
        {
            var image=Rect(p,name,x,y,w,h).gameObject.AddComponent<Image>();
            if (!sprite && h > 2 && w <= 1280) sprite=roundedPaper;
            image.color=Tint(color); image.sprite=sprite; image.raycastTarget=false;
            if(sprite) image.type=sprite.border==Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
            return image;
        }
        void Icon(Transform p,Sprite sprite,int x,int y,int size)
        {
            if (!sprite) return;
            var image=Box(p,"Icon",x,y,size,size,"FFFFFF",sprite);
            image.type=Image.Type.Simple; image.preserveAspect=true;
        }
        void TextAt(Transform p,string value,int x,int y,int w,int h,int size,string color,bool bold=false,bool center=false)
        {
            var t=Rect(p,value,x,y,w,h).gameObject.AddComponent<Text>();
            t.font=font; t.fontSize=size; t.color=Tint(color); t.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment=center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft; t.raycastTarget=false; t.text=value;
        }
        void Click(Image field, Action action)
        {
            field.raycastTarget=true; var b=field.gameObject.AddComponent<Button>(); b.targetGraphic=field;
            b.onClick.AddListener(()=>action());
        }
        void ButtonAt(Transform p,string label,int x,int y,int w,Action action,bool primary=false)
        {
            var b=Box(p,label,x,y,w,40,action==null ? "716C5D" : primary ? Green : "614932",roundedButton);
            TextAt(b.transform,label,3,0,w-6,40,17,White,true,true);
            if(action!=null) Click(b,action);
        }
        Transform Panel(Transform p,string name,int x,int y,int w,int h)
        {
            var outer=Box(p,name,x,y,w,h,"FFFFFF",binding).transform;
            return Box(outer,"Giấy",9,9,w-18,h-18,Paper).transform;
        }
        void Header(Transform p,string kicker,string title,int w)
        {
            TextAt(p,kicker,20,13,w-40,20,13,Muted,true);
            TextAt(p,title,18,38,w-36,48,30,Ink,true);
            Box(p,"Nẹp đồng",20,91,w-40,2,Gold);
        }

        void Draw()
        {
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var old=transform.Find("Ledger");
            if(old) { old.name="Previous"; old.gameObject.SetActive(false);
                if(Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject); }
            page=Rect(transform,"Ledger",0,0,1280,720);
            page.anchorMin=page.anchorMax=page.pivot=new Vector2(.5f,.5f);
            var veil=Box(page,"Scrim",-2500,-1800,6280,4320,"191610A8"); veil.raycastTarget=true;
            var cover=Box(page,"Leather binding",52,40,1176,638,"FFFFFF",binding).transform;
            var motion=cover.gameObject.AddComponent<WindowMotion>();
            motion.content=(RectTransform)cover;motion.group=cover.gameObject.AddComponent<CanvasGroup>();
            motion.style=WindowMotion.Style.BookOpen;motion.openDuration=.42f;motion.closeDuration=.26f;
            motion.autoShow=false;if(animateNextOpen)motion.Show();else motion.RefreshLayout();animateNextOpen=false;
            var bar=Box(cover,"Forest band",11,10,1154,60,Green).transform;
            Icon(bar,journal,19,9,41); TextAt(bar,"QUÁN THỢ SĂN",74,4,340,51,23,White,true);
            TextAt(bar,string.IsNullOrEmpty(serviceNote)?"Chuẩn bị ca bán":serviceNote,685,6,365,46,13,"DBD6AD",true);
            ButtonAt(bar,"Đóng",1050,10,85,()=>CloseLedger(()=>Closed?.Invoke()));
            if(screen==Screen.Menu) Overview(cover); else Browser(cover);
            if(screen==Screen.Quantity) Modal();
        }

        void CloseLedger(Action completed)
        {
            var cover=page?page.Find("Leather binding"):null;
            WindowMotion.CloseView(cover?cover.gameObject:null,()=>{gameObject.SetActive(false);completed?.Invoke();});
        }

        void Overview(Transform cover)
        {
            var left=Panel(cover,"Bếp quán",12,73,444,552);
            Header(left,"01   /   BẾP QUÁN","Đặc sản của rừng",426);
            var hero=Box(left,"Dish plate",24,118,378,172,"46513D").transform;
            TextAt(hero,"MÓN BẾP GỢI Ý",18,9,222,26,14,"E5CD97",true);
            Icon(hero,recipes[0].Dish,120,37,134);
            TextAt(left,recipes[0].DisplayName,24,297,374,44,25,Ink,true);
            TextAt(left,"Một suất  ·  "+recipes[0].Price+" vàng",25,340,370,30,17,Muted);
            Box(left,"Rule",24,396,374,1,Gold);
            var drink=recipes.First(r=>r.IsDrink);
            Icon(left,drink.Dish,25,419,63);
            TextAt(left,"TẠI VÒI RÓT",108,418,260,23,13,Muted,true);
            TextAt(left,drink.DisplayName+"   ·   "+drink.Price+" vàng",108,442,275,42,21,Ink,true);
            var right=Panel(cover,"Thực đơn",458,73,706,552);
            Header(right,"02   /   SỔ PHỤC VỤ","Thực đơn hôm nay",688);
            int y=104;
            foreach(var r in recipes.Where(r=>Count(r)>0))
            {
                var line=Box(right,"Planned "+r.Id,20,y,648,50,Card);
                Icon(line.transform,r.Dish,10,3,43);
                TextAt(line.transform,r.DisplayName,67,0,260,50,18,Ink,true);
                TextAt(line.transform,Count(r)+" suất   ·   "+r.Price+" vàng/suất",327,0,241,50,16,Muted);
                TextAt(line.transform,"Sửa",582,0,53,50,15,Green,true);
                Click(line,()=>Browse(Array.IndexOf(recipes,r))); y+=54;
            }
            if(orders.Count(r=>r.Value>0)<recipes.Count(r=>!r.IsDrink))
                ButtonAt(right,"+   Thêm món",20,y+5,180,()=>Browse(Array.FindIndex(recipes,r=>!r.IsDrink && Count(r)==0)));
            Box(right,"Footer rule",20,433,648,1,Gold);
            TextAt(right,orders.Values.Sum()+" suất đã lên món",20,447,340,55,19,Ink,true);
            ButtonAt(right,"Chốt thực đơn",455,457,213,orders.Values.Sum()==0 ? null : () => {
                var snapshot=new Dictionary<string,int>(orders);CloseLedger(()=>Accepted?.Invoke(snapshot));
            },true);
        }

        void Browser(Transform cover)
        {
            var side=Panel(cover,"Thực đơn gọn",12,73,260,552);
            Header(side,"01   /   CA BÁN","Đã lên món",242);
            int row=0;
            foreach(var r in recipes.Where(r=>Count(r)>0))
            {
                Icon(side,r.Dish,13,110+row*63,43);
                TextAt(side,r.DisplayName,65,106+row*63,164,33,16,Ink,true);
                TextAt(side,Count(r)+" suất",65,137+row*63,155,21,14,Muted);row++;
            }
            ButtonAt(side,"Về thực đơn",19,459,199,ShowMenu);
            var book=Panel(cover,"Công thức",273,73,425,552);
            Header(book,"02   /   CHỌN MÓN","Sổ công thức",407);
            ButtonAt(book,readyOnly ? "Lọc: Đủ nguyên liệu" : "Lọc: Tất cả món",19,105,369,()=>{readyOnly=!readyOnly;Draw();});
            int cell=0;
            for(int i=0;i<recipes.Length;i++)
            {
                var r=recipes[i]; if(r.IsDrink || (readyOnly && Limit(r)==0)) continue;
                int index=i,x=19+cell%3*124,y=159+cell/3*145;cell++;
                var rim=Box(book,"Recipe "+r.Id,x,y,118,135,i==selected ? Green : "C1A77F");
                var card=Box(rim.transform,"Card",3,3,112,129,i==selected?"DFE4C6":Card).transform;
                Icon(card,r.Dish,28,7,56);
                TextAt(card,r.DisplayName,4,61,104,42,15,Ink,true,true);
                TextAt(card,Limit(r)>0 ? Limit(r)+" suất" : "Thiếu đồ",2,102,108,24,13,Limit(r)>0?Green:"90472E",false,true);
                Click(rim,()=>Browse(index));
            }
            if(cell==0) TextAt(book,"Kho chưa đủ nguyên liệu.",20,170,365,52,18,Muted);
            var details=Panel(cover,"Chi tiết",699,73,465,552);
            Header(details,"03   /   PHIẾU MÓN",Dish.DisplayName,447);
            Icon(details,Dish.Dish,25,108,95); Icon(details,gold,135,125,28);
            TextAt(details,Dish.Price+" vàng / suất",173,119,240,41,21,Ink,true);
            TextAt(details,"Thời gian nấu  ·  "+Dish.CookSeconds+" giây",137,166,290,30,16,Muted);
            TextAt(details,"NGUYÊN LIỆU CHO 1 SUẤT",20,228,408,30,14,Muted,true);
            Ingredients(details,1,262,405);
            if(Count(Dish)>0) ButtonAt(details,"Bỏ món",19,459,117,()=>{orders.Remove(Dish.Id);ShowMenu();});
            ButtonAt(details,Limit(Dish)>0 ? "Chọn số suất" : "Thiếu nguyên liệu",178,459,248,Limit(Dish)>0 ? Portion : (Action)null,true);
        }
        void Ingredients(Transform p,int n,int y,int w)
        {
            foreach(var i in Dish.Ingredients)
            {
                var row=Box(p,i.resource.Id,20,y,w,46,Card).transform;
                Icon(row,i.resource.Sprite,6,3,40);
                TextAt(row,i.resource.DisplayName,57,0,w-170,46,17,Ink);
                int available=Free(i.resource.Id,Dish);
                TextAt(row,available+" / "+(n*i.amount),w-109,0,100,46,18,available<n*i.amount?"94472C":Green,true,true);
                y+=50;
            }
        }
        void Modal()
        {
            Box(page,"Modal blocker",-2500,-1800,6280,4320,"140F0AD0").raycastTarget=true;
            var p=Panel(page,"Số suất",390,109,500,502);
            Header(p,"PHIẾU CHUẨN BỊ   /   ĐỊNH LƯỢNG","Chọn số suất",482);
            Icon(p,Dish.Dish,22,105,60); TextAt(p,Dish.DisplayName,96,111,350,45,22,Ink,true);
            TextAt(p,"NGUYÊN LIỆU",22,172,260,28,14,Muted,true);
            TextAt(p,"CÓ / CẦN",356,172,103,28,14,Muted,true,true);
            Ingredients(p,quantity,207,442);
            ButtonAt(p,"−",22,325,53,quantity>1 ? ()=>Change(quantity-1) : (Action)null);
            TextAt(p,quantity+" suất",80,321,127,48,25,Ink,true,true);
            ButtonAt(p,"+",210,325,53,quantity<Limit(Dish) ? ()=>Change(quantity+1) : (Action)null);
            ButtonAt(p,"Tối đa "+Limit(Dish),277,325,182,()=>Change(Limit(Dish)));
            ButtonAt(p,"Quay lại",22,413,145,()=>Browse(selected));
            ButtonAt(p,"Ghi "+quantity+" suất",182,413,277,Confirm,true);
        }
    }
}
