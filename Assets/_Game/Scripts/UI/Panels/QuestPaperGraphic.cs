using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class QuestPaperGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var r=GetPixelAdjustedRect();float l=r.xMin,b=r.yMin,t=r.yMax,h=r.xMax;
            var points=new[]{new Vector2(l+6,b),new Vector2(h-18,b),new Vector2(h-18,b+3),new Vector2(h-6,b+3),new Vector2(h-6,b+8),new Vector2(h,b+8),
                new Vector2(h,t-16),new Vector2(h-8,t-16),new Vector2(h-8,t-6),new Vector2(h-18,t-6),new Vector2(h-18,t),
                new Vector2(l+10,t),new Vector2(l+10,t-3),new Vector2(l+3,t-3),new Vector2(l+3,t-12),new Vector2(l,t-12),
                new Vector2(l,b+22),new Vector2(l+3,b+22),new Vector2(l+3,b+6),new Vector2(l+6,b+6)};
            mesh.AddVert(r.center,color,new Vector2(.5f,.5f));
            foreach(var p in points)mesh.AddVert(p,color,new Vector2(Mathf.InverseLerp(l,h,p.x),Mathf.InverseLerp(b,t,p.y)));
            for(int i=0;i<points.Length;i++)mesh.AddTriangle(0,i+1,(i+1)%points.Length+1);
        }
    }
}
