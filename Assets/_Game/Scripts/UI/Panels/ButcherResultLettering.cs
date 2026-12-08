using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    [RequireComponent(typeof(Text))]
    public sealed class ButcherResultLettering : BaseMeshEffect
    {
        public Color top=Color.white,bottom=Color.yellow;
        public float sweep=-2;
        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive() || vh.currentVertCount==0)return;
            UIVertex vertex=default;float ymin=float.MaxValue,ymax=float.MinValue,xmin=float.MaxValue,xmax=float.MinValue;
            for(int i=0;i<vh.currentVertCount;i++){vh.PopulateUIVertex(ref vertex,i);ymin=Mathf.Min(ymin,vertex.position.y);ymax=Mathf.Max(ymax,vertex.position.y);xmin=Mathf.Min(xmin,vertex.position.x);xmax=Mathf.Max(xmax,vertex.position.x);}
            for(int i=0;i<vh.currentVertCount;i++)
            {
                vh.PopulateUIVertex(ref vertex,i);float y=Mathf.InverseLerp(ymin,ymax,vertex.position.y),x=Mathf.InverseLerp(xmin,xmax,vertex.position.x);
                Color color=Color.Lerp(bottom,top,y);float shine=Mathf.Clamp01(1-Mathf.Abs(x-sweep)/.14f)*.85f;color=Color.Lerp(color,Color.white,shine);color.a=vertex.color.a/255f;vertex.color=color;vh.SetUIVertex(vertex,i);
            }
        }
        public void Refresh()=>graphic.SetVerticesDirty();
    }
}
