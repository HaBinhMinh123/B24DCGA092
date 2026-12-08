using System;
using System.Collections.Generic;

namespace MineDemo.Restaurant
{
    public sealed class KitchenReservation
    {
        readonly Dictionary<string,int> costs;
        bool cooking,cancelled;
        KitchenReservation(Dictionary<string,int> costs){this.costs=costs;}
        public static bool TryCreate(IEnumerable<KeyValuePair<string,int>> ingredients,Func<string,int> have,Action<string,int> take,
            Action<string,int> restore,out KitchenReservation reservation)
        {
            reservation=null;var grouped=RestaurantEconomy.GroupCosts(ingredients);
            foreach(var c in grouped)if(have(c.Key)<c.Value)return false;
            var consumed=new List<KeyValuePair<string,int>>();
            try{foreach(var c in grouped){take(c.Key,c.Value);consumed.Add(c);}}
            catch{foreach(var c in consumed)restore(c.Key,c.Value);throw;}
            reservation=new KitchenReservation(grouped);return true;
        }
        public bool StartCooking(){if(cooking||cancelled)return false;cooking=true;return true;}
        public bool Cancel(Action<string,int> restore)
        {if(cooking||cancelled)return false;cancelled=true;foreach(var c in costs)restore(c.Key,c.Value);return true;}
    }
}
