using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class MistDrift : MonoBehaviour
    {
        [SerializeField, Min(0)] private float sway = 1.2f;
        [SerializeField, Min(.01f)] private float speed = .12f;
        private Transform[] banks;
        private Vector3[] origins;

        private void Awake()
        {
            banks = new Transform[transform.childCount]; origins = new Vector3[banks.Length];
            for (int i = 0; i < banks.Length; i++) { banks[i] = transform.GetChild(i); origins[i] = banks[i].localPosition; }
        }

        private void Update()
        {
            for (int i = 0; i < banks.Length; i++)
            {
                float t = Time.time * speed + i * 1.7f;
                banks[i].localPosition = origins[i] + new Vector3(Mathf.Sin(t) * sway, Mathf.Sin(t * .7f + i) * sway * .3f, 0);
            }
        }
    }
}
