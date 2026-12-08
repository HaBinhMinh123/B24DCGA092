using UnityEngine;

namespace MineDemo.VFX
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class HomeDecorVisual : MonoBehaviour
    {
        [SerializeField] SpriteRenderer visual;
        [Tooltip("For tabletop items, assign the table's root so both share a sorting anchor.")]
        [SerializeField] Transform sortingAnchor;
        [SerializeField] int sortingOffset;
        [Tooltip("Suggested floor footprint in 32px tiles, displayed as a gizmo only.")]
        [SerializeField] Vector2 footprint = Vector2.one;
        public Vector2 Footprint => footprint;

        public void Configure(SpriteRenderer renderer, Vector2 floorFootprint, int offset)
        {
            visual=renderer;footprint=floorFootprint;sortingOffset=offset;RefreshSorting();
        }
        public void SetSortingAnchor(Transform anchor, int offset=1)
        {
            sortingAnchor=anchor;sortingOffset=offset;RefreshSorting();
        }
        void OnEnable()=>RefreshSorting();
        void LateUpdate()=>RefreshSorting();
        void OnValidate()=>RefreshSorting();
        public void RefreshSorting()
        {
            if(!visual)visual=GetComponentInChildren<SpriteRenderer>();
            if(!visual)return;
            float y=sortingAnchor?sortingAnchor.position.y:transform.position.y;
            visual.sortingOrder=Mathf.Clamp(1000-Mathf.RoundToInt(y*100f)+sortingOffset,-32768,32767);
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color=new Color(.3f,.9f,.65f,.8f);
            var old=Gizmos.matrix;Gizmos.matrix=transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0,footprint.y/2,0),new Vector3(footprint.x,footprint.y,0));
            Gizmos.matrix=old;
        }
    }
}
