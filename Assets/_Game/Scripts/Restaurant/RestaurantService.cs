using System;
using System.Collections.Generic;
using System.Linq;
using MineDemo.Player;
using MineDemo.Progression;
using TMPro;
using UnityEngine;

namespace MineDemo.Restaurant
{
    public enum ServiceState { Closed, Open, Closing, Summary }

    [Serializable]
    public sealed class Seat
    {
        public Vector2 position;
        public Vector2 dishSpot;
        public int dishOrder;
        public int sortBias;
        public float laneX;
        public bool faceRight;
        [NonSerialized] public RestaurantCustomer occupant;
    }

    [Serializable]
    public sealed class CustomerLook
    {
        public Sprite[] idle = Array.Empty<Sprite>();
        public Sprite[] walk = Array.Empty<Sprite>();
        public Sprite[] seatLeft = Array.Empty<Sprite>();
        public Sprite[] seatRight = Array.Empty<Sprite>();
        public Sprite[] seatUp = Array.Empty<Sprite>();
        public Sprite[] seatDown = Array.Empty<Sprite>();
    }

    [DisallowMultipleComponent]
    public sealed class RestaurantService : MonoBehaviour
    {
        [Header("Menu")]
        [SerializeField] private RecipeDefinition[] recipes = Array.Empty<RecipeDefinition>();
        [Header("Service (placeholder numbers)")]
        [SerializeField, Min(10)] private float serviceSeconds = 150;
        [SerializeField] private Vector2 spawnInterval = new Vector2(5, 9);
        [SerializeField, Min(1)] private int maxCustomers = 6;
        [SerializeField, Min(5)] private float patienceSeconds = 45;
        [SerializeField, Min(.5f)] private float eatSeconds = 4;
        [Tooltip("Share of customers who order a drink when drinks are on the menu.")]
        [SerializeField, Range(0, 1)] private float drinkShare = .4f;
        [Header("Room")]
        [SerializeField] private Seat[] seats = Array.Empty<Seat>();
        [SerializeField] private Vector2 doorOutside = new Vector2(-3, -10.8f);
        [SerializeField] private Vector2 doorInside = new Vector2(-3, -7.9f);
        [SerializeField] private Vector2[] passSpots = Array.Empty<Vector2>();
        [SerializeField] private int passOrder = 700;
        [SerializeField] private Vector2 cookBarAnchor = new Vector2(-6.4f, 9.6f);
        [Header("Customers")]
        [SerializeField] private CustomerLook[] looks = Array.Empty<CustomerLook>();
        [SerializeField] private Material customerMaterial;
        [SerializeField] private Sprite shadowSprite;
        [Header("World UI")]
        [SerializeField] private Sprite bubbleSprite;
        [SerializeField] private Sprite barSprite;
        [SerializeField] private Material overlayMaterial;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField, Min(.1f)] private float dishSize = .7f;
        [Header("Codex customer feedback (VFX_CustomerEmotion per customer, VFX_CustomerPayment pooled)")]
        [SerializeField] private GameObject emotionPrefab;
        [SerializeField] private GameObject paymentPrefab;
        public GameObject EmotionPrefab => emotionPrefab;

        private readonly List<RecipeDefinition> offMenu = new List<RecipeDefinition>();
        private readonly HashSet<RecipeDefinition> activeMenu=new HashSet<RecipeDefinition>();
        private readonly Dictionary<RecipeDefinition, int> plan = new Dictionary<RecipeDefinition, int>();
        private readonly Dictionary<RecipeDefinition, int> sold = new Dictionary<RecipeDefinition, int>();
        public bool HasPlan => plan.Count > 0;
        public int Planned(RecipeDefinition r) => r != null && plan.TryGetValue(r, out int n) ? n : 0;
        public IReadOnlyDictionary<string, int> PlanById => plan.ToDictionary(kv => kv.Key.Id, kv => kv.Value);
        public int Sold(RecipeDefinition r) => r != null && sold.TryGetValue(r, out int n) ? n : 0;
        public bool SetPlan(IReadOnlyDictionary<string, int> portions)
        {
            if (State != ServiceState.Closed || portions == null) return false;
            if (recipes.Count(r => r.Unlocked && !r.IsDrink && portions.TryGetValue(r.Id, out int n) && n > 0) > MenuSlots)
            { Message?.Invoke(MenuSlotsText); return false; }
            plan.Clear(); offMenu.Clear();
            foreach (var r in recipes.Where(r => !r.IsDrink))
            {
                int n = portions.TryGetValue(r.Id, out int p) ? Mathf.Max(0, p) : 0;
                plan[r] = n;
                if (n == 0) offMenu.Add(r);
            }
            Changed?.Invoke();
            return true;
        }

        public struct DayTakings { public int day, income, expense; }
        private static readonly List<DayTakings> history = new List<DayTakings>();
        public static IReadOnlyList<DayTakings> History => history;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetHistory() => history.Clear();

        private readonly List<RecipeDefinition> queue = new List<RecipeDefinition>();
        private readonly List<KitchenReservation> reservations=new List<KitchenReservation>();
        private KitchenReservation lastReservation;
        private bool reservingIngredients;
        private readonly List<RecipeDefinition> ready = new List<RecipeDefinition>();
        private float carriedQuality = 1;
        private readonly List<RestaurantCustomer> customers = new List<RestaurantCustomer>();
        private RestaurantShiftLedger ledger;
        private RestaurantDay dayProfile;
        private bool lastCallShown;
        private readonly HashSet<GuestKind> greetedKinds=new HashSet<GuestKind>();
        public int CurrentDay { get { if(clock==null)clock=FindAnyObjectByType<MineDemo.World.HubTimeOfDay>();return clock!=null?clock.Day:1; } }
        public RestaurantDay DayProfile
        {
            get { if(ledger!=null&&State!=ServiceState.Closed)return ledger.Profile;
                if(dayProfile==null||dayProfile.Day!=CurrentDay)dayProfile=RestaurantEconomy.ForDay(CurrentDay);return dayProfile; }
        }
        private bool Lesson=>CurrentDay==1 && GameSession.EnsureInstance().TutorialActive;
        public bool PracticeOnly=>State==ServiceState.Closed ? Lesson&&GameSession.EnsureInstance().Restaurant.lastStartedDay==1 : ledger!=null&&ledger.Practice;
        public int GuestsAdmitted=>ledger?.Admitted??0;
        public int DrinkStock=>ledger?.DrinksRemaining??DayProfile.DrinkStock;
        public int Expenses=>ledger?.Costs??0;
        public int NetIncome=>Income-Expenses;
        public int BestStreak=>ledger?.BestStreak??0;
        public string DailyBrief=>PracticeOnly?"Ca học lại · không tiền/XP · nguyên liệu mẫu":$"Ngày {DayProfile.Day}: {DayProfile.Guests} khách · tối đa {MenuSlots} món · {DayProfile.DrinkStock} bia\nMón phổ thông nên ≤{RestaurantEconomy.Budget(GuestKind.Neighbour,DayProfile.Day)} vàng";
        public float PatienceFor(GuestKind kind)=>(float)RestaurantEconomy.Patience(DayProfile,kind);
        private readonly List<SpriteRenderer> passVisuals = new List<SpriteRenderer>();
        private SpriteRenderer carriedIcon;
        private PlayerInputController player;
        private Transform cookBar, cookFill;
        private SpriteRenderer cookIcon;
        private float spawnCountdown;
        private readonly KitchenTimer kitchenTimer=new KitchenTimer();

        public ServiceState State { get; private set; } = ServiceState.Closed;
        public float TimeLeft { get; private set; }
        public float ServiceSeconds => serviceSeconds;
        public IReadOnlyList<RecipeDefinition> Recipes => recipes.Where(r => r != null && r.Unlocked).ToArray();
        public IReadOnlyList<RecipeDefinition> Queue => queue;
        public IReadOnlyList<RecipeDefinition> Ready => ready;
        public RecipeDefinition Carried { get; private set; }
        public float CarriedQuality => Carried != null ? carriedQuality : 0;
        public bool CarryingDrink => Carried != null && Carried.IsDrink;
        public int Discarded { get; private set; }
        public event Action<RecipeDefinition> ItemDiscarded;
        public IReadOnlyList<RestaurantCustomer> Customers => customers;
        public IReadOnlyList<Seat> Seats => seats;
        public RecipeDefinition Cooking { get; private set; }
        public float CookProgress { get; private set; }
        public float Cook01 => Cooking != null ? Mathf.Clamp01(CookProgress / Cooking.CookSeconds) : 0;
        public int PassCapacity => passSpots.Length;
        public int Served { get; private set; }
        public int Lost { get; private set; }
        public int Income { get; private set; }
        public int Tips { get; private set; }
        public int Wasted { get; private set; }
        public TMP_FontAsset Font => font;
        public Sprite BubbleSprite => bubbleSprite;
        public Sprite BarSprite => barSprite;
        public Material OverlayMaterial => overlayMaterial;
        public float PatienceSeconds => patienceSeconds;
        public float EatSeconds => eatSeconds;
        public PlayerInputController Player => player != null ? player : player = FindAnyObjectByType<PlayerInputController>();
        public bool AutoSpawn { get; set; } = true;
        public event Action Changed;
        public event Action<string> Message;
        public event Action MenuRequested;

        private void Awake()
        {
            recipes = recipes.Concat(Resources.LoadAll<RecipeDefinition>("EarlyGameRecipes"))
                .Where(r => r != null).GroupBy(r => r.Id).Select(g => g.First()).ToArray();
        }

        private void Start()
        {
            GameSession.EnsureInstance();
            BuildCookBar();
            DressCook();
        }

        private MineDemo.VFX.GrandmotherCookVisualDisplay kitchenCook;
        public MineDemo.VFX.GrandmotherCookVisualDisplay KitchenCook => kitchenCook;
        private void DressCook()
        {
            var prefab = MineDemo.UI.FeedbackUILibrary.Instance != null ? MineDemo.UI.FeedbackUILibrary.Instance.grandmother : null;
            var cook = transform.Find("Cook");
            if (prefab == null || cook == null || kitchenCook != null) return;
            var old = cook.GetComponentInChildren<SpriteRenderer>();
            if (cook.TryGetComponent<MineDemo.World.VillagerWalker>(out var walker)) walker.enabled = false;
            var go = Instantiate(prefab, cook, false);
            go.name = "Grandmother Cook"; go.transform.localPosition = Vector3.zero;
            kitchenCook = go.GetComponentInChildren<MineDemo.VFX.GrandmotherCookVisualDisplay>(true);
            int order = 1000 - Mathf.RoundToInt(cook.position.y * 100f);
            foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (old != null) { sr.sortingLayerID = old.sortingLayerID; sr.sharedMaterial = old.sharedMaterial; }
                sr.sortingOrder = order + sr.sortingOrder;
            }
            if (old != null) old.enabled = false;
            kitchenCook?.SetCooking(false);
        }

        public bool OnMenu(RecipeDefinition recipe)
        {
            if(recipe==null||!recipe.Unlocked||!recipes.Contains(recipe)||offMenu.Contains(recipe))return false;
            if(State!=ServiceState.Closed&&activeMenu.Count>0)return activeMenu.Contains(recipe);
            if(recipe.IsDrink)return true;
            return recipes.Where(r=>r!=null&&r.Unlocked&&!r.IsDrink&&!offMenu.Contains(r)&&(Portions(r)>0||(ledger!=null&&Supply(r)>0)))
                .Take(MenuSlots).Contains(recipe);
        }
        public int MenuSlots => RestaurantEconomy.MenuSlotsForLevel(GameSession.EnsureInstance().Level.Level);
        public string MenuSlotsText => $"Cấp {GameSession.EnsureInstance().Level.Level}: thực đơn tối đa {MenuSlots} món" +
            (MenuSlots < 4 ? $" (cấp {(MenuSlots == 2 ? 4 : 9)} được {MenuSlots + 1} món)" : "");
        public void SetOnMenu(RecipeDefinition recipe, bool on)
        {
            if (recipe == null || !recipe.Unlocked || State != ServiceState.Closed) return;
            if (on && !recipe.IsDrink && !OnMenu(recipe) && recipes.Count(r => !r.IsDrink && OnMenu(r)) >= MenuSlots)
            { Message?.Invoke(MenuSlotsText); return; }
            var keep = recipes.Where(r => !r.IsDrink && OnMenu(r)).ToList();
            offMenu.Remove(recipe);
            if (!on) offMenu.Add(recipe);
            else foreach (var r in recipes.Where(r => r != recipe && !r.IsDrink && !keep.Contains(r))) offMenu.Add(r);
            Changed?.Invoke();
        }

        public static int Have(Mining.ResourceDefinition resource)
        {
            var game = GameSession.Instance;
            if (game == null || resource == null) return 0;
            return game.Inventory.GetQuantity(resource.Id) + game.Pantry.GetQuantity(resource.Id) + game.Storage.GetQuantity(resource.Id);
        }

        public int Portions(RecipeDefinition recipe)
        {
            if (recipe == null || !recipe.Unlocked) return 0;
            if (recipe.IsDrink) return DrinkStock;
            if (PracticeOnly) return 99;
            if (recipe.Ingredients.Length == 0) return 0;
            int n = int.MaxValue;
            if(recipe.Ingredients.Any(i=>i.resource==null||i.amount<=0))return 0;
            foreach (var i in RestaurantEconomy.GroupCosts(recipe.Ingredients.Select(x=>new KeyValuePair<string,int>(x.resource.Id,x.amount))))
                n = Mathf.Min(n,Have(GameSession.Instance.Configuration.FindResource(i.Key))/i.Value);
            if (HasPlan) n = Mathf.Min(n, Planned(recipe));
            return n;
        }

        public int MenuPortions => recipes.Where(OnMenu).Sum(Portions);

        private bool TakeIngredients(RecipeDefinition recipe)
        {
            var game = GameSession.Instance;
            if (game == null || reservingIngredients || Portions(recipe) < 1) return false;
            void Take(string id,int amount)
            {
                if(PracticeOnly)return;
                var resource=game.Configuration.FindResource(id);
                int fromBag = Mathf.Min(amount, game.Inventory.GetQuantity(id));
                if (fromBag > 0) game.Inventory.TryRemove(resource, fromBag);
                int left = amount - fromBag, fromPantry = Mathf.Min(left, game.Pantry.GetQuantity(id));
                if (fromPantry > 0) game.Pantry.TryRemove(id, fromPantry);
                if (left - fromPantry > 0) game.Storage.TryRemove(id, left - fromPantry);
            }
            reservingIngredients=true;
            try
            {
                bool reserved=KitchenReservation.TryCreate(recipe.Ingredients.Select(x=>new KeyValuePair<string,int>(x.resource.Id,x.amount)),
                    id=>PracticeOnly?int.MaxValue:Have(game.Configuration.FindResource(id)),Take,ReturnIngredient,out lastReservation);
                if(reserved&&HasPlan)plan[recipe]=Planned(recipe)-1;
                return reserved;
            }
            finally{reservingIngredients=false;}
        }

        private void ReturnIngredient(string id,int amount)
        {
            var game = GameSession.Instance;
            if(game==null||PracticeOnly)return;
            var resource=game.Configuration.FindResource(id);
            RestaurantEconomy.ReturnAmount(amount,n=>game.Inventory.Add(resource,n),n=>
            {int accepted=Mathf.Min(n,game.Pantry.SpaceFor(id));if(accepted>0)game.Pantry.Add(id,accepted);return accepted;},n=>game.Storage.Add(id,n));
        }
        private void RefundIngredients(RecipeDefinition recipe,KitchenReservation reservation)
        {
            if(reservation!=null&&reservation.Cancel(ReturnIngredient)&&HasPlan&&plan.ContainsKey(recipe))plan[recipe]++;
        }

        public void RequestMenu() { if (State == ServiceState.Closed) MenuRequested?.Invoke(); }

        public const float OpensAt = 19;
        private MineDemo.World.HubTimeOfDay clock;
        public bool TooEarly
        {
            get
            {
                if (clock == null) clock = FindAnyObjectByType<MineDemo.World.HubTimeOfDay>();
                return clock != null && clock.Hour < OpensAt && clock.Hour >= 5;
            }
        }
        public const string TooEarlyText = "Nhà hàng chỉ mở cửa từ 19:00. Bấm vào đồng hồ (phím K) để bỏ qua tới 19:00.";

        public bool CanOpen => State == ServiceState.Closed && !TooEarly && seats.Length > 0 &&
            GameSession.EnsureInstance().Restaurant.CanOpen(CurrentDay,Lesson) && recipes.Any(r=>!r.IsDrink&&OnMenu(r)&&Portions(r)>0);
        public string OpenFailureReason=>TooEarly?TooEarlyText:!GameSession.EnsureInstance().Restaurant.CanOpen(CurrentDay,Lesson)?
            "Hôm nay đã phục vụ một ca. Nghỉ ngơi rồi đón khách ngày mai.":"Cần chuẩn bị ít nhất một món ăn trước khi mở cửa.";

        public bool Open()
        {
            if (!CanOpen){Message?.Invoke(OpenFailureReason);return false;}
            var selectedMenu=recipes.Where(OnMenu).ToArray();
            var game=GameSession.EnsureInstance();
            if(!game.Restaurant.TryOpen(CurrentDay,Lesson,out bool practice))return false;
            ledger=new RestaurantShiftLedger(DayProfile,practice);
            activeMenu.Clear();foreach(var r in selectedMenu)activeMenu.Add(r);
            serviceSeconds=ledger.Profile.Seconds;patienceSeconds=ledger.Profile.Patience;
            drinkShare=(float)ledger.Profile.DrinkStock/ledger.Profile.Guests;
            lastCallShown=false;
            greetedKinds.Clear();
            State = ServiceState.Open; TimeLeft = serviceSeconds; spawnCountdown = 1.5f;
            Served = Lost = Income = Tips = Wasted = Discarded = 0;
            sold.Clear();
            Message?.Invoke("Nhà hàng mở cửa!");
            Changed?.Invoke();
            return true;
        }

        public void StopService()
        {
            if (State != ServiceState.Open) return;
            ledger?.Close();
            State = ServiceState.Closing; TimeLeft = 0;
            Message?.Invoke("Hết giờ phục vụ: không nhận thêm khách.");
            Changed?.Invoke();
        }

        public void CloseSummary()
        {
            if (State != ServiceState.Summary) return;
            bool practice = PracticeOnly;
            State = ServiceState.Closed;
            MineDemo.World.ChapterOne.ShiftClosed(practice);
            Changed?.Invoke();
            MineDemo.Progression.SaveGame.Save();
        }

        private void FinishService()
        {
            for(int i=0;i<queue.Count;i++)RefundIngredients(queue[i],reservations[i]);
            Wasted = Discarded + ready.Count + (Carried != null ? 1 : 0) + (Cooking != null ? 1 : 0);
            queue.Clear();reservations.Clear(); ready.Clear(); Carried = null; Cooking = null; CookProgress = 0; ActivePour = null;
            RefreshPass(); RefreshCarried();
            var clock = FindAnyObjectByType<MineDemo.World.HubTimeOfDay>();
            history.Add(new DayTakings { day = ledger.Profile.Day, income = Income, expense = Expenses });
            plan.Clear();
            State = ServiceState.Summary;
            Changed?.Invoke();
        }

        private void Update()
        {
            if (State == ServiceState.Open)
            {
                TimeLeft -= Time.deltaTime;
                if(TimeLeft<30&&!lastCallShown){lastCallShown=true;Message?.Invoke("Đợt khách cuối — phục vụ nốt các món đang chờ!");}
                if (TimeLeft <= 0) StopService();
                else if (AutoSpawn && (spawnCountdown -= Time.deltaTime) <= 0)
                {
                    TrySpawnCustomer();
                    spawnCountdown = (float)RestaurantEconomy.ArrivalGap(ledger.Profile,ledger.Admitted);
                }
                if(ledger.Admitted>=ledger.Profile.Guests || (customers.Count==0&&!recipes.Any(CanOffer)))StopService();
            }
            if (State == ServiceState.Closing && customers.Count == 0) FinishService();
            RefillMissingOrders();
            Cook(Time.deltaTime);
            UpdateCookBar();
            LayoutCarried();
            UpdateCarryPose();
        }

        private void Cook(float dt)
        {
            if (Cooking == null && queue.Count > 0 && ready.Count < passSpots.Length)
            {
                Cooking = queue[0];reservations[0].StartCooking();reservations.RemoveAt(0);queue.RemoveAt(0); CookProgress = 0;
                kitchenTimer.Reset();
                Changed?.Invoke();
            }
            if (Cooking == null) return;
            bool cooked=kitchenTimer.Advance(dt,Cooking.CookSeconds,ready.Count<passSpots.Length);
            CookProgress=(float)kitchenTimer.Progress;
            if(!cooked)return;
            ready.Add(Cooking); Cooking = null; CookProgress = 0;
            MineDemo.VFX.ActionFeedback.Pop("Món xong!",(Vector3)cookBarAnchor+Vector3.up*.6f,new Color(.6f,1,.55f),.65f);
            RefreshPass();
            Message?.Invoke(ready[ready.Count - 1].DisplayName + " đã xong, ở quầy ra món.");
            Changed?.Invoke();
        }

        private void RefillMissingOrders()
        {
            if(State!=ServiceState.Open&&State!=ServiceState.Closing)return;
            foreach(var group in customers.Where(c=>c!=null&&c.WaitingForFood&&!c.Order.IsDrink).GroupBy(c=>c.Order))
            {
                var recipe=group.Key;int missing=RestaurantEconomy.MissingTickets(Supply(recipe),group.Count());
                for(int i=0;i<missing;i++)
                {if(!TakeIngredients(recipe))break;queue.Add(recipe);reservations.Add(lastReservation);}
            }
        }
        internal bool CanRecoverOrder(RecipeDefinition recipe)=>recipe!=null&&(Supply(recipe)>0||Portions(recipe)>0);
        internal void NotifyShortage()=>Message?.Invoke("Không còn đủ hàng cho đơn này — khách sẽ rời quán sớm, không cần chờ hết ca.");

        public RestaurantCustomer TrySpawnCustomer()
        {
            if (State != ServiceState.Open || ledger==null || ledger.Admitted>=ledger.Profile.Guests ||
                customers.Count >= Mathf.Min(maxCustomers,ledger.Profile.Concurrent) || looks.Length == 0) return null;
            if (!recipes.Any(CanOffer)) return null;
            var free = seats.Where(s => s.occupant == null).ToArray();
            if (free.Length == 0) return null;
            var seat = free[UnityEngine.Random.Range(0, free.Length)];
            string guest = !PracticeOnly && storyGuestShift != ledger ? MineDemo.World.ChapterOne.GuestWanted : null;
            var look = guest != null ? StoryLook(guest) : looks[UnityEngine.Random.Range(0, looks.Length)];
            var go = new GameObject(guest != null ? "Customer (" + guest + ")" : "Customer");
            go.transform.SetParent(transform, false);
            go.transform.position = doorOutside;
            var customer = go.AddComponent<RestaurantCustomer>();
            var kind=RestaurantEconomy.Kind(ledger.Profile.Day,ledger.Admitted);
            if(!ledger.TryAdmit(customer.GetInstanceID())){Destroy(go);return null;}
            seat.occupant = customer;
            customers.Add(customer);
            customer.StoryGuest = guest;
            if (guest != null) storyGuestShift = ledger;
            customer.Begin(this, seat, look, PathTo(seat), customerMaterial, shadowSprite,kind);
            if (guest != null)
                MineDemo.VFX.ActionFeedback.Pop(MineDemo.World.ChapterOne.GuestName(guest),customer.transform.position+Vector3.up*1.9f,new Color(1,.92f,.62f),1);
            if(kind!=GuestKind.Neighbour&&greetedKinds.Add(kind))
                MineDemo.VFX.ActionFeedback.Pop(kind==GuestKind.Worker?"Thợ bến ghé quán":kind==GuestKind.Traveller?"Khách đường xa":"Khách sành ăn",customer.transform.position+Vector3.up*1.7f,new Color(1,.86f,.5f),1);
            Changed?.Invoke();
            return customer;
        }

        private object storyGuestShift;
        public Material CustomerMaterial => customerMaterial;
        public CustomerLook StoryLook(string guest)
        {
            if (looks.Length == 0) return null;
            string want = guest == MineDemo.World.ChapterOne.Sailor ? "VillagerM4" : "VillagerM1";
            var hit = looks.FirstOrDefault(l => l != null && l.idle != null && l.idle.Length > 0 && l.idle[0] != null && l.idle[0].name.StartsWith(want, StringComparison.Ordinal));
            return hit ?? looks[guest == MineDemo.World.ChapterOne.Sailor ? looks.Length - 1 : 0];
        }

        private Vector2[] PathTo(Seat seat) => new[]
        {
            doorInside, new Vector2(seat.laneX, doorInside.y), new Vector2(seat.laneX, seat.position.y), seat.position,
        };

        internal Vector2[] PathOut(Seat seat) => PathTo(seat).Reverse().Skip(1).Append(doorOutside).ToArray();

        private int Waiting(RecipeDefinition r) => customers.Count(c => c.WaitingForFood && c.Order == r);
        private int Supply(RecipeDefinition r) => queue.Count(x => x == r) + (Cooking == r ? 1 : 0) + ready.Count(x => x == r) + (Carried == r ? 1 : 0) + (r.IsDrink&&ActivePour!=null?1:0);

        public bool CanOffer(RecipeDefinition r) => OnMenu(r) && (r.IsDrink ? DrinkStock+Supply(r)>Waiting(r) : Supply(r)>Waiting(r)||Portions(r)>0);

        internal RecipeDefinition TakeOrder(RestaurantCustomer customer)
        {
            RecipeDefinition r = null;
            if (customer.StoryGuest != null)
            {
                string favourite = MineDemo.World.ChapterOne.GuestFavourite(customer.StoryGuest);
                r = recipes.FirstOrDefault(x => x != null && x.Id == favourite && CanOffer(x));
                if (r == null && customer.StoryGuest == MineDemo.World.ChapterOne.Sailor)
                    r = recipes.Where(x => x != null && CanOffer(x)).OrderBy(x => x.IsDrink ? 1 : 0).ThenByDescending(x => x.Price).FirstOrDefault();
            }
            if (r == null)
            {
                var options = recipes.Where(x=>CanOffer(x)&&x.Price<=RestaurantEconomy.Budget(customer.Kind,DayProfile.Day)).ToArray();
                if (options.Length == 0)
                {if(ledger.TryLose(customer.GetInstanceID()))Lost++;Message?.Invoke("Khách chưa tìm được món hợp túi tiền — nên giữ một món phổ thông.");return null;}
                var drinks = options.Where(x => x.IsDrink).ToArray(); var dishes = options.Where(x => !x.IsDrink).ToArray();
                var group = drinks.Length > 0 && (dishes.Length == 0 || UnityEngine.Random.value < drinkShare) ? drinks : dishes;
                r = group[UnityEngine.Random.Range(0, group.Length)];
            }
            if (!r.IsDrink && RestaurantEconomy.NeedsKitchenTicket(Supply(r),Waiting(r)))
            {
                if (!TakeIngredients(r)) return null;
                queue.Add(r);
                reservations.Add(lastReservation);
            }
            Changed?.Invoke();
            return r;
        }

        internal void CustomerGaveUp(RestaurantCustomer customer)
        {
            if(customer==null||ledger==null||!ledger.TryLose(customer.GetInstanceID()))return;
            Lost++;
            var r = customer.Order;
            if (r != null && Supply(r) > Waiting(r) && queue.LastIndexOf(r) is int i && i >= 0)
            {var reservation=reservations[i];queue.RemoveAt(i);reservations.RemoveAt(i);RefundIngredients(r,reservation);}
            Message?.Invoke("Một khách bỏ về vì chờ quá lâu.");
            Changed?.Invoke();
        }

        internal bool CustomerPaid(RestaurantCustomer customer, int price, int tip)
        {
            var game = GameSession.Instance;
            if(customer==null||customer.Order==null||game==null||ledger==null)return false;
            if(!ledger.TryPay(customer.GetInstanceID(),customer.Order.Price,tip,customer.Order.ServeXp,customer.Order.IsDrink,
                int.MaxValue-game.CurrentCoins,out var receipt))return false;
            Served++; Income += receipt.Gross; Tips += receipt.Tip;
            if (customer != null && customer.Order != null) sold[customer.Order] = Sold(customer.Order) + 1;
            if (!PracticeOnly) MineDemo.World.ChapterOne.DishSold(customer.Order);
            if (!PracticeOnly && customer.StoryGuest != null) MineDemo.World.ChapterOne.GuestPaid(customer.StoryGuest);
            CharacterLevel.Award(receipt.Xp);
            game.CreditCoins(receipt.Net);
            Changed?.Invoke();
            return true;
        }

        internal void CustomerGone(RestaurantCustomer customer)
        {
            customers.Remove(customer);
            if (customer.Seat != null && customer.Seat.occupant == customer) customer.Seat.occupant = null;
            Changed?.Invoke();
        }

        internal void FreeSeat(RestaurantCustomer customer)
        {
            if (customer.Seat != null && customer.Seat.occupant == customer) customer.Seat.occupant = null;
        }

        public int TipFor(RecipeDefinition r,float patience01,GuestKind kind=GuestKind.Neighbour,int streak=0,float quality=1) =>
            RestaurantEconomy.Tip(r.Price,patience01,kind,streak,r.IsDrink,quality);

        public bool Carrying(RecipeDefinition r) => r != null && Carried == r;
        private string HandsFull => "Tay đang bưng " + Carried.DisplayName.ToLowerInvariant() + " · giữ [G] để bỏ.";

        public bool TakeFromPass()
        {
            if (State != ServiceState.Open && State != ServiceState.Closing) return false;
            if (Carried == null && ready.Count > 0)
            {
                int i = ready.FindIndex(r => Waiting(r) > 0);
                if (i < 0) i = 0;
                Carried = ready[i]; carriedQuality = 1; ready.RemoveAt(i);
                MineDemo.VFX.ActionFeedback.Pop("Đã lấy món",Player!=null?Player.transform.position+Vector3.up*1.5f:Vector3.zero,new Color(.9f,.95f,1),.45f);
                RefreshPass(); RefreshCarried();
                Changed?.Invoke();
                return true;
            }
            if (Carried != null && !Carried.IsDrink && ready.Count < passSpots.Length)
            {
                var r = Carried; Carried = null; ready.Add(r);
                RefreshPass(); RefreshCarried();
                Message?.Invoke("Đặt lại " + r.DisplayName + " lên quầy.");
                Changed?.Invoke();
                return true;
            }
            Message?.Invoke(Carried != null ? HandsFull : "Chưa có món nào xong.");
            return false;
        }

        public bool Discard()
        {
            if (Carried == null) return false;
            var r = Carried; Carried = null; carriedQuality = 1; Discarded++;
            ledger?.Waste();
            RefreshCarried();
            ItemDiscarded?.Invoke(r);
            Message?.Invoke("Đã bỏ " + r.DisplayName.ToLowerInvariant() + ".");
            Changed?.Invoke();
            return true;
        }

        public string PassPrompt
        {
            get
            {
                switch (State)
                {
                    case ServiceState.Closed: return "[F] Thực đơn · Mở cửa";
                    case ServiceState.Summary: return null;
                }
                if (Carried == null && ready.Count > 0) return "[F] Lấy " + ready[0].DisplayName.ToLowerInvariant() + (ready.Count > 1 ? $" ({ready.Count} món chờ)" : "");
                if (Carried != null && !Carried.IsDrink && ready.Count < passSpots.Length) return "[F] Đặt lại món lên quầy";
                return Carried != null ? "Tay đang bưng đồ" : "Đang nấu…";
            }
        }

        internal bool Serve(RestaurantCustomer customer, out float quality)
        {
            quality = 1;
            if (customer == null || !customer.WaitingForFood || !Carrying(customer.Order)) return false;
            if(ledger==null||!ledger.TryServe(customer.GetInstanceID(),customer.Patience01>.6f,out int streak))return false;
            customer.ComboAtServe=streak;
            if(streak==3||streak==5)MineDemo.VFX.ActionFeedback.Pop($"Phục vụ nhịp nhàng ×{streak}",customer.transform.position+Vector3.up*1.7f,new Color(1,.85f,.3f),1);
            quality = carriedQuality;
            Carried = null; carriedQuality = 1;
            RefreshCarried();
            Changed?.Invoke();
            return true;
        }

        public BeerPour ActivePour { get; private set; }
        public PourGrade LastPourGrade { get; private set; }
        public event Action PourStarted;
        public RecipeDefinition Drink => recipes.FirstOrDefault(r => r.IsDrink && OnMenu(r));
        public int DrinksWanted => customers.Count(c => c.WaitingForFood && c.Order.IsDrink);

        public string TapPrompt
        {
            get
            {
                if (State != ServiceState.Open && State != ServiceState.Closing) return State == ServiceState.Closed ? "Vòi bia (mở cửa để rót)" : null;
                if (Drink == null) return "Bia không có trong thực đơn";
                if (ActivePour != null) return null;
                return Carried != null ? "Tay đang bưng đồ" : "[F] Rót " + Drink.DisplayName.ToLowerInvariant();
            }
        }

        public bool StartPour()
        {
            if ((State != ServiceState.Open && State != ServiceState.Closing) || Drink == null || ActivePour != null) return false;
            if (Carried != null) { Message?.Invoke(HandsFull); return false; }
            if(ledger==null||!ledger.TryPour()){Message?.Invoke("Hết bia hôm nay — thêm món ăn hoặc phục vụ nốt khách.");return false;}
            ActivePour = new BeerPour();
            PourStarted?.Invoke();
            return true;
        }

        public bool CompletePour()
        {
            if (ActivePour == null || !ActivePour.Full) return false;
            LastPourGrade = ActivePour.Grade;
            Carried = Drink; carriedQuality = BeerPour.Quality(LastPourGrade);
            ActivePour = null;
            RefreshCarried();
            Message?.Invoke($"{Drink.DisplayName}: {BeerPour.Label(LastPourGrade)}");
            Changed?.Invoke();
            return true;
        }

        internal void Touch() => Changed?.Invoke();

        public void CancelPour() { if (ActivePour == null) return; ActivePour = null;ledger?.Waste(); Changed?.Invoke(); }

        public SpriteRenderer Dish(RecipeDefinition r, Transform parent, Vector2 at, int order, float size)
        {
            var sr = new GameObject(r.DisplayName).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false); sr.transform.position = at;
            sr.sprite = IconOf(r); sr.sortingOrder = order;
            if (overlayMaterial != null) sr.sharedMaterial = overlayMaterial;
            if (sr.sprite != null) { var b = LocalBounds(sr); sr.transform.localScale = Vector3.one * (size / Mathf.Max(.01f, Mathf.Max(b.size.x, b.size.y))); }
            return sr;
        }

        [Header("Beer icon (Codex CulinaryUI/Tankard)")]
        [SerializeField] private Sprite beerMug;
        public Sprite BeerMug => beerMug;
        public Sprite IconOf(RecipeDefinition r) => r == null ? null : r.IsDrink && beerMug != null ? beerMug : r.Dish;

        public static Bounds LocalBounds(SpriteRenderer icon)
        {
            var b = icon.sprite != null ? icon.sprite.bounds : new Bounds();
            foreach (Transform child in icon.transform)
                if (child.TryGetComponent<SpriteRenderer>(out var part) && part.sprite != null)
                {
                    var pb = part.sprite.bounds; float s = child.localScale.x;
                    b.Encapsulate(new Bounds(child.localPosition + pb.center * s, pb.size * s));
                }
            return b;
        }

        private void RefreshPass()
        {
            foreach (var v in passVisuals) if (v != null) Destroy(v.gameObject);
            passVisuals.Clear();
            for (int i = 0; i < ready.Count && i < passSpots.Length; i++) passVisuals.Add(Dish(ready[i], transform, passSpots[i], passOrder + i, dishSize));
        }

        private void RefreshCarried()
        {
            if (carriedIcon != null) Destroy(carriedIcon.gameObject);
            carriedIcon = Carried != null ? Dish(Carried, transform, Vector2.zero, 30050, .4f) : null;
            LayoutCarried();
        }

        private MineDemo.Player.HunterCharacterAnimator carryAnimator;
        public SpriteRenderer CarriedIcon => carriedIcon;
        [Tooltip("Height of the carried dish / beer icon above the Player's feet: just over the head.")]
        [SerializeField, Min(.5f)] private float carriedHeight = 1.95f;
        public MineDemo.Player.HunterCharacterAnimator.CarryPose CarryPose => Carried == null ? MineDemo.Player.HunterCharacterAnimator.CarryPose.None : Carried.IsDrink ? MineDemo.Player.HunterCharacterAnimator.CarryPose.Beer : MineDemo.Player.HunterCharacterAnimator.CarryPose.Tray;
        private void UpdateCarryPose()
        {
            if (carryAnimator == null && Player != null) Player.TryGetComponent(out carryAnimator);
            if (carryAnimator != null) carryAnimator.Carry = CarryPose;
        }

        private void LayoutCarried()
        {
            if (carriedIcon == null || Player == null) return;
            carriedIcon.transform.position = (Vector2)Player.transform.position + new Vector2(0, carriedHeight + Mathf.Sin(Time.time * 3) * .03f);
        }

        private void BuildCookBar()
        {
            if (barSprite == null) return;
            cookBar = new GameObject("Cook Progress").transform; cookBar.SetParent(transform, false); cookBar.position = cookBarAnchor;
            Part(cookBar, "Frame", new Color(.16f, .11f, .08f), -.65f, 1.3f, .24f, 30000);
            Part(cookBar, "Track", new Color(.32f, .24f, .17f), -.6f, 1.2f, .13f, 30001);
            cookFill = Part(cookBar, "Fill", new Color(.98f, .7f, .28f), -.6f, 0, .13f, 30002);
            cookIcon = new GameObject("Dish").AddComponent<SpriteRenderer>();
            cookIcon.transform.SetParent(cookBar, false); cookIcon.transform.localPosition = new Vector3(-.95f, 0, 0); cookIcon.sortingOrder = 30003;
            if (overlayMaterial != null) cookIcon.sharedMaterial = overlayMaterial;
            cookBar.gameObject.SetActive(false);
        }

        internal Transform Part(Transform parent, string name, Color color, float x, float width, float height, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false); sr.transform.localPosition = new Vector3(x, 0, 0); sr.transform.localScale = new Vector3(width, height, 1);
            sr.sprite = barSprite; sr.color = color; sr.sortingOrder = order;
            if (overlayMaterial != null) sr.sharedMaterial = overlayMaterial;
            return sr.transform;
        }

        private void UpdateCookBar()
        {
            if (kitchenCook != null && kitchenCook.Cooking != (Cooking != null)) kitchenCook.SetCooking(Cooking != null);
            if (cookBar == null) return;
            cookBar.gameObject.SetActive(Cooking != null);
            if (Cooking == null) return;
            cookFill.localScale = new Vector3(1.2f * Cook01, cookFill.localScale.y, 1);
            if (cookIcon.sprite != Cooking.Dish)
            {
                cookIcon.sprite = Cooking.Dish;
                if (Cooking.Dish != null) cookIcon.transform.localScale = Vector3.one * (.5f / Mathf.Max(.01f, Mathf.Max(Cooking.Dish.bounds.size.x, Cooking.Dish.bounds.size.y)));
            }
        }

        private readonly List<MineDemo.VFX.PaymentBurstDisplay> payments = new List<MineDemo.VFX.PaymentBurstDisplay>();
        public int PaymentsPlayed { get; private set; }
        public int PaymentPoolSize => payments.Count;
        public MineDemo.VFX.PaymentBurstDisplay LastPayment { get; private set; }
        internal bool PlayPayment(int total, int tip, Vector2 at)
        {
            if (paymentPrefab == null || total <= 0) return false;
            var burst = payments.FirstOrDefault(p => p != null && !p.IsPlaying);
            if (burst == null)
            {
                var go = Instantiate(paymentPrefab, transform); go.name = "Payment Burst";
                burst = go.GetComponentInChildren<MineDemo.VFX.PaymentBurstDisplay>(true);
                if (burst == null) { Destroy(go); return false; }
                if (burst.amountLabel != null) burst.amountLabel.alignment = TMPro.TextAlignmentOptions.Bottom;
                if (burst.tipLabel != null) burst.tipLabel.alignment = TMPro.TextAlignmentOptions.Top;
                if (overlayMaterial != null)
                {
                    foreach (var sr in burst.coins) sr.sharedMaterial = overlayMaterial;
                    foreach (var sr in burst.glints) sr.sharedMaterial = overlayMaterial;
                }
                burst.SetSorting(SortingLayer.NameToID("Default"), 30030);
                payments.Add(burst);
            }
            burst.PlayAt(total, tip, at);
            PaymentsPlayed++; LastPayment = burst;
            return true;
        }

        internal void Pop(Vector2 at, string text, Color color)
        {
            if (font == null) return;
            var t = new GameObject("Pop").AddComponent<TextMeshPro>();
            t.transform.SetParent(transform, false); t.transform.position = at;
            t.font = font; t.fontSize = 5; t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center; t.color = color; t.text = text;
            t.rectTransform.sizeDelta = new Vector2(4, 1); t.sortingOrder = 30100;
            t.gameObject.AddComponent<RestaurantPop>();
        }
    }

    public sealed class RestaurantPop : MonoBehaviour
    {
        private float age;
        private TMP_Text text;
        private void Awake() => text = GetComponent<TMP_Text>();
        private void Update()
        {
            age += Time.deltaTime;
            transform.position += Vector3.up * Time.deltaTime * .8f;
            if (text != null) text.alpha = Mathf.Clamp01(1.6f - age);
            if (age > 1.6f) Destroy(gameObject);
        }
    }
}
