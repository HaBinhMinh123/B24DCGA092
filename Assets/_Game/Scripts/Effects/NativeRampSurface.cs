using UnityEngine;

namespace MineDemo.VFX
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class NativeRampSurface : MonoBehaviour
    {
        [SerializeField] SpriteRenderer[] sources;
        [SerializeField] MeshRenderer ground;
        [SerializeField] MeshRenderer rim;
        [SerializeField] Texture2D groundAtlas;
        [SerializeField] Texture2D rimAtlas;
        MaterialPropertyBlock properties;

        public void Configure(SpriteRenderer[] source, MeshRenderer groundRenderer,
            MeshRenderer rimRenderer, Texture2D nativeTexture, Texture2D borderTexture)
        {
            sources = source; ground = groundRenderer; rim = rimRenderer;
            groundAtlas = nativeTexture; rimAtlas = borderTexture;
            Refresh();
        }

        void OnEnable() => Refresh();
        void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (sources == null || sources.Length == 0 || !sources[0] || !ground || !rim) return;
            var source = sources[0];
            properties ??= new MaterialPropertyBlock();
            foreach (var sprite in sources) if (sprite) sprite.forceRenderingOff = true;
            Apply(ground, groundAtlas, source);
            Apply(rim, rimAtlas, source);
        }

        void Apply(MeshRenderer target, Texture2D texture, SpriteRenderer source)
        {
            target.enabled = source.enabled;
            target.sortingLayerID = source.sortingLayerID;
            target.sortingOrder = source.sortingOrder;
            target.sharedMaterial = source.sharedMaterial;
            target.gameObject.layer = source.gameObject.layer;
            source.GetPropertyBlock(properties);
            properties.SetTexture("_MainTex", texture);
            properties.SetColor("_Color", source.color);
            properties.SetColor("_RendererColor", source.color);
            target.SetPropertyBlock(properties);
        }

        void OnDisable()
        {
            if (sources != null) foreach (var sprite in sources) if (sprite) sprite.forceRenderingOff = false;
            if (ground) ground.enabled = false;
            if (rim) rim.enabled = false;
        }
    }
}
