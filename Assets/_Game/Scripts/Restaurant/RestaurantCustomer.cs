using MineDemo.Interaction;
using UnityEngine;

namespace MineDemo.Restaurant
{
    [DisallowMultipleComponent]
    public sealed class RestaurantCustomer : MonoBehaviour, IInteractable
    {
        public enum Phase { Entering, Waiting, Eating, Leaving }

        [SerializeField, Min(.1f)] private float speed = 2.2f;
        [SerializeField, Min(1)] private float framesPerSecond = 9;
        private RestaurantService service;
        private CustomerLook look;
        private SpriteRenderer visual, shadow, plate;
        private Transform bubble, patienceFill;
        private SpriteRenderer patienceRenderer, bubbleIcon;
        private Vector2[] path;
        private int step;
        private float patience, eating, phase;
        private float patienceMax;
        private bool shortageShown;
        public GuestKind Kind { get; private set; }
        public string StoryGuest { get; internal set; }
        public int CustomerLevel=>Kind==GuestKind.Neighbour?1:Kind==GuestKind.Worker?3:Kind==GuestKind.Traveller?6:9;
        public int ComboAtServe { get; internal set; }
        private enum Seating { None, SittingDown, Seated, StandingUp }
        private Seating seating;
        private float seatClock;
        private static readonly int[] SitLoop = { 2, 3, 4, 5, 4, 3 };
        public bool Seated => seating == Seating.SittingDown || seating == Seating.Seated;
        public bool StandingUp => seating == Seating.StandingUp;
        public bool UsesSeatingFrames => look != null && SeatFrames != null && SeatFrames.Length >= 6;
        public string SeatFacing
        {
            get
            {
                if (Seat == null) return null;
                Vector2 d = Seat.dishSpot - Seat.position;
                if (Mathf.Abs(d.y) > Mathf.Abs(d.x) * 1.2f) return d.y > 0 ? "Up" : "Down";
                return Seat.faceRight ? "Right" : "Left";
            }
        }
        private Sprite[] SeatFrames
        {
            get
            {
                if (Seat == null || look == null) return null;
                var side = SeatFacing == "Up" ? look.seatUp : SeatFacing == "Down" ? look.seatDown : null;
                if (side != null && side.Length >= 6) return side;
                return Seat.faceRight ? look.seatRight : look.seatLeft;
            }
        }

        public Phase Current { get; private set; }
        public Seat Seat { get; private set; }
        public RecipeDefinition Order { get; private set; }
        public bool WaitingForFood => Current == Phase.Waiting && Order != null;
        public float Patience01 => service != null ? Mathf.Clamp01(patience / Mathf.Max(1,patienceMax)) : 0;
        public bool BubbleVisible => bubble != null && bubble.gameObject.activeSelf;

        internal void Begin(RestaurantService owner, Seat seat, CustomerLook clothes, Vector2[] route, Material material, Sprite shadowSprite,GuestKind kind=GuestKind.Neighbour)
        {
            Kind=kind;
            service = owner; Seat = seat; look = clothes; path = route; step = 0; Current = Phase.Entering; phase = Random.value * 10;
            visual = new GameObject("Visual").AddComponent<SpriteRenderer>();
            visual.transform.SetParent(transform, false);
            if (material != null) visual.sharedMaterial = material;
            if (shadowSprite != null)
            {
                shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
                shadow.transform.SetParent(transform, false); shadow.transform.localScale = new Vector3(.75f, .75f, 1);
                shadow.sprite = shadowSprite; shadow.color = new Color(0, 0, 0, .35f);
                if (material != null) shadow.sharedMaterial = material;
            }
            gameObject.layer = LayerMask.NameToLayer("Interactable");
            var trigger = gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true; trigger.size = new Vector2(1.1f, 1.5f); trigger.offset = new Vector2(0, .6f);
            BuildBubble();
            BuildEmotion();
        }

        private void BuildBubble()
        {
            bubble = new GameObject("Order Bubble").transform;
            bubble.SetParent(transform, false); bubble.localPosition = new Vector3(0, 2.25f, 0);
            var back = new GameObject("Bubble").AddComponent<SpriteRenderer>();
            back.transform.SetParent(bubble, false); back.sprite = service.BubbleSprite; back.sortingOrder = 30010;
            if (service.OverlayMaterial != null) back.sharedMaterial = service.OverlayMaterial;
            bubbleIcon = new GameObject("Dish").AddComponent<SpriteRenderer>();
            bubbleIcon.transform.SetParent(bubble, false); bubbleIcon.transform.localPosition = new Vector3(0, .08f, 0); bubbleIcon.sortingOrder = 30012;
            if (service.OverlayMaterial != null) bubbleIcon.sharedMaterial = service.OverlayMaterial;
            if (back.sprite != null)
            {
                var mask = new GameObject("Mask").AddComponent<SpriteMask>();
                mask.transform.SetParent(bubble, false); mask.sprite = back.sprite;
                mask.isCustomRangeActive = true; mask.backSortingOrder = 30010; mask.frontSortingOrder = 30011;
                bubbleBounds = back.sprite.bounds;
            }
            patienceRenderer = new GameObject("Patience").AddComponent<SpriteRenderer>();
            patienceRenderer.transform.SetParent(bubble, false);
            patienceRenderer.sprite = service.BarSprite; patienceRenderer.sortingOrder = 30011;
            patienceRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            if (service.OverlayMaterial != null) patienceRenderer.sharedMaterial = service.OverlayMaterial;
            patienceFill = patienceRenderer.transform;
            SetPatienceFill(1);
            bubble.gameObject.SetActive(false);
        }

        private MineDemo.VFX.CustomerEmotionDisplay emotion;
        private Transform headAnchor, sideAnchor;
        public MineDemo.VFX.CustomerEmotionDisplay Emotion => emotion;
        public bool EmotionShowing => emotion != null && emotion.IsPlaying;
        public MineDemo.VFX.CustomerEmotionDisplay.Emotion EmotionNow => emotion != null ? emotion.Current : default;

        private void BuildEmotion()
        {
            headAnchor = new GameObject("VFX_Head").transform; headAnchor.SetParent(transform, false); headAnchor.localPosition = new Vector3(0, 1.75f, 0);
            sideAnchor = new GameObject("VFX_BubbleSide").transform; sideAnchor.SetParent(transform, false); sideAnchor.localPosition = new Vector3(.78f, 2.45f, 0);
            if (service.EmotionPrefab == null) return;
            var go = Instantiate(service.EmotionPrefab, transform);
            go.name = "Emotion";
            emotion = go.GetComponentInChildren<MineDemo.VFX.CustomerEmotionDisplay>(true);
            if (emotion == null) { Destroy(go); return; }
            if (service.OverlayMaterial != null && emotion.bubble != null) emotion.bubble.sharedMaterial = service.OverlayMaterial;
            emotion.SetSorting(SortingLayer.NameToID("Default"), 30020);
            emotion.Clear();
        }

        private void Feel(MineDemo.VFX.CustomerEmotionDisplay.Emotion e, float seconds, bool besideBubble)
        {
            if (emotion == null) return;
            emotion.size = besideBubble ? .55f : .75f;
            emotion.Show(e, besideBubble ? sideAnchor : headAnchor, seconds);
        }

        private void UpdateWaitingMood(float p)
        {
            if (emotion == null) return;
            if (p >= .4f) return;
            var want = p < .15f ? MineDemo.VFX.CustomerEmotionDisplay.Emotion.Angry : MineDemo.VFX.CustomerEmotionDisplay.Emotion.Impatient;
            if (!emotion.IsPlaying || emotion.Current != want) Feel(want, 2.4f, true);
        }

        private Bounds bubbleBounds = new Bounds(Vector3.zero, new Vector3(1.2f, 1.1f, 0));
        private const float BubbleTailShare = 4f / 22f;
        private const int SeatBias = 25;
        public Vector2 DishCentreInBubble => bubbleIcon != null && bubbleIcon.sprite != null ? (Vector2)IconWorldBounds().center - (Vector2)bubble.position : Vector2.zero;
        public SpriteRenderer BubbleIcon => bubbleIcon;
        private Bounds IconWorldBounds()
        {
            var b = bubbleIcon.bounds;
            foreach (var part in bubbleIcon.GetComponentsInChildren<SpriteRenderer>()) if (part != bubbleIcon && part.sprite != null) b.Encapsulate(part.bounds);
            return b;
        }
        public Vector2 BubbleBodyCentre => new Vector2(bubbleBounds.center.x, bubbleBounds.center.y + bubbleBounds.size.y * BubbleTailShare * .5f);
        public int SortingOrder => visual != null ? visual.sortingOrder : 0;
        public float PatienceFill01 { get; private set; }
        public Color PatienceColor => patienceRenderer != null ? patienceRenderer.color : Color.clear;

        private void SetPatienceFill(float patience01)
        {
            if (patienceRenderer == null || patienceRenderer.sprite == null) return;
            float lost = 1 - Mathf.Clamp01(patience01);
            PatienceFill01 = lost;
            var unit = patienceRenderer.sprite.bounds;
            var size = new Vector2(bubbleBounds.size.x, Mathf.Max(.0001f, bubbleBounds.size.y * lost));
            var scale = new Vector3(size.x / Mathf.Max(.0001f, unit.size.x), size.y / Mathf.Max(.0001f, unit.size.y), 1);
            patienceFill.localScale = scale;
            Vector2 min = bubbleBounds.min;
            patienceFill.localPosition = new Vector3(min.x - unit.min.x * scale.x, min.y - unit.min.y * scale.y, 0);
            patienceRenderer.enabled = lost > .001f;
            patienceRenderer.color = Color.Lerp(new Color(1f, .62f, .6f, .7f), new Color(.86f, .12f, .14f, .95f), lost);
        }

        [Tooltip("World units kept between the bubble and the camera's edge (room for the arrow).")]
        [SerializeField, Min(0)] private float edgePad = .4f;
        [Tooltip("Share of the screen kept free of the bubble at the top and bottom, where the HUD is.")]
        [SerializeField, Range(0, .4f)] private float edgeHudTop = .2f, edgeHudBottom = .1f;
        private SpriteRenderer edgeArrow;
        public bool BubbleAtEdge { get; private set; }
        public SpriteRenderer EdgeArrow => edgeArrow;
        private static Sprite arrowSprite;

        private void LateUpdate()
        {
            BubbleAtEdge = false;
            var cam = Camera.main;
            bool waiting = bubble != null && bubble.gameObject.activeSelf && Current == Phase.Waiting;
            if (!waiting || cam == null || !cam.orthographic) { if (edgeArrow != null) edgeArrow.enabled = false; return; }
            Vector3 home = bubble.position;
            Vector3 vp = cam.WorldToViewportPoint(home);
            bool inView = vp.x > -.02f && vp.x < 1.02f && vp.y > -.02f && vp.y < 1.02f;
            if (inView) { if (edgeArrow != null) edgeArrow.enabled = false; return; }
            BubbleAtEdge = true;
            Vector2 lo = new Vector2(-.5f, 0), hi = new Vector2(.5f, 1);
            bool any = false;
            foreach (var r in bubble.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!r.enabled || r == edgeArrow) continue;
                Vector2 a = r.bounds.min - home, b = r.bounds.max - home;
                if (!any) { lo = a; hi = b; any = true; } else { lo = Vector2.Min(lo, a); hi = Vector2.Max(hi, b); }
            }
            Vector2 camMin = cam.ViewportToWorldPoint(new Vector3(0, edgeHudBottom, 0)), camMax = cam.ViewportToWorldPoint(new Vector3(1, 1 - edgeHudTop, 0));
            var at = new Vector3(Mathf.Clamp(home.x, camMin.x + edgePad - lo.x, camMax.x - edgePad - hi.x),
                                 Mathf.Clamp(home.y, camMin.y + edgePad - lo.y, camMax.y - edgePad - hi.y), home.z);
            bubble.position = at;
            if (edgeArrow == null) edgeArrow = BuildEdgeArrow();
            Vector2 centre = (Vector2)at + BubbleBodyCentre;
            Vector2 dir = ((Vector2)transform.position + Vector2.up - centre).normalized;
            edgeArrow.transform.position = centre + dir * .55f;
            edgeArrow.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90);
            edgeArrow.enabled = true;
        }

        private SpriteRenderer BuildEdgeArrow()
        {
            if (arrowSprite == null)
            {
                const int w = 16, h = 12;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "Order Edge Arrow" };
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float half = (h - y) * (w / 2f) / h;
                        float d = Mathf.Abs(x + .5f - w / 2f);
                        px[y * w + x] = d > half ? new Color32(0, 0, 0, 0) : d > half - 1.6f || y < 2 ? new Color32(48, 30, 18, 255) : new Color32(255, 232, 170, 255);
                    }
                tex.SetPixels32(px); tex.Apply(false);
                arrowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 32);
            }
            var sr = new GameObject("Edge Arrow").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(bubble, false);
            sr.sprite = arrowSprite; sr.sortingOrder = 30014;
            if (service != null && service.OverlayMaterial != null) sr.sharedMaterial = service.OverlayMaterial;
            return sr;
        }

        private void Update()
        {
            if (service == null) return;
            bool walking = false;
            switch (Current)
            {
                case Phase.Entering:
                case Phase.Leaving:
                    if (seating == Seating.StandingUp) break;
                    walking = Walk();
                    if (!walking && Current == Phase.Entering) Sit();
                    else if (!walking) { service.CustomerGone(this); Destroy(gameObject); return; }
                    break;
                case Phase.Waiting:
                    patience -= Time.deltaTime;
                    float capped=(float)RestaurantEconomy.ShortagePatience(patience,service.CanRecoverOrder(Order));
                    if(capped<patience&&!shortageShown){shortageShown=true;service.NotifyShortage();}
                    patience=capped;
                    float p = Patience01;
                    SetPatienceFill(p);
                    bubble.localPosition = new Vector3(p < .2f ? Mathf.Sin(Time.time * 40) * .025f : 0, 2.25f, 0);
                    UpdateWaitingMood(p);
                    if (patience <= 0) GiveUp();
                    break;
                case Phase.Eating:
                    eating -= Time.deltaTime;
                    if (eating <= 0) Pay();
                    break;
            }
            if (!AnimateSeat())
            {
                var frames = walking && look.walk.Length > 0 ? look.walk : look.idle;
                if (frames.Length > 0) visual.sprite = frames[(int)((Time.time + phase) * framesPerSecond) % frames.Length];
            }
            bool onSeat = Seated || StandingUp || Current == Phase.Waiting || Current == Phase.Eating;
            int order = 1000 - Mathf.RoundToInt(transform.position.y * 100) + (onSeat && Seat != null ? (Seat.sortBias != 0 ? Seat.sortBias : SeatBias) : 0);
            visual.sortingOrder = order;
            if (shadow != null) shadow.sortingOrder = order - 1;
        }

        private bool AnimateSeat()
        {
            if (seating == Seating.None || !UsesSeatingFrames) return false;
            var frames = SeatFrames; seatClock += Time.deltaTime; visual.flipX = false;
            if (seating == Seating.SittingDown)
            {
                int f = Mathf.Min(2, (int)(seatClock * 8));
                visual.sprite = frames[f];
                if (seatClock >= .375f) { seating = Seating.Seated; seatClock = 0; }
            }
            else if (seating == Seating.Seated) visual.sprite = frames[SitLoop[(int)((seatClock + phase) * 6) % SitLoop.Length]];
            else
            {
                int f = Mathf.Max(0, 2 - (int)(seatClock * 8));
                visual.sprite = frames[f];
                if (seatClock >= .375f) { seating = Seating.None; seatClock = 0; return false; }
            }
            return true;
        }

        private bool Walk()
        {
            if (path == null || step >= path.Length) return false;
            Vector2 position = transform.position, goal = path[step];
            Vector2 next = Vector2.MoveTowards(position, goal, speed * Time.deltaTime);
            if (Mathf.Abs(next.x - position.x) > .0001f) visual.flipX = next.x < position.x;
            transform.position = new Vector3(next.x, next.y, transform.position.z);
            if ((next - goal).sqrMagnitude < .0001f) step++;
            return true;
        }

        private void Sit()
        {
            transform.position = Seat.position;
            visual.flipX = !Seat.faceRight;
            if (UsesSeatingFrames) { seating = Seating.SittingDown; seatClock = 0; }
            Order = service.TakeOrder(this);
            if (Order == null) { Leave(); return; }
            Current = Phase.Waiting; patienceMax=service.PatienceFor(Kind);patience = patienceMax;
            bubbleIcon.sprite = service.IconOf(Order);
            if (bubbleIcon.sprite != null)
            {
                var dish = RestaurantService.LocalBounds(bubbleIcon);
                float k = .62f / Mathf.Max(.01f, Mathf.Max(dish.size.x, dish.size.y));
                bubbleIcon.transform.localScale = Vector3.one * k;
                float bodyY = bubbleBounds.center.y + bubbleBounds.size.y * BubbleTailShare * .5f;
                bubbleIcon.transform.localPosition = new Vector3(bubbleBounds.center.x - dish.center.x * k, bodyY - dish.center.y * k, 0);
            }
            bubble.gameObject.SetActive(true);
            service.Touch();
        }

        private void GiveUp()
        {
            Current = Phase.Leaving;
            bubble.gameObject.SetActive(false);
            service.CustomerGaveUp(this);
            Feel(MineDemo.VFX.CustomerEmotionDisplay.Emotion.Angry, 2.2f, false);
            if (emotion == null) service.Pop((Vector2)transform.position + Vector2.up * 2.2f, "Lâu quá!", new Color(1, .45f, .35f));
            StartLeaving();
        }

        public int LastPaid { get; private set; } = -1;

        private void Pay()
        {
            int tip = service.TipFor(Order,served01,Kind,ComboAtServe,quality);
            if(!service.CustomerPaid(this,Order.Price,tip)){Leave();return;}
            LastPaid = service.PracticeOnly?0:Order.Price+tip-RestaurantEconomy.Cost(Order.IsDrink);
            if(service.PracticeOnly)service.Pop((Vector2)transform.position+Vector2.up*1.8f,"Thực hành",new Color(.8f,.9f,1));
            else if (!service.PlayPayment(LastPaid,tip,(Vector2)transform.position+Vector2.up*.9f))
                service.Pop((Vector2)transform.position + Vector2.up * 2.2f, "+" + LastPaid + (tip > 0 ? " (tip " + tip + ")" : ""), new Color(1, .86f, .3f));
            Feel(served01 < .25f ? MineDemo.VFX.CustomerEmotionDisplay.Emotion.Disappointed : MineDemo.VFX.CustomerEmotionDisplay.Emotion.Happy, 1.5f, true);
            if (plate != null) Destroy(plate.gameObject);
            Leave();
        }

        private void Leave() { Current = Phase.Leaving; StartLeaving(); }

        private void StartLeaving()
        {
            if (Seated) { seating = Seating.StandingUp; seatClock = 0; }
            bubble.gameObject.SetActive(false);
            service.FreeSeat(this);
            path = service.PathOut(Seat); step = 0;
        }

        private float served01, quality = 1;

        public string InteractionPrompt =>
            WaitingForFood ? (service.Carrying(Order) ? "[F] Phục vụ " + Order.DisplayName.ToLowerInvariant() : "Khách chờ: " + Order.DisplayName.ToLowerInvariant()) : null;

        public void Interact(GameObject interactor) => TryServe();

        public bool TryServe()
        {
            if (!service.Serve(this, out quality)) return false;
            served01 = Patience01;
            Current = Phase.Eating; eating = service.EatSeconds;
            service.Touch();
            bubble.gameObject.SetActive(false);
            plate = service.Dish(Order, transform, Seat.dishSpot, Seat.dishOrder, .7f);
            Feel(served01 > .6f || quality > 1.01f ? MineDemo.VFX.CustomerEmotionDisplay.Emotion.Delighted :
                 served01 > .25f ? MineDemo.VFX.CustomerEmotionDisplay.Emotion.Happy : MineDemo.VFX.CustomerEmotionDisplay.Emotion.Surprised, 1.6f, false);
            return true;
        }
    }
}
