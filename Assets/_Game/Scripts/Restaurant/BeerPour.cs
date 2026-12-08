using System;

namespace MineDemo.Restaurant
{
    public enum PourGrade { Perfect, Good, TooMuchFoam, TooLittleFoam }

    public sealed class BeerPour
    {
        public const float BeerRate = .25f, FoamBase = .02f, FoamGrowth = 1.1f, Settle = .12f, IdealFoam = .2f;
        public const float PerfectRange = .04f, GoodRange = .1f;

        public float Beer { get; private set; }
        public float Foam { get; private set; }
        public float HoldTime { get; private set; }
        public bool Full => Beer + Foam >= .999f;
        public float FoamShare => Beer + Foam > 0 ? Foam / (Beer + Foam) : 0;

        public void Tick(float dt, bool holding)
        {
            if (Full || dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            if (holding)
            {
                double beer=Beer,foam=Foam,hold=HoldTime;
                double BeerAt(double t)=>beer+BeerRate*t;
                double FoamAt(double t)=>foam+FoamBase/FoamGrowth*(Math.Exp(Math.Min(700,FoamGrowth*(hold+t)))-Math.Exp(FoamGrowth*hold));
                double elapsed=Math.Min(dt,(1-beer)/BeerRate);
                if(BeerAt(elapsed)+FoamAt(elapsed)>=1)
                {double lo=0,hi=elapsed;for(int i=0;i<30;i++){double mid=(lo+hi)*.5;if(BeerAt(mid)+FoamAt(mid)<1)lo=mid;else hi=mid;}elapsed=hi;}
                Beer=(float)Math.Min(1,BeerAt(elapsed));Foam=(float)Math.Max(0,Math.Min(1-Beer,FoamAt(elapsed)));HoldTime+=(float)elapsed;
            }
            else
            {
                HoldTime = 0;
                Foam = Math.Max(0, Foam - Settle * dt);
            }
            if (Beer + Foam > 1) { Beer = Math.Min(Beer, 1); Foam = 1 - Beer; }
        }

        public PourGrade Grade
        {
            get
            {
                float off = FoamShare - IdealFoam;
                if (Math.Abs(off) <= PerfectRange) return PourGrade.Perfect;
                if (Math.Abs(off) <= GoodRange) return PourGrade.Good;
                return off > 0 ? PourGrade.TooMuchFoam : PourGrade.TooLittleFoam;
            }
        }

        public static float Quality(PourGrade grade) => grade == PourGrade.Perfect ? 2 : grade == PourGrade.Good ? 1 : .25f;

        public static string Label(PourGrade grade) => grade switch
        {
            PourGrade.Perfect => "Hoàn hảo!",
            PourGrade.Good => "Tốt",
            PourGrade.TooMuchFoam => "Nhiều bọt quá",
            _ => "Ít bọt quá",
        };
    }
}
