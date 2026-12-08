using System;

namespace MineDemo.Restaurant
{
    public sealed class KitchenTimer
    {
        public double Progress{get;private set;}
        public void Reset()=>Progress=0;
        public bool Advance(double dt,double duration,bool passHasRoom)
        {
            if(double.IsNaN(dt)||double.IsInfinity(dt)||dt<0||double.IsNaN(duration)||double.IsInfinity(duration)||duration<=0)return false;
            Progress=Math.Min(duration,Progress+dt);
            return Progress>=duration&&passHasRoom;
        }
    }
}
