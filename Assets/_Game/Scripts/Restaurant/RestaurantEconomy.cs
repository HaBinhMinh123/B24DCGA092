using System;
using System.Collections.Generic;
using System.Linq;

namespace MineDemo.Restaurant
{
    public enum GuestKind { Neighbour, Worker, Traveller, Gourmet }

    public sealed class RestaurantDay
    {
        public int Day, Guests, Concurrent, DrinkStock, MenuSlots, Seconds, Patience;
        public RestaurantDay(int day, int guests, int concurrent, int drinks, int slots, int seconds, int patience)
        { Day=day; Guests=guests; Concurrent=concurrent; DrinkStock=drinks; MenuSlots=slots; Seconds=seconds; Patience=patience; }
    }

    public static class RestaurantEconomy
    {
        public static RestaurantDay ForDay(int day)
        {
            int d=Math.Max(1,day);
            int[][] rows={new[]{6,2,2,2,150,70},new[]{8,2,2,2,165,68},new[]{10,3,3,3,180,66},
                new[]{11,3,3,3,180,72},new[]{12,3,3,3,195,62},new[]{13,3,4,4,195,62},
                new[]{14,4,4,4,210,60},new[]{15,4,4,4,210,66},new[]{16,4,5,5,225,60},new[]{18,4,5,5,240,60}};
            var r=rows[Math.Min(d,10)-1];return new RestaurantDay(d,r[0],r[1],r[2],r[3],r[4],r[5]);
        }
        public static int MenuSlotsForLevel(int level)=>level<=3?2:level<=8?3:4;
        public static GuestKind Kind(int day,int arrival)
        {
            if(day>=9 && arrival%5==0)return GuestKind.Gourmet;
            if(day>=6 && arrival%4==1)return GuestKind.Traveller;
            if(day>=3 && arrival%3==1)return GuestKind.Worker;
            return GuestKind.Neighbour;
        }
        public static int Budget(GuestKind kind,int day=1)=>kind==GuestKind.Neighbour?Math.Min(100,70+Math.Max(0,day-1)*3):
            kind==GuestKind.Worker?Math.Min(140,100+Math.Max(0,day-3)*5):kind==GuestKind.Traveller?Math.Min(180,150+Math.Max(0,day-6)*5):220;
        public static double Patience(RestaurantDay day,GuestKind kind)=>day.Patience*(kind==GuestKind.Neighbour?1.15:kind==GuestKind.Worker?1:kind==GuestKind.Traveller?.95:.9);
        public static double ArrivalGap(RestaurantDay day,int admitted)
        {
            double nominal=(double)day.Seconds/(day.Guests+1);
            return nominal*(admitted%4==3?1.5:admitted%4==0?.8:.95);
        }
        public static int Tip(int price,double patience,GuestKind kind,int streak,bool drink,double quality=1)
        {
            if(price<=0||double.IsNaN(patience)||double.IsInfinity(patience)||double.IsNaN(quality)||double.IsInfinity(quality))return 0;
            patience=Math.Max(0,Math.Min(1,patience));quality=drink?Math.Max(.25,Math.Min(2,quality)):1;
            double quick=streak>=5?.05:streak>=3?.03:0;
            double share=(.10+.025*(int)kind)*patience*quality+quick;
            share=Math.Min(drink?.35:.25,share);
            return (int)Math.Round(price*share,MidpointRounding.ToEven);
        }
        public static int Cost(bool drink)=>drink?6:3;
        public static Dictionary<string,int> GroupCosts(IEnumerable<KeyValuePair<string,int>> costs)
        {
            var result=new Dictionary<string,int>(StringComparer.Ordinal);
            foreach(var cost in costs)
            {
                if(string.IsNullOrWhiteSpace(cost.Key)||cost.Value<=0)throw new ArgumentException("Invalid recipe ingredient.");
                result[cost.Key]=checked((result.TryGetValue(cost.Key,out int n)?n:0)+cost.Value);
            }
            return result;
        }
        public static bool TryConsume(IDictionary<string,int> stock,IEnumerable<KeyValuePair<string,int>> costs)
        {
            var grouped=GroupCosts(costs);
            if(grouped.Any(c=>!stock.TryGetValue(c.Key,out int n)||n<c.Value))return false;
            foreach(var c in grouped)stock[c.Key]-=c.Value;
            return true;
        }
        public static bool NeedsKitchenTicket(int supply,int waiting)=>supply<=waiting;
        public static int MissingTickets(int supply,int waiting)=>Math.Max(0,waiting-supply);
        public static double ShortagePatience(double current,bool canRecover)=>canRecover?current:Math.Max(0,Math.Min(current,8));
        public static void ReturnAmount(int amount,Func<int,int> toBag,Func<int,int> toPantry,Action<int> toStorage)
        {
            if(amount<0)throw new ArgumentOutOfRangeException(nameof(amount));
            if(amount==0)return;
            int bag=toBag(amount);if(bag<0||bag>amount)throw new InvalidOperationException("Invalid inventory acceptance.");
            int left=amount-bag;if(left==0)return;
            int pantry=toPantry(left);if(pantry<0||pantry>left)throw new InvalidOperationException("Invalid pantry acceptance.");
            if(left>pantry)toStorage(left-pantry);
        }
    }

    [Serializable]
    public sealed class RestaurantProgress
    {
        public int lastStartedDay;
        public bool CanOpen(int day,bool lesson)=>day>lastStartedDay||(day==1&&lesson&&lastStartedDay==1);
        public bool TryOpen(int day,bool lesson,out bool practice)
        {
            practice=day==1&&lesson&&lastStartedDay==1;
            if(day<1||!CanOpen(day,lesson))return false;
            lastStartedDay=Math.Max(lastStartedDay,day);return true;
        }
    }

    public struct RestaurantReceipt
    {
        public int Gross, Tip, Cost, Net, Xp;
    }

    public sealed class RestaurantShiftLedger
    {
        public readonly RestaurantDay Profile;
        public readonly bool Practice;
        readonly HashSet<int> admitted=new HashSet<int>(),served=new HashSet<int>(),paid=new HashSet<int>(),lost=new HashSet<int>();
        public int Admitted=>admitted.Count;
        public int Served=>served.Count;
        public int Paid=>paid.Count;
        public int Lost=>lost.Count;
        public int DrinksPoured{get;private set;}
        public int DrinksRemaining=>Math.Max(0,Profile.DrinkStock-DrinksPoured);
        public int Streak{get;private set;}
        public int BestStreak{get;private set;}
        public int Gross{get;private set;}
        public int Costs{get;private set;}
        public int Net=>Gross-Costs;
        public int Tips{get;private set;}
        public int Xp{get;private set;}
        public bool Closing{get;private set;}
        public RestaurantShiftLedger(RestaurantDay day,bool practice=false){Profile=day??throw new ArgumentNullException(nameof(day));Practice=practice;}
        public bool TryAdmit(int id)
        {if(id==0||Closing||Admitted>=Profile.Guests||admitted.Contains(id))return false;admitted.Add(id);return true;}
        public void Close()=>Closing=true;
        public bool TryPour()
        {if(DrinksRemaining<=0)return false;DrinksPoured++;return true;}
        public bool TryServe(int id,bool quick,out int streak)
        {
            streak=Streak;
            if(!admitted.Contains(id)||lost.Contains(id)||!served.Add(id))return false;
            Streak=quick?Streak+1:0;BestStreak=Math.Max(BestStreak,Streak);streak=Streak;return true;
        }
        public bool TryLose(int id)
        {if(!admitted.Contains(id)||served.Contains(id)||!lost.Add(id))return false;Streak=0;return true;}
        public void Waste()=>Streak=0;
        public bool TryPay(int id,int price,int tip,int xp,bool drink,int walletSpace,out RestaurantReceipt receipt)
        {
            receipt=default;
            if(!served.Contains(id)||paid.Contains(id)||price<=0||tip<0||tip>(long)Math.Round(price*.35)||xp<0)return false;
            if(Practice){paid.Add(id);return true;}
            long gross=(long)price+tip,cost=RestaurantEconomy.Cost(drink),net=gross-cost;
            if(net<0||gross>int.MaxValue||net>walletSpace||Gross+gross>int.MaxValue||Xp+(long)xp>int.MaxValue)return false;
            receipt=Practice?default:new RestaurantReceipt{Gross=(int)gross,Tip=tip,Cost=(int)cost,Net=(int)net,Xp=drink?0:xp};
            paid.Add(id);Gross+=receipt.Gross;Costs+=receipt.Cost;Tips+=receipt.Tip;Xp+=receipt.Xp;return true;
        }
    }
}
