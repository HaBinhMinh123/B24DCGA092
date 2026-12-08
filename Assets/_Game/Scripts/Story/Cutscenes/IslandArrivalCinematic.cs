using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class IslandArrivalCinematic : MonoBehaviour
    {
        public Transform ship, traveler, island, wake;
        public Camera shotCamera;
        public Renderer ocean;
        public Transform playerTalkAnchor;
        public SpriteRenderer travelerRenderer;
        public Sprite[] idleFrames = System.Array.Empty<Sprite>();
        public Sprite[] walkFrames = System.Array.Empty<Sprite>();
        public SpriteRenderer[] islandSprites = System.Array.Empty<SpriteRenderer>();
        public SpriteRenderer[] wakeSprites = System.Array.Empty<SpriteRenderer>();
        public bool autoplay = true;
        public const float Duration = 32;
        public float TimeSeconds { get; private set; }
        float elapsed;
        MaterialPropertyBlock waterProperties;
        void OnEnable() => Restart();

        public void Restart()
        {
            elapsed = 0;
            Sample(0);
        }

        void Update()
        {
            if (!autoplay || elapsed >= Duration) return;
            elapsed = Mathf.Min(Duration, elapsed + Time.deltaTime);
            Sample(elapsed);
        }
        public void Sample(float seconds)
        {
            if (!ship || !traveler || !island || !wake || !shotCamera) return;
            float t = Mathf.Clamp(seconds, 0, Duration);
            TimeSeconds = t;
            float sail = Mathf.SmoothStep(0, 1, t / 20);
            float pullback = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3, 11, t));
            float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14, 22, t));
            var position = new Vector3(Mathf.Lerp(7, -9.85f, sail), -.5f + Mathf.Sin(t * 1.8f) * .045f, 0);
            ship.localPosition = position;
            ship.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.2f) * .3f);
            island.localPosition = new Vector3(-22, 1, 0);
            island.localScale = Vector3.one;
            float reveal = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5, 12, t));
            Color shoreTint = Color.Lerp(new Color(.51f, .75f, .8f, 0), Color.white, reveal);
            foreach (var sprite in islandSprites)
                sprite.color = shoreTint;

            var deckPosition = ship.localPosition + ship.localRotation * new Vector3(-2.75f, .025f, 0);
            var talkPosition = playerTalkAnchor ? transform.InverseTransformPoint(playerTalkAnchor.position) : new Vector3(-18.5f, -.5f, 0);
            float walk = Mathf.InverseLerp(22, 28, t);
            var pierPosition = new Vector3(-15.5f, -.5f, 0);
            float dock = Vector3.Distance(deckPosition, pierPosition);
            float crossing = Mathf.Clamp(dock / Mathf.Max(.01f, dock + Vector3.Distance(pierPosition, talkPosition)), .01f, .99f);
            traveler.localPosition = walk < crossing
                ? Vector3.Lerp(deckPosition, pierPosition, walk / crossing)
                : Vector3.Lerp(pierPosition, talkPosition, (walk - crossing) / (1 - crossing));
            bool walking = walk > 0 && walk < 1;
            var frames = walking ? walkFrames : idleFrames;
            if (travelerRenderer && frames.Length > 0)
            {
                int frame = Mathf.FloorToInt(walking ? (t - 22) * 8 : t * 6);
                travelerRenderer.sprite = frames[frame % frames.Length];
            }

            wake.localPosition = position + new Vector3(5.7f, -1.8f, 0);
            wake.localRotation = Quaternion.Euler(0, 0, 90);
            float wakeFade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(16, 20, t));
            wake.gameObject.SetActive(wakeFade > 0);
            for (int i = 0; i < wakeSprites.Length; i++)
                wakeSprites[i].color = new Color(1, 1, 1, wakeFade * (.5f - i * .12f));
            Vector3 close = traveler.localPosition + new Vector3(-.45f, .45f, -20);
            Vector3 wide = Vector3.Lerp(new Vector3(-7, 1, -20), new Vector3(-14, 1, -20), settle);
            shotCamera.transform.localPosition = Vector3.Lerp(close, wide, pullback);
            shotCamera.orthographicSize = Mathf.Lerp(1.65f, Mathf.Lerp(11, 8.5f, settle), pullback);
            float meeting = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(24, 30, t));
            shotCamera.transform.localPosition = Vector3.Lerp(shotCamera.transform.localPosition, new Vector3(-19.2f, .2f, -20), meeting);
            shotCamera.orthographicSize = Mathf.Lerp(shotCamera.orthographicSize, 2.8f, meeting);
            if (ocean)
            {
                if (waterProperties == null) waterProperties = new MaterialPropertyBlock();
                ocean.GetPropertyBlock(waterProperties);
                waterProperties.SetFloat("_PreviewTime", t);
                ocean.SetPropertyBlock(waterProperties);
            }
        }
    }
}
