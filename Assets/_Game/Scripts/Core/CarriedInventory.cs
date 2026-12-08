using System;
using System.Collections.Generic;
using MineDemo.Mining;
using MineDemo.Player;

namespace MineDemo.Progression
{
    public enum SlotArea { Bag, Weapon, Armor }

    public sealed class CarriedInventory
    {
        public const int StackLimit=10,WeaponSlotCount=4,ArmorSlotCount=5,EquipmentSlotCount=ArmorSlotCount,BaseBagSlots=5,MaximumSlots=60;
        public const int BackpackSlot=3;
        public static readonly HandTool[] WeaponSlotTools={HandTool.Bow,HandTool.Knife,HandTool.Sword,HandTool.None};
        public static readonly WearSlot[] ArmorSlotKinds={WearSlot.Head,WearSlot.Clothes,WearSlot.Legs,WearSlot.Feet,WearSlot.Jewelry};
        public static readonly string[] WeaponSlotNames={"Cung","Dao","Kiếm","Balo"};
        public static readonly string[] ArmorSlotNames={"Mũ","Áo giáp","Quần","Giày","Trang sức"};
        public sealed class SlotItem
        {
            public ResourceDefinition Resource {get;}
            public UpgradeKind? Equipment {get;}
            public int Quantity {get;}
            public bool IsEquipment=>Equipment.HasValue;
            internal SlotItem(ResourceDefinition resource,int quantity){Resource=resource;Quantity=quantity;}
            internal SlotItem(UpgradeKind kind){Equipment=kind;Quantity=1;}
        }
        private readonly GameSession game;
        private SlotItem[] slots=new SlotItem[MaximumSlots];
        private SlotItem[] weapons=new SlotItem[WeaponSlotCount];
        private SlotItem[] equipment=new SlotItem[ArmorSlotCount];
        private readonly List<PlayerInventory.ResourceStack> items=new List<PlayerInventory.ResourceStack>();
        private readonly Dictionary<string,int> mined=new Dictionary<string,int>(StringComparer.Ordinal);
        private bool committing,frozen;
        public string MiningRun {get;private set;}
        public event Action Changed;
        public IReadOnlyList<PlayerInventory.ResourceStack> Items=>items;
        public int Capacity=>CapacityFor(weapons);
        public int Used {get{int n=0;foreach(var s in slots)if(s?.Resource!=null)n+=s.Quantity;return n;}}
        public int UsedSlots {get{int n=0;foreach(var s in slots)if(s!=null)n++;return n;}}
        private static float WeightOf(SlotItem[] area){float w=0;foreach(var s in area)if(s?.Resource!=null)w+=s.Quantity*s.Resource.Weight;return w;}
        public float Weight=>WeightOf(slots)+WeightOf(weapons)+WeightOf(equipment);
        public float MaxWeight=>game.Configuration.MaxCarryWeight+GearStats.CarryBonus(this)+(game.Level!=null?game.Level.CarryBonus:0);
        public bool Overweight=>Weight>MaxWeight+.001f;
        public int Remaining {get{int n=0;for(int i=0;i<Capacity;i++)if(slots[i]==null)n+=StackLimit;else if(slots[i].Resource!=null)n+=StackLimit-slots[i].Quantity;return n;}}
        public int ResourceUnitCapacity=>Used+Remaining;
        public SlotItem GetSlot(int index)=>index>=0&&index<Capacity?slots[index]:null;
        public SlotItem GetWeaponSlot(int index)=>index>=0&&index<weapons.Length?weapons[index]:null;
        public SlotItem GetEquipmentSlot(int index)=>index>=0&&index<equipment.Length?equipment[index]:null;
        public SlotItem Get(SlotArea area,int index)=>area==SlotArea.Weapon?GetWeaponSlot(index):area==SlotArea.Armor?GetEquipmentSlot(index):GetSlot(index);
        public bool IsEquipped(UpgradeKind kind){foreach(var s in weapons)if(s?.Equipment==kind)return true;foreach(var s in equipment)if(s?.Equipment==kind)return true;return false;}
        public bool Owns(ResourceDefinition r)
        {if(r==null)return false;if(GetQuantity(r.Id)>0)return true;foreach(var s in weapons)if(s?.Resource==r)return true;foreach(var s in equipment)if(s?.Resource==r)return true;return false;}
        internal CarriedInventory(GameSession owner)
        {
            game=owner;weapons[BackpackSlot]=new SlotItem(UpgradeKind.Backpack);
            foreach(var id in new[]{"hunting_bow","hunting_knife","hunting_sword"}){var tool=game.Configuration.FindResource(id);if(tool!=null)weapons[WeaponIndex(tool.Tool)]=new SlotItem(tool,1);}
            game.Upgrades.Changed+=NotifyChanged;
        }
        internal struct SavedSlot { public SlotArea area; public int index; public string id; public int kind; public int quantity; }
        internal List<SavedSlot> ExportSlots()
        {
            var list=new List<SavedSlot>();
            void Take(SlotArea area,SlotItem[] source){for(int i=0;i<source.Length;i++){var s=source[i];if(s==null)continue;list.Add(new SavedSlot{area=area,index=i,id=s.Resource!=null?s.Resource.Id:null,kind=s.Equipment.HasValue?(int)s.Equipment.Value:-1,quantity=s.Quantity});}}
            Take(SlotArea.Bag,slots);Take(SlotArea.Weapon,weapons);Take(SlotArea.Armor,equipment);
            return list;
        }
        internal void RestoreSlots(IEnumerable<SavedSlot> saved,int held)
        {
            var nextBag=new SlotItem[MaximumSlots];var nextWeapons=new SlotItem[WeaponSlotCount];var nextArmor=new SlotItem[ArmorSlotCount];
            foreach(var s in saved)
            {
                SlotItem item=s.kind>=0?new SlotItem((UpgradeKind)s.kind):game.Configuration.FindResource(s.id) is ResourceDefinition r?new SlotItem(r,Math.Max(1,Math.Min(s.quantity,r.MaxStack))):null;
                if(item==null)continue;
                var target=s.area==SlotArea.Weapon?nextWeapons:s.area==SlotArea.Armor?nextArmor:nextBag;
                if(s.index<0||s.index>=target.Length||!Fits(s.area,s.index,item))continue;
                target[s.index]=item;
            }
            slots=nextBag;weapons=nextWeapons;equipment=nextArmor;
            HeldSlot=held>=0&&held<BackpackSlot&&weapons[held]!=null?held:-1;
            Publish();
        }
        internal void StowWeapons(ResourceStock chest)
        {
            if(chest==null)return;
            for(int i=0;i<BackpackSlot;i++){var w=weapons[i];if(w?.Resource==null)continue;chest.Add(w.Resource.Id,w.Quantity);weapons[i]=null;}
            Publish();
        }

        public int HeldSlot {get;private set;}
        public SlotItem HeldItem=>HeldSlot>=0&&HeldSlot<BackpackSlot?weapons[HeldSlot]:null;
        public HandTool HeldTool=>HeldItem?.Resource?.Tool??HandTool.None;
        public void SelectHand(int index)
        {
            if(index<-1||index>=BackpackSlot)return;if(index>=0&&weapons[index]==null)index=-1;
            if(index==HeldSlot)return;HeldSlot=index;Changed?.Invoke();
        }
        public void CycleHand(int direction=1){int[] order={0,1,2,-1};int at=System.Array.IndexOf(order,HeldSlot),n=order.Length;for(int step=1;step<=n;step++){int i=order[((at+step*Math.Sign(direction==0?1:direction))%n+n)%n];if(i<0||weapons[i]!=null){SelectHand(i);return;}}}
        public int SlotOf(HandTool tool){int i=WeaponIndex(tool);return i>=0&&weapons[i]?.Resource?.Tool==tool?i:-1;}
        public static int WeaponIndex(HandTool tool)=>tool==HandTool.None?-1:Array.IndexOf(WeaponSlotTools,tool);
        public static int ArmorIndex(WearSlot wear)=>wear==WearSlot.None?-1:Array.IndexOf(ArmorSlotKinds,wear);

        public static bool Fits(SlotArea area,int index,SlotItem item)
        {
            if(item==null||area==SlotArea.Bag)return true;
            if(area==SlotArea.Weapon)return index==BackpackSlot?item.Equipment==UpgradeKind.Backpack:item.Resource!=null&&item.Resource.Tool==WeaponSlotTools[index];
            return item.Resource!=null&&item.Resource.Wear==ArmorSlotKinds[index];
        }
        private int CapacityFor(SlotItem[] weaponSlots)
        {return weaponSlots[BackpackSlot]?.Equipment==UpgradeKind.Backpack?Math.Min(MaximumSlots,game.Upgrades.GetValue(UpgradeKind.Backpack)):BaseBagSlots;}
        public int GetQuantity(string id){if(string.IsNullOrEmpty(id))return 0;int n=0;foreach(var s in slots)if(s?.Resource?.Id==id)n+=s.Quantity;return n;}
        public int SpaceFor(string id){var def=game.Configuration.FindResource(id);if(def==null)return 0;int n=0;for(int i=0;i<Capacity;i++)if(slots[i]==null)n+=def.MaxStack;else if(slots[i].Resource?.Id==id)n+=def.MaxStack-slots[i].Quantity;return n;}
        private static SlotItem[] Copy(SlotItem[] source)=>(SlotItem[])source.Clone();
        private int Put(SlotItem[] target,ResourceDefinition resource,int amount,int preferred=-1)
        {
            int left=amount;
            if(preferred>=0&&preferred<Capacity&&target[preferred]?.Resource==resource)Fill(target,preferred,resource,ref left);
            for(int i=0;i<Capacity&&left>0;i++)if(i!=preferred&&target[i]?.Resource==resource)Fill(target,i,resource,ref left);
            if(preferred>=0&&preferred<Capacity&&target[preferred]==null&&left>0)Fill(target,preferred,resource,ref left);
            for(int i=0;i<Capacity&&left>0;i++)if(i!=preferred&&target[i]==null)Fill(target,i,resource,ref left);
            return amount-left;
        }
        private static void Fill(SlotItem[] target,int index,ResourceDefinition resource,ref int left)
        {int before=target[index]?.Quantity??0;int n=Math.Min(left,resource.MaxStack-before);if(n>0){target[index]=new SlotItem(resource,before+n);left-=n;}}
        private static void Remove(SlotItem[] target,string id,int amount)
        {for(int i=target.Length-1;i>=0&&amount>0;i--)if(target[i]?.Resource?.Id==id){int n=Math.Min(amount,target[i].Quantity);amount-=n;target[i]=n==target[i].Quantity?null:new SlotItem(target[i].Resource,target[i].Quantity-n);}}
        private void Publish(){RebuildItems();Changed?.Invoke();}
        private bool Valid()=>!committing&&!frozen&&GameSession.Instance==game;
        public int Add(ResourceDefinition resource,int requested)
        {
            if(!Valid()||resource==null||game.Configuration.FindResource(resource.Id)!=resource||requested<=0)return 0;
            int w=WeaponIndex(resource.Tool),direct=0;
            if(w>=0&&weapons[w]==null){weapons[w]=new SlotItem(resource,1);direct=1;requested--;}
            var next=Copy(slots);int accepted=requested>0?Put(next,resource,requested):0;if(accepted+direct==0)return 0;slots=next;
            if(MiningRun!=null&&accepted>0)mined[resource.Id]=MinedQuantity(resource.Id)+accepted;
            Publish();return accepted+direct;
        }
        public bool TryRemove(ResourceDefinition resource,int quantity)
        {
            if(!Valid()||resource==null||quantity<=0||GetQuantity(resource.Id)<quantity)return false;
            Remove(slots,resource.Id,quantity);if(MiningRun!=null)mined[resource.Id]=Math.Max(0,MinedQuantity(resource.Id)-quantity);Publish();return true;
        }
        public bool TryWithdraw(string id,int quantity)=>TryMoveFrom(game.Storage,id,quantity);
        public bool TryDeposit(string id,int quantity)=>TryMoveTo(game.Storage,id,quantity);
        internal bool TryMoveFrom(ResourceStock source,string id,int quantity,int sourceSlot=-1,int preferred=-1)
        {return Withdraw(source,id,quantity,preferred,sourceSlot);}
        private bool Withdraw(ResourceStock source,string id,int quantity,int preferred,int sourceSlot=-1)
        {
            var resource=game.Configuration.FindResource(id);
            if(!Valid()||MiningRun!=null||quantity<=0||resource==null||source.GetQuantity(id)<quantity||SpaceFor(id)<quantity)return false;
            if(sourceSlot>=0&&(source.GetSlot(sourceSlot)?.ResourceId!=id||source.GetSlot(sourceSlot).Quantity<quantity))return false;
            var next=Copy(slots);if(Put(next,resource,quantity,preferred)!=quantity)return false;
            committing=true;try{if(!source.TryRemoveFromSlot(id,quantity,sourceSlot,false))return false;slots=next;RebuildItems();source.NotifyChanged();NotifyChanged();return true;}finally{committing=false;}
        }
        internal bool TryMoveTo(ResourceStock destination,string id,int quantity,int destinationSlot=-1)
        {
            if(!Valid()||MiningRun!=null||quantity<=0||GetQuantity(id)<quantity||destination.SpaceFor(id,destinationSlot)<quantity)return false;
            committing=true;try{destination.AddToSlot(id,quantity,destinationSlot,false);Remove(slots,id,quantity);RebuildItems();destination.NotifyChanged();NotifyChanged();return true;}finally{committing=false;}
        }
        public bool TryWithdrawStack(string id,int quantity,int expectedStored,int preferredSlot,out string reason)
        {
            reason="Kho đã thay đổi hoặc túi không đủ chỗ.";
            if(quantity<1||quantity>Math.Max(StackLimit,game.Configuration.FindResource(id)?.MaxStack??StackLimit)||game.Storage.GetQuantity(id)!=expectedStored||preferredSlot<0||preferredSlot>=Capacity)return false;
            if(slots[preferredSlot]!=null&&slots[preferredSlot].Resource?.Id!=id)return false;
            bool ok=Withdraw(game.Storage,id,quantity,preferredSlot);if(ok)reason="Đã chuyển vào túi.";return ok;
        }
        public bool TryDepositStack(int index,SlotItem expected,out string reason)
        {
            reason="Kho không nhận dụng cụ. Kéo dụng cụ sang ô trang bị.";
            if(!Valid()||MiningRun!=null||index<0||index>=Capacity||expected==null||!ReferenceEquals(slots[index],expected)||expected.Resource==null||game.Storage.TotalQuantity>int.MaxValue-expected.Quantity)return false;
            committing=true;try{slots[index]=null;game.Storage.Add(expected.Resource.Id,expected.Quantity,false);RebuildItems();game.Storage.NotifyChanged();NotifyChanged();reason="Đã cất vào kho.";return true;}finally{committing=false;}
        }
        private static SlotItem[] Area(SlotArea area,SlotItem[] bag,SlotItem[] weaponSlots,SlotItem[] armor)=>area==SlotArea.Weapon?weaponSlots:area==SlotArea.Armor?armor:bag;
        private int Length(SlotArea area)=>area==SlotArea.Weapon?WeaponSlotCount:area==SlotArea.Armor?ArmorSlotCount:Capacity;
        public bool TryMove(SlotArea fromArea,int from,SlotArea toArea,int to,SlotItem expected,out string reason)
        {
            reason="Không thể đặt món này vào ô đó.";
            if(!Valid()||from<0||from>=Length(fromArea)||to<0||to>=Length(toArea)||expected==null)return false;
            if(!ReferenceEquals(Get(fromArea,from),expected))return false;
            if(fromArea==toArea&&from==to)return true;
            var nextBag=Copy(slots);var nextWeapons=Copy(weapons);var nextArmor=Copy(equipment);
            var a=Area(fromArea,nextBag,nextWeapons,nextArmor);var b=Area(toArea,nextBag,nextWeapons,nextArmor);
            if(!Fits(toArea,to,expected)){reason=toArea==SlotArea.Weapon?$"Ô {WeaponSlotNames[to]} chỉ nhận {WeaponSlotNames[to].ToLowerInvariant()}.":$"Ô {ArmorSlotNames[to]} chỉ nhận {ArmorSlotNames[to].ToLowerInvariant()}.";return false;}
            if(fromArea==SlotArea.Bag&&toArea==SlotArea.Bag&&b[to]?.Resource==expected.Resource&&expected.Resource!=null)
            {int n=Math.Min(expected.Quantity,expected.Resource.MaxStack-b[to].Quantity);if(n==0)return false;b[to]=new SlotItem(expected.Resource,b[to].Quantity+n);a[from]=n==expected.Quantity?null:new SlotItem(expected.Resource,expected.Quantity-n);}
            else
            {
                var other=b[to];
                if(!Fits(fromArea,from,other)){reason="Hai món không đổi chỗ được cho nhau.";return false;}
                b[to]=expected;a[from]=other;
            }
            int cap=CapacityFor(nextWeapons);for(int i=cap;i<nextBag.Length;i++)if(nextBag[i]!=null){reason=$"Dọn đồ về {BaseBagSlots} ô đầu trước khi tháo balo.";return false;}
            slots=nextBag;weapons=nextWeapons;equipment=nextArmor;
            reason=toArea==SlotArea.Bag?"Đã chuyển vào hành trang.":"Đã trang bị.";Publish();return true;
        }
        public bool TryWearFromBag(ResourceDefinition resource,out string reason)
        {
            reason="Không mặc được món này.";if(resource==null||!resource.IsWearable)return false;
            int from=-1;for(int i=0;i<Capacity;i++)if(slots[i]?.Resource==resource){from=i;break;}
            if(from<0){reason="Không có món này trong túi.";return false;}
            int to=ArmorIndex(resource.Wear);if(equipment[to]!=null){reason=$"Ô {ArmorSlotNames[to]} đang có đồ; kéo thả để đổi.";return false;}
            return TryMove(SlotArea.Bag,from,SlotArea.Armor,to,slots[from],out reason);
        }
        public bool TrySetEquipped(UpgradeKind kind,bool value,out string reason)
        {
            reason="Không có ô trống phù hợp.";if(!Valid())return false;
            if(IsEquipped(kind)==value)return true;
            if(kind!=UpgradeKind.Backpack){reason="Dụng cụ mỏ đang tạm cất.";return false;}
            if(value){for(int i=0;i<Capacity;i++)if(slots[i]?.Equipment==kind)return TryMove(SlotArea.Bag,i,SlotArea.Weapon,BackpackSlot,slots[i],out reason);}
            else for(int j=0;j<BaseBagSlots;j++)if(slots[j]==null)return TryMove(SlotArea.Weapon,BackpackSlot,SlotArea.Bag,j,weapons[BackpackSlot],out reason);
            return false;
        }
        internal void BeginMiningRun(string id){MiningRun=id;frozen=false;mined.Clear();}
        internal void FreezeMiningRun()=>frozen=true;
        private int MinedQuantity(string id)=>mined.TryGetValue(id,out int n)?n:0;
        internal IReadOnlyList<PlayerInventory.ResourceStack> MiningItems
        {get{if(MiningRun==null)return Items;var result=new List<PlayerInventory.ResourceStack>();foreach(var r in game.Configuration.Resources)if(MinedQuantity(r.Id)>0)result.Add(new PlayerInventory.ResourceStack(r,MinedQuantity(r.Id)));return result;}}
        internal bool CanCompleteMiningRun(string id,MiningResultSnapshot snapshot)
        {if(MiningRun!=id||snapshot==null)return false;int total=0;foreach(var e in snapshot.Items){if(e.Quantity!=MinedQuantity(e.Id)||GetQuantity(e.Id)<e.Quantity)return false;total+=e.Quantity;}int expected=0;foreach(int n in mined.Values)expected+=n;return total==expected;}
        internal void CompleteMiningRun(MiningResultSnapshot snapshot){foreach(var e in snapshot.Items)Remove(slots,e.Id,e.Quantity);mined.Clear();MiningRun=null;frozen=false;RebuildItems();}
        private void RebuildItems(){items.Clear();foreach(var r in game.Configuration.Resources)if(GetQuantity(r.Id)>0)items.Add(new PlayerInventory.ResourceStack(r,GetQuantity(r.Id)));}
        internal void NotifyChanged()=>Changed?.Invoke();
    }
}
