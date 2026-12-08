using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.UI
{
    [RequireComponent(typeof(Text))]
    public sealed class PixelTextLift : BaseMeshEffect
    {
        public static float Share = .2f;
        private Text text;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            if (text == null) text = GetComponent<Text>();
            if (text == null || text.font == null || !text.font.name.StartsWith("HunterPixel")) return;
            float lift = text.fontSize * Share;
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.position.y += lift;
                vh.SetUIVertex(v, i);
            }
        }
    }
}
