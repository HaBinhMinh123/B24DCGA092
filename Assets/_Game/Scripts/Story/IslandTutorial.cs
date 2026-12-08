using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MineDemo.Dialogue;
using MineDemo.Hunting;
using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.Restaurant;
using MineDemo.UI;
using MineDemo.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Step = MineDemo.Progression.GameSession.IslandLesson;

namespace MineDemo.World
{
    public sealed class IslandTutorial : MonoBehaviour
    {
        public enum Area { Hub, Home, Hunt, Restaurant }
        public PlayerInputController player;
        public Transform guide;
        public Vector3[] guideRoute;
        public bool home;
        public Area area;
        public IslandArrivalCinematic arrivalPrefab;
        [Tooltip("Codex's story shots played in order as the opening film of a new game, before the harbor arrival.")]
        public GameObject[] openingFilm = System.Array.Empty<GameObject>();
        public OpeningFilm Film { get; private set; }
        public DialogueUI dialogue;
        public DialogueDefinition islandIntroduction;
        public StorageChest chest;
        public ChestUI chestUI;
        public ResourceDefinition supplies;
        public TMP_FontAsset font;
        public float guideSpeed = 2.4f;
        [Header("Codex story UI")]
        public GameObject storyPrefab;
        public GameObject warningPrefab;
        public GameObject guidePrefab;
        public GameObject hintPrefab;
        GameObject hint;
        TMP_Text[] hintTexts;
        public bool HintShown => hint != null && hint.activeSelf;
        public RectTransform HintRect => hint != null ? (RectTransform)hint.transform : null;
        public GameObject butcherCard, pickupCard, staminaCard, beerCard;
        public Sprite elderPortrait;
        [Tooltip("Codex Visual_GrandfatherChef: the elder's look (Idle / Walk in four directions), driven from his real movement.")]
        public GameObject elderVisualPrefab;

        const string Elder = "Ông lão";
        GameSession Session => GameSession.EnsureInstance();
        Area Where => home && area == Area.Hub ? Area.Home : area;

        GameObject overlay;
        Image transition;
        TutorialGuideDisplay panel;
        RectTransform panelRect;
        GameObject card;
        GameObject cardPrefab;
        GameObject talk;
        bool advance, skip;
        bool ownsMovementLock;
        Canvas[] hiddenCanvases;
        GameObject cinema;

        readonly List<Vector3> path = new List<Vector3>();
        int waypoint;
        Step escortFor = Step.None;
        Vector3? doorIn;
        bool greeted, huntIntro;
        float bob;

        Vector3 lastPlayerPosition;
        float walked;
        int meatBefore = -1, forageBefore = -1, pantryBefore = -1;
        bool served, discarded, pourStarted, poured, sawSummary;
        RestaurantService service;
        RestaurantHUD restaurantHud;
        BackpackUI backpack;
        HomeBed bed;
        bool busy, weightTalk;

        public string Objective { get; private set; } = "";
        public bool GuideWaiting { get; private set; }
        public bool Talking => talk != null || gift != null || busy && Cinematic;
        public string TalkLine { get; private set; }
        public bool EscortDone => escortFor != Step.None && waypoint >= path.Count;
        public Vector3 EscortTarget => path.Count > 0 ? path[path.Count - 1] : transform.position;
        public IReadOnlyList<Vector3> EscortPath => path;
        public string CardShown => card != null ? cardPrefab.name : null;
        public RectTransform Panel => panelRect;
        public RectTransform CardRect => card != null ? (RectTransform)card.transform : null;

        public void ContinueDialogue() { advance = true; if (gift != null && gift.CanAcknowledge) gift.Acknowledge(); }
        public void CloseDialogue() => skip = true;

        IEnumerator Start()
        {
            DressElder();
            if (!Session.TutorialActive)
            {
                if (guide) guide.gameObject.SetActive(false);
                if (StoryAllowed) { CreateOverlay(); overlay.SetActive(false); }
                if (QuestLessonRunning && Where == Area.Hub) { while (SceneTransition.IsLoading) yield return null; yield return null; StartQuestLesson(); }
                yield break;
            }
            CreateOverlay();
            if (guide) guide.gameObject.SetActive(false);
            backpack = FindAnyObjectByType<BackpackUI>(FindObjectsInactive.Include);
            if (Where == Area.Hub && Session.TutorialStep == Step.Arrival) yield return PlayArrival();
            while (SceneTransition.IsLoading) yield return null;
            yield return null;
            switch (Where)
            {
                case Area.Hub: StartHub(); break;
                case Area.Home: StartHome(); break;
                case Area.Hunt: StartHunt(); break;
                default: StartRestaurant(); break;
            }
            lastPlayerPosition = player.transform.position;
            yield return Fade(0);
        }

        void StartHub()
        {
            var step = Session.TutorialStep;
            if (step <= Step.FollowGuide)
            {
                var harbor = FindAnyObjectByType<HarborArrival>();
                if (harbor != null)
                {
                    if (step <= Step.Movement && !harbor.Played) PlacePlayer(harbor.LandingPoint);
                    Vector2 elder = harbor.LandingPoint + new Vector3(-1.8f, .9f);
                    if (!Free(elder)) elder = harbor.LandingPoint + Vector3.left * 1.8f;
                    ShowGuideAt(elder);
                    path.Clear(); path.AddRange(FindPath(elder, guideRoute[guideRoute.Length - 1])); waypoint = 0; escortFor = Step.FollowGuide;
                }
                else
                {
                    if (step <= Step.Movement) PlacePlayer(guideRoute[0] + Vector3.left * 1.2f);
                    ShowGuideAt(guideRoute[0]);
                    path.Clear(); path.AddRange(guideRoute); waypoint = 0; escortFor = Step.FollowGuide;
                }
                if (Session.TutorialIntroDone) { waypoint = path.Count; ShowGuideAt(guideRoute[guideRoute.Length - 1]); }
                doorIn = Door(ScenePortal.Destination.Home)?.transform.position;
            }
            else if (step >= Step.ShootBow && step <= Step.ReturnVillage) Session.TutorialStep = Step.FollowToRestaurant;
            else if (step == Step.StorePantry) Session.TutorialStep = Step.GoHomeToSleep;
            step = Session.TutorialStep;
            if (step == Step.GoToHunt) BeginEscort(Step.GoToHunt, ScenePortal.Destination.Hunt);
            else if (step == Step.FollowToRestaurant && !Session.TutorialBlacksmithDone && FindAnyObjectByType<BlacksmithCounter>() is BlacksmithCounter smith)
                BeginEscortTo(Step.FollowToRestaurant, (Vector2)smith.transform.position + Vector2.down * 1.2f);
            else if (step == Step.FollowToRestaurant) BeginEscort(Step.FollowToRestaurant, ScenePortal.Destination.Restaurant);
            else if (step == Step.GoHomeToSleep) BeginEscort(Step.GoHomeToSleep, ScenePortal.Destination.Home);
            else if (step >= Step.AddMenu && step <= Step.FinishShift) BeginEscort(Step.FollowToRestaurant, ScenePortal.Destination.Restaurant);
            else if (step == Step.HomeIntroduction || step == Step.TakeSupplies || step == Step.EquipGear || step == Step.Sleep)
                BeginEscort(step, ScenePortal.Destination.Home);
        }

        bool smithTalk, smithVisited;
        public bool AtBlacksmith => escortFor == Step.FollowToRestaurant && !Session.TutorialBlacksmithDone;
        void UpdateBlacksmith()
        {
            var smith = FindAnyObjectByType<BlacksmithCounter>();
            var trade = FindAnyObjectByType<TradeUI>(FindObjectsInactive.Include);
            var forge = FindAnyObjectByType<UpgradeUI>(FindObjectsInactive.Include);
            bool open = trade != null && (trade.ChoiceOpen || trade.ShopOpen || trade.RepairOpen || trade.RepairWindowOpen || trade.WorkshopOpen) || forge != null && forge.IsOpen;
            if (smith == null) { Session.TutorialBlacksmithDone = true; BeginEscort(Step.FollowToRestaurant, ScenePortal.Destination.Restaurant); return; }
            if (!EscortDone)
            {
                Show("Ghé lò rèn", "Theo ông lão tới lò rèn của làng.\nÔng sẽ chờ nếu cháu đi chậm.", "WASD", "Thợ rèn sửa và nâng cấp vũ khí.");
                return;
            }
            if (!smithTalk)
            {
                Show("Ghé lò rèn", "Đến gần ông lão để nghe.", "WASD", "");
                if (!busy && Near(guide.position, 3f))
                    StartCoroutine(Say(storyPrefab, new[]
                    {
                        "Đây là lò rèn. Vũ khí dùng lâu sẽ mòn: hỏng thì cung không bắn, dao không xẻ được, phải mang tới đây sửa.",
                        "Thợ rèn còn nâng cấp cung, dao, kiếm và balo bằng vàng cùng da thú cháu săn được, và bán vũ khí mới.",
                        "Mỗi phát bắn mất một mũi tên, hết tên là cung không bắn được. Tên mua ở cửa hàng của thợ rèn, 10 vàng một mũi, nhớ mua dự trữ nhé.",
                        "Cháu thử nói chuyện với thợ rèn đi: đến quầy và nhấn F."
                    }, () => smithTalk = true));
                return;
            }
            Show("Nói chuyện với thợ rèn", open ? "Xem qua các lựa chọn của thợ rèn,\nrồi đóng cửa sổ (ESC) khi xong." : "Đến quầy của thợ rèn và nhấn F.", open ? "ESC" : "F", "Sửa · Nâng cấp · Mua vũ khí và tên");
            if (open) smithVisited = true;
            else if (smithVisited && !busy)
                StartCoroutine(Say(storyPrefab, new[] { "Tốt lắm! Giờ ta tới nhà hàng, thịt và quả cháu mang về sẽ thành món ăn bán cho khách." }, () =>
                {
                    Session.TutorialBlacksmithDone = true;
                    BeginEscort(Step.FollowToRestaurant, ScenePortal.Destination.Restaurant);
                }));
        }

        void BeginEscortTo(Step forStep, Vector2 target)
        {
            Vector2 start = (Vector2)player.transform.position + new Vector2(1.9f, .5f);
            if (!Free(start)) start = player.transform.position;
            ShowGuideAt(start);
            path.Clear(); path.AddRange(FindPath(start, target)); waypoint = 0; escortFor = forStep;
            doorIn = null;
        }

        void BeginEscort(Step forStep, ScenePortal.Destination door)
        {
            var portal = Door(door);
            if (portal == null) return;
            Vector2 start = (Vector2)player.transform.position + new Vector2(1.9f, .5f);
            if (!Free(start)) start = player.transform.position;
            ShowGuideAt(start);
            path.Clear(); path.AddRange(FindPath(start, portal.transform.position)); waypoint = 0; escortFor = forStep;
            doorIn = portal.transform.position;
        }

        void EnterDoor()
        {
            if (!doorIn.HasValue || !EscortDone || guide == null || !guide.gameObject.activeSelf || busy) return;
            if (Session.TutorialStep == Step.FollowGuide && !Session.TutorialIntroDone) return;
            if (guide.GetComponent<SpriteRenderer>().color.a > .99f && !Near(guide.position, 4.5f)) return;
            if (WalkGuide(doorIn.Value)) guide.gameObject.SetActive(false);
        }

        void LeadOut()
        {
            if (guide == null || !guide.gameObject.activeSelf || busy) return;
            var door = Door(ScenePortal.Destination.Hub);
            if (door == null || WalkGuide(door.transform.position)) guide.gameObject.SetActive(false);
        }
        bool ElderGone => guide == null || !guide.gameObject.activeSelf;

        bool WalkGuide(Vector3 to)
        {
            var sprite = guide.GetComponent<SpriteRenderer>();
            var before = guide.position;
            guide.position = Vector3.MoveTowards(guide.position, new Vector3(to.x, to.y, guide.position.z), guideSpeed * Time.deltaTime);
            if (Mathf.Abs(guide.position.x - before.x) > .001f) sprite.flipX = guide.position.x < before.x;
            float left = Vector2.Distance(guide.position, to);
            var c = sprite.color; c.a = Mathf.Min(c.a, Mathf.Clamp01(left / .8f)); sprite.color = c;
            sprite.sortingOrder = 1000 - Mathf.RoundToInt(guide.position.y * 100);
            return left < .05f;
        }

        void FollowPlayer()
        {
            if (guide == null || !guide.gameObject.activeSelf || busy) return;
            Vector2 me = guide.position, p = player.transform.position;
            float d = Vector2.Distance(me, p);
            var sprite = guide.GetComponent<SpriteRenderer>();
            if (d > 12f) { ShowGuideAt(p + new Vector2(1.4f, .5f)); return; }
            if (d > 2.2f)
            {
                guide.position = Vector3.MoveTowards(guide.position, (Vector3)(p + (me - p).normalized * 1.8f), Mathf.Max(guideSpeed * 1.8f, d - 6f) * Time.deltaTime);
                bob += Time.deltaTime * 10;
            }
            else bob = 0;
            sprite.flipX = p.x < me.x;
            sprite.transform.localScale = new Vector3(1, 1 + Mathf.Abs(Mathf.Sin(bob)) * .04f, 1);
            sprite.sortingOrder = 1000 - Mathf.RoundToInt(guide.position.y * 100);
        }

        void UpdateHub()
        {
            var step = Session.TutorialStep;
            if (step == Step.Movement)
            {
                if (!player.GameplayBlocked) walked += Mathf.Min(Vector2.Distance(player.transform.position, lastPlayerPosition), .3f);
                lastPlayerPosition = player.transform.position;
                var k = Keyboard.current;
                if (k != null) panel.SetPressed(k.wKey.isPressed, k.aKey.isPressed, k.sKey.isPressed, k.dKey.isPressed);
                Show("Theo ông lão", "Dùng W A S D để di chuyển.\nĐi theo ông lão về nhà.", "", "Ông đi trước, sẽ chờ nếu cháu đi chậm.", true);
                if (!greeted && !busy && !player.GameplayBlocked)
                {
                    greeted = true;
                    if (!Session.StoryItems.Contains(MineDemo.Progression.StoryItems.Jade)) interlude = GiveJade;
                    StartCoroutine(Say(storyPrefab, new[]
                    {
                        "Cháu tới rồi đấy à! Mười năm rồi, cháu lớn quá. Ông chờ hai bà cháu ở bến từ sáng.",
                        "Đi theo ông về nhà nhé. Dùng W A S D để đi, ông đi trước dẫn đường."
                    }, null));
                }
                if (walked >= 1.5f && greeted && !busy) Session.TutorialStep = Step.FollowGuide;
                return;
            }
            MoveGuide();
            EnterDoor();
            switch (step)
            {
                case Step.FollowGuide:
                    if (EscortDone && !Session.TutorialIntroDone)
                    {
                        Show("Theo ông lão về nhà", "Ông lão đã tới trước cửa nhà.\nĐến gần ông để nghe chuyện.", "WASD", "Ông sẽ kể về hòn đảo.");
                        if (Near(guide.position, 2.6f) && !busy) StartCoroutine(Say(storyPrefab, LinesOf(islandIntroduction, 0, 2), () => Session.TutorialIntroDone = true));
                    }
                    else if (Session.TutorialIntroDone) Show("Vào nhà", ElderGone ? "Ông lão đã vào nhà.\nĐi tới cửa để vào theo ông." : "Ông lão vào nhà trước.\nĐi theo ông vào trong.", "WASD", "Đồ dùng của cháu ở trong rương.");
                    else
                    {
                        var k = Keyboard.current;
                        if (k != null) panel.SetPressed(k.wKey.isPressed, k.aKey.isPressed, k.sKey.isPressed, k.dKey.isPressed);
                        Show("Theo ông lão về nhà", GuideWaiting ? "Ông đang chờ cháu.\nDùng W A S D đi tới chỗ ông." : "Dùng W A S D đi theo ông lão\ntới căn nhà phía trước.", "WASD", "Ông sẽ chờ nếu cháu đi chậm.", true);
                    }
                    break;
                case Step.GoToHunt:
                    Show("Ra bìa rừng", ElderGone ? "Ông lão đã vào rừng.\nĐi tiếp về phía tây để vào theo ông." : EscortDone ? "Ông lão vào rừng trước,\nđi theo ông." : "Theo ông lão ra cổng rừng phía tây.\nÔng sẽ chờ nếu cháu đi chậm.", "WASD", "Cung và dao đã sẵn trong tay.");
                    break;
                case Step.FollowToRestaurant when !Session.TutorialBlacksmithDone:
                    UpdateBlacksmith();
                    break;
                case Step.FollowToRestaurant:
                case Step.AddMenu: case Step.ServeDish: case Step.DiscardItem: case Step.PourBeer: case Step.FinishShift:
                    Show("Tới nhà hàng", EscortDone ? (ElderGone ? "Ông lão đã vào nhà hàng.\nVào theo ông qua cánh cửa." : "Ông lão vào trước, đi theo ông.") : "Theo ông lão tới nhà hàng của làng.\nThịt và quả cháu mang về sẽ thành món ăn.", "WASD", "Ông sẽ chỉ cháu cách bán hàng.");
                    break;
                case Step.GoHomeToSleep:
                case Step.Sleep:
                    Show("Về nhà nghỉ", EscortDone ? (ElderGone ? "Ông lão đã vào nhà.\nVào theo ông và đến bên giường." : "Ông lão vào trước, đi theo ông.") : "Theo ông lão về nhà.\nNgủ một giấc để hồi lại thể lực.", "WASD", "Một ngày làm việc đã xong.");
                    break;
                case Step.HomeIntroduction: case Step.TakeSupplies: case Step.EquipGear:
                    Show("Về nhà lấy đồ", "Vào nhà, lấy cung và dao trong rương\nrồi trang bị chúng.", "WASD", "Cửa nhà ở trước mặt.");
                    break;
            }
        }

        void StartHome()
        {
            var step = Session.TutorialStep;
            if (step <= Step.HomeIntroduction) Session.TutorialStep = Step.HomeIntroduction;
            if (step == Step.GoHomeToSleep) Session.TutorialStep = Step.Sleep;
            if (guide) guide.gameObject.SetActive(true);
            bed = FindAnyObjectByType<HomeBed>();
            if (Session.TutorialStep < Step.Sleep) GrandmotherAtStove();
        }

        void UpdateHome()
        {
            switch (Session.TutorialStep)
            {
                case Step.HomeIntroduction:
                    Show("Nghe ông lão", "Ông sẽ chỉ chỗ ở của cháu.", "", "");
                    if (!busy && !player.GameplayBlocked)
                        StartCoroutine(Say(storyPrefab, LinesOf(islandIntroduction, 2, 2), () => Session.TutorialStep = Step.TakeSupplies));
                    break;
                case Step.TakeSupplies:
                {
                    var bowItem = Item("hunting_bow"); var knife = Item("hunting_knife");
                    bool open = chestUI != null && chestUI.IsOpen;
                    bool hasBow = Session.Inventory.Owns(bowItem), hasKnife = Session.Inventory.Owns(knife), hasArrows = HuntingBow.Arrows > 0;
                    if (open) Show("Lấy đồ trong rương", "Kéo Cung săn, Dao và Tên từ ĐỒ TRONG RƯƠNG\nsang ô trống trong túi.", "KÉO",
                        (hasBow ? "✓ Cung" : "· Cung") + "   " + (hasKnife ? "✓ Dao" : "· Dao") + "   " + (hasArrows ? "✓ Tên" : "· Tên") + "   ·   ESC khi xong");
                    else Show("Mở rương đồ", "Đến gần chiếc rương bên phải phòng,\nrồi nhấn F để mở.", "F", "Ông đã cất cung, dao, kiếm và 10 mũi tên trong rương.");
                    if (hasBow && hasKnife && hasArrows)
                    {
                        Session.TutorialStep = Step.EquipGear;
                        Toast("Đã lấy cung, dao và tên!");
                    }
                    break;
                }
                case Step.EquipGear:
                {
                    var inv = Session.Inventory;
                    bool bowOn = inv.GetWeaponSlot(0)?.Resource?.Id == "hunting_bow", knifeOn = inv.GetWeaponSlot(1)?.Resource?.Id == "hunting_knife";
                    bool bagOpen = backpack != null && backpack.IsOpen;
                    if (chestUI != null && chestUI.IsOpen) Show("Đóng rương", "Nhấn ESC để đóng rương,\nrồi nhấn I để mở hành trang.", "ESC", "");
                    else if (!bagOpen) Show("Mở hành trang", "Nhấn I để mở balo và trang bị.", "I", "Cung và dao đang nằm trong túi.");
                    else Show("Trang bị vũ khí", "Kéo " + (bowOn ? "Dao vào ô Dao" : "Cung săn vào ô Cung") + "\nở cột trang bị bên trái.", "KÉO",
                        (bowOn ? "✓ Cung" : "· Cung") + "   " + (knifeOn ? "✓ Dao" : "· Dao") + "   ·   I hoặc ESC để đóng");
                    if (bowOn && knifeOn && !busy && bagOpen) backpack.Close();
                    if (bowOn && knifeOn && !busy)
                        StartCoroutine(Say(storyPrefab, new[]
                        {
                            "Tốt lắm! Phím 1 cầm cung, phím 2 cầm dao, phím 3 cầm kiếm. Ở trong làng thì cất vũ khí đi nhé.",
                            "Tên cứ để trong túi, mỗi phát bắn tốn một mũi. Bắn cho chắc, đừng phí tên.",
                            "Giờ theo ông ra bìa rừng phía tây. Trong rừng có thỏ, hươu và quả mọng, đủ để mở hàng tối nay."
                        }, () => { Session.TutorialStep = Step.GoToHunt; if (backpack != null && backpack.IsOpen) backpack.Close(); }));
                    break;
                }
                case Step.GoToHunt:
                    LeadOut();
                    Show("Theo ông lão", ElderGone ? "Ông lão đã ra ngoài.\nRa cửa để đi theo ông tới bìa rừng." : "Ông lão đi trước ra cửa,\ncháu theo sau.", "WASD", "Cửa ở phía dưới phòng.");
                    break;
                case Step.Sleep:
                    Show("Đi ngủ", "Đến bên giường và nhấn F,\nchọn NGỦ để sang ngày mới.", "F", "Ngủ hồi đầy máu và thể lực.");
                    if (!busy && !askedSleep && !player.GameplayBlocked)
                        StartCoroutine(Say(storyPrefab, new[]
                        {
                            "Hôm nay cháu đã đi săn và bán hàng, chắc mệt lắm rồi. Thể lực chỉ hồi lại khi ngủ ở nhà.",
                            "Đến giường, nhấn F rồi chọn NGỦ. Sáng mai cháu sẽ dậy với đầy sức lực."
                        }, () => askedSleep = true));
                    break;
                default:
                    if (Session.TutorialStep >= Step.ShootBow && Session.TutorialStep <= Step.GoHomeToSleep)
                        Show("Ra ngoài", "Ra khỏi nhà để tiếp tục.", "WASD", "");
                    break;
            }
        }
        bool askedSleep;

        void StartHunt()
        {
            var step = Session.TutorialStep;
            if (step < Step.ShootBow) Session.TutorialStep = Step.ShootBow;
            if (guide == null && elderPortrait != null)
            {
                var body = player.GetComponentsInChildren<SpriteRenderer>().OrderByDescending(r => r.bounds.size.y).FirstOrDefault();
                var go = new GameObject("Tutorial Elder", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = elderPortrait;
                if (body != null) { sr.sharedMaterial = body.sharedMaterial; sr.sortingLayerID = body.sortingLayerID; }
                guide = go.transform;
                DressElder();
            }
            Vector2 at = (Vector2)player.transform.position + new Vector2(1.4f, .5f);
            if (!Free(at)) at = (Vector2)player.transform.position + new Vector2(-1.4f, .5f);
            ShowGuideAt(at);
        }

        void UpdateHunt()
        {
            var inv = Session.Inventory;
            FollowPlayer();
            switch (Session.TutorialStep)
            {
                case Step.ShootBow:
                    SetCard(null);
                    if (!huntIntro && !busy && !player.GameplayBlocked)
                    {
                        huntIntro = true;
                        StartCoroutine(Say(storyPrefab, new[]
                        {
                            "Đây là rừng săn của làng. Thỏ và hươu sống quanh đường mòn, nhưng chúng nhát lắm.",
                            "Nhấn 1 để cầm cung, ngắm bằng chuột rồi nhấn chuột phải để bắn. Nhấn Space để ngồi rình, thú không giật mình.",
                            "Hạ được thú thì nhấn 2 cầm dao, đến sát nó và nhấn F để xẻ thịt. Ông đi cùng cháu, cứ làm thử đi."
                        }, null));
                    }
                    Show("Bắn cung", inv.HeldTool == HandTool.Bow
                        ? "Ngắm con thú bằng chuột, nhấn chuột phải để bắn.\nNhấn Space để ngồi rình, thú không giật mình."
                        : "Nhấn phím 1 để cầm cung lên tay.", inv.HeldTool == HandTool.Bow ? "CHUỘT PHẢI" : "1",
                        "Hạ một con thú: thỏ ở gần đường mòn.  ·  Tên: " + HuntingBow.Arrows);
                    if (HuntingBow.Arrows == 0 && !busy && !player.GameplayBlocked && Item(HuntingBow.ArrowId) is var spare && spare != null && inv.Add(spare, 5) > 0)
                        StartCoroutine(Say(storyPrefab, new[] { "Hết tên rồi à? Ông còn 5 mũi đây, cầm lấy. Bắn chậm thôi, đợi thú đứng yên hãy buông dây." }, null));
                    if (FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None).Any(a => a.IsDead))
                    {
                        Session.TutorialStep = Step.Butcher;
                        meatBefore = Meat();
                        Toast("Trúng rồi!");
                    }
                    break;
                case Step.Butcher:
                    SetCard(butcherCard);
                    if (meatBefore < 0) meatBefore = Meat();
                    Show("Xẻ thịt", inv.HeldTool == HandTool.Knife ? "Đến sát con thú đã hạ, nhấn F để xẻ.\nNhấn Space khi kim vào vùng xanh." : "Nhấn phím 2 để cầm dao.",
                        inv.HeldTool == HandTool.Knife ? "F" : "2", "Chỉ dao mới xẻ được thịt.");
                    if (Meat() > meatBefore)
                    {
                        Session.TutorialStep = Step.PickBerries;
                        forageBefore = Forage();
                        Toast("Đã có thịt trong túi!");
                        LevelUpAfterFirstButcher();
                    }
                    break;
                case Step.PickBerries:
                    SetCard(pickupCard);
                    if (forageBefore < 0) forageBefore = Forage();
                    Show("Hái quả", "Tìm bụi quả mọng hay cây nấm, rau thơm.\nĐứng sát, quay mặt vào rồi nhấn F để hái.", "F", "Quả, nấm và rau đều dùng nấu món ăn.");
                    if (Forage() > forageBefore && !busy)
                    {
                        Toast("Đã hái được đồ ăn!");
                        Session.TutorialStep = Step.WeightAndTime;
                    }
                    break;
                case Step.WeightAndTime:
                    SetCard(staminaCard);
                    Show("Lời dặn của ông", "Cân nặng túi đồ, thể lực và giờ trong ngày.", "", "");
                    if (!busy && !player.GameplayBlocked)
                        { if (!weightTalk) { weightTalk = true; StartCoroutine(SayTwo()); } }
                    break;
                case Step.ReturnVillage:
                    SetCard(null);
                    Show("Về làng", "Săn thêm nếu muốn, rồi đi về phía đông\ntheo đường mòn để về làng.",
                        "WASD", $"Túi {inv.Weight:0.#} / {inv.MaxWeight:0} kg   ·   Quái ra sau 15:00");
                    break;
            }
        }

        void LevelUpAfterFirstButcher()
        {
            var lv = Session.Level;
            if (Session.LevelLessonDone || lv.UnspentPoints > 0 || lv.Level >= CharacterLevel.MaxLevel) return;
            if (lv.AddXp(lv.XpToNext - lv.Xp) > 0) Toast($"Đã có thịt trong túi! Lên cấp {lv.Level}!");
        }

        IEnumerator SayTwo()
        {
            yield return Say(storyPrefab, new[]
            {
                "Nghe ông dặn này. Mỗi món đồ đều có cân nặng. Túi quá nặng thì cháu đi chậm hẳn, nhìn số kg trên màn hình mà liệu.",
                "Chạy, bắn, xẻ thịt, hái quả đều tốn thể lực. Cạn thể lực thì bước đi nặng nề, chỉ ngủ ở nhà mới hồi lại."
            }, null);
            yield return Say(warningPrefab != null ? warningPrefab : storyPrefab, new[]
            {
                "Còn nữa: để ý đồng hồ. Từ 15:00 quái vật bắt đầu lảng vảng trong rừng, đồng hồ có chấm đỏ là lúc nguy hiểm.",
                "Săn đủ rồi thì đi về phía đông để về làng, đừng ở lại khi trời tối."
            }, () => Session.TutorialStep = Step.ReturnVillage);
        }

        void StartRestaurant()
        {
            service = FindAnyObjectByType<RestaurantService>();
            restaurantHud = FindAnyObjectByType<RestaurantHUD>();
            if (service != null)
            {
                service.ItemDiscarded += _ => discarded = true;
                service.PourStarted += () => pourStarted = true;
            }
            var step = Session.TutorialStep;
            if (step < Step.AddMenu) Session.TutorialStep = Step.AddMenu;
            if (guide)
            {
                Vector2 at = (Vector2)player.transform.position + new Vector2(1.9f, .6f);
                ShowGuideAt(at);
            }
            pantryBefore = Session.Pantry.TotalQuantity;
        }

        bool restaurantIntro;
        void UpdateRestaurant()
        {
            if (service == null) return;
            served |= service.Served > 0 || service.Customers.Any(c => c != null && c.Current == RestaurantCustomer.Phase.Eating);
            if (pourStarted && service.ActivePour == null) poured = true;
            if (service.State == ServiceState.Summary) sawSummary = true;
            bool open = service.State == ServiceState.Open || service.State == ServiceState.Closing;
            var step = Session.TutorialStep;
            if (step >= Step.ServeDish && step <= Step.PourBeer && service.State == ServiceState.Closed)
            {
                Show("Mở cửa lại", "Ca làm đã hết. Đến quầy, nhấn F\nvà mở cửa để học tiếp.", "F", "Bia ở vòi luôn sẵn để bán.");
                return;
            }
            switch (step)
            {
                case Step.AddMenu:
                    if (!restaurantIntro && !busy && !player.GameplayBlocked)
                    {
                        if (service.MenuPortions <= 0 || service.Recipes.Where(r => !r.IsDrink && service.OnMenu(r)).All(r => service.Portions(r) <= 0)) GiveStarterFood();
                        StartCoroutine(Say(storyPrefab, new[]
                        {
                            "Đây là nhà hàng của làng. Thịt và quả cháu mang về sẽ thành món ăn cho khách.",
                            "Đến quầy bếp, nhấn F để mở thực đơn. Chọn những món muốn bán rồi bấm mở cửa đón khách."
                        }, () => restaurantIntro = true));
                    }
                    Show("Thêm món vào thực đơn", restaurantHud != null && restaurantHud.MenuOpen
                        ? "Chọn số phần cho từng món còn đủ nguyên liệu,\nrồi xác nhận để mở cửa."
                        : "Đến quầy bếp và nhấn F để mở thực đơn.", "F", "Món nào thiếu nguyên liệu sẽ không bán được.");
                    if (open) Advance(Step.ServeDish, "Nhà hàng đã mở cửa!");
                    break;
                case Step.ServeDish:
                    SetCard(null);
                    Show("Mang món cho khách", service.Carried != null
                        ? "Đến bàn khách đã gọi món này và nhấn F để đưa."
                        : "Bếp nấu xong, món hiện trên quầy.\nĐến quầy, nhấn F để bưng món lên.", "F", "Khách chờ lâu sẽ bỏ đi, phục vụ nhanh được tip.");
                    if (served) Advance(Step.DiscardItem, "Khách đã nhận món!");
                    break;
                case Step.DiscardItem:
                    Show("Bỏ món bưng nhầm", service.Carried != null
                        ? "Giữ phím G một lúc để bỏ món đang bưng."
                        : "Lấy một món trên quầy hay rót một ly bia,\nrồi thử giữ G để bỏ nó đi.", "G", "Món bỏ đi không được hoàn tiền: chỉ bỏ khi bưng nhầm.");
                    if (discarded) Advance(Step.PourBeer, "Đã bỏ món!");
                    break;
                case Step.PourBeer:
                    SetCard(service.ActivePour != null ? beerCard : null);
                    Show("Rót bia", service.Carried != null
                        ? (service.CarryingDrink ? "Mang ly bia cho khách gọi bia, nhấn F để đưa." : "Đưa món đang bưng cho khách trước đã.")
                        : "Đến vòi bia sau quầy, nhấn F.\nGiữ Space hoặc chuột trái để rót, nhả cho bọt lắng.", "F", "Ly ngon nhất: 80% bia, 20% bọt.");
                    if (poured) Advance(Step.FinishShift, "Ly bia đầu tiên!");
                    break;
                case Step.FinishShift:
                    SetCard(null);
                    Show("Hết ca làm", sawSummary
                        ? "Xem bảng tổng kết rồi đóng lại."
                        : "Tiếp tục phục vụ tới hết giờ.\nĐồng hồ ca làm ở trên màn hình.", "F", $"Đã phục vụ {service.Served} khách.");
                    if (sawSummary && service.State == ServiceState.Closed)
                    {
                        Session.TutorialStep = Step.StorePantry;
                        if (Food() == 0) GiveLeftovers();
                        pantryBefore = Session.Pantry.TotalQuantity;
                    }
                    break;
                case Step.StorePantry:
                    bool chestOpen = chestUI != null && chestUI.IsOpen;
                    Show("Cất vào kho", chestOpen ? "Kéo thịt hoặc quả từ túi sang\nNGUYÊN LIỆU TRONG KHO." : "Đến kho thực phẩm, nhấn F để mở.", chestOpen ? "KÉO" : "F",
                        "Đồ trong kho được bếp dùng cho ca sau.");
                    if (Session.Pantry.TotalQuantity > pantryBefore && !busy)
                        StartCoroutine(Say(storyPrefab, new[]
                        {
                            "Đồ trong kho không bị nặng túi, bếp tự lấy ra nấu khi cháu mở hàng.",
                            "Trời tối rồi. Ra cửa đi, ông đưa cháu về nhà nghỉ."
                        }, () => Session.TutorialStep = Step.GoHomeToSleep));
                    break;
                case Step.GoHomeToSleep:
                    LeadOut();
                    Show("Theo ông lão về nhà", ElderGone ? "Ông lão đã ra ngoài.\nRa cửa để đi theo ông về nhà." : "Ông lão đi trước ra cửa,\ncháu theo sau.", "WASD", "Ngủ một giấc để hồi thể lực.");
                    break;
            }
        }

        void Advance(Step next, string toast) { Session.TutorialStep = next; Toast(toast); }

        void GiveStarterFood()
        {
            var meat = Item("rabbit_meat");
            if (meat != null && Session.Pantry.SpaceFor(meat.Id) >= 2) { Session.Pantry.Add(meat.Id, 2); pantryBefore += 2; Toast("Ông lão để 2 thịt thỏ vào kho cho cháu."); }
        }
        void GiveLeftovers()
        {
            var berry = Item("wild_strawberry");
            if (berry != null && Session.Inventory.Add(berry, 2) > 0) Toast("Ông lão đưa cháu ít dâu rừng để cất kho.");
        }

        void Update()
        {
            if (panel == null) return;
            if (talk != null)
            {
                var k = Keyboard.current;
                if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.fKey.wasPressedThisFrame)) advance = true;
                if (k != null && k.escapeKey.wasPressedThisFrame) skip = true;
            }
            if (CoachUpdate()) return;
            if (StoryMoments()) return;
            if (StoryBeats()) return;
            if (QuestLessonRunning && overlay != null) { if (talk == null) DockPanel(); UpdateQuestLesson(); return; }
            if (!Session.TutorialActive)
            {
                if (Session.TutorialMorningGreeting && Where == Area.Home)
                {
                    if (!busy && !player.GameplayBlocked)
                    {
                        if (guide) guide.gameObject.SetActive(true);
                        panel.gameObject.SetActive(false);
                        StartCoroutine(Say(storyPrefab, Session.TutorialFinishedFully ? new[]
                        {
                            "Chào buổi sáng! Cháu đã biết hết những việc của một ngày trên Đảo Sương rồi.",
                            "Săn và hái trong rừng, mở nhà hàng, về nhà nghỉ ngơi. Ông tin cháu sẽ làm tốt.",
                            "Hôm nay ông dẫn cháu ra bảng nhiệm vụ ở quảng trường. Ra ngoài đi, ông đi trước."
                        } : new[]
                        {
                            "Chào buổi sáng! Hôm qua cháu chưa đi hết một vòng, nhưng không sao, cháu sẽ quen dần thôi.",
                            "Nhớ nhé: săn và hái trong rừng, mở nhà hàng bán món, tối về nhà ngủ.",
                            "Hôm nay ông dẫn cháu ra bảng nhiệm vụ ở quảng trường. Ra ngoài đi, ông đi trước."
                        }, () =>
                        {
                            Session.TutorialMorningGreeting = false;
                            if (Session.QuestLessonStep == GameSession.QuestLesson.None) Session.QuestLessonStep = GameSession.QuestLesson.Lead;
                        }));
                    }
                    return;
                }
                if (overlay != null && overlay.activeSelf && talk == null && toast == null) { overlay.SetActive(false); panel.gameObject.SetActive(true); if (guide) guide.gameObject.SetActive(false); }
                return;
            }
            if (Session.TutorialStep == Step.Arrival) return;
            if (talk == null) DockPanel();
            switch (Where)
            {
                case Area.Hub: UpdateHub(); break;
                case Area.Home: UpdateHome(); break;
                case Area.Hunt: UpdateHunt(); break;
                default: UpdateRestaurant(); break;
            }
        }

        void MoveGuide()
        {
            if (guide == null || !guide.gameObject.activeSelf) return;
            if (!player.GameplayBlocked && CatchUp()) { GuideWaiting = false; return; }
            GuideWaiting = player.GameplayBlocked || Vector2.Distance(player.transform.position, guide.position) > 3.5f;
            var sprite = guide.GetComponent<SpriteRenderer>();
            if (!GuideWaiting && waypoint < path.Count)
            {
                var before = guide.position;
                guide.position = Vector3.MoveTowards(guide.position, path[waypoint], guideSpeed * Time.deltaTime);
                if (Vector2.Distance(guide.position, path[waypoint]) < .05f) waypoint++;
                if (Mathf.Abs(guide.position.x - before.x) > .001f) sprite.flipX = guide.position.x < before.x;
                bob += Time.deltaTime * 10;
            }
            else bob = 0;
            sprite.transform.localScale = new Vector3(1, 1 + Mathf.Abs(Mathf.Sin(bob)) * .04f, 1);
            sprite.sortingOrder = 1000 - Mathf.RoundToInt(guide.position.y * 100);
        }

        void ShowGuideAt(Vector2 at)
        {
            if (guide == null) return;
            guide.position = at;
            guide.gameObject.SetActive(true);
            var sprite = guide.GetComponent<SpriteRenderer>();
            var c = sprite.color; c.a = 1; sprite.color = c;
            sprite.sortingOrder = 1000 - Mathf.RoundToInt(at.y * 100);
        }

        bool Near(Vector3 point, float range) => Vector2.Distance(player.transform.position, point) <= range;

        ResourceDefinition Item(string id) => Session.Configuration.FindResource(id);
        static bool IsMeat(ResourceDefinition r) => r != null && r.IsFood && (r.Id.Contains("meat") || r.Id == "venison");
        int Meat() => Session.Inventory.Items.Where(s => IsMeat(s.Item)).Sum(s => s.Quantity);
        int Forage() => Session.Inventory.Items.Where(s => s.Item != null && s.Item.IsFood && !IsMeat(s.Item)).Sum(s => s.Quantity);
        int Food() => Session.Inventory.Items.Where(s => s.Item != null && s.Item.IsFood).Sum(s => s.Quantity);

        static string[] LinesOf(DialogueDefinition d, int from, int count)
        {
            if (d == null) return new string[0];
            var all = d.Lines.ToArray();
            return all.Skip(from).Take(count).ToArray();
        }

        System.Func<IEnumerator> interlude;
        MineDemo.VFX.JadeGiftRevealDisplay gift;
        public bool GiftShown => gift != null;
        int interludeAt = 1;
        IEnumerator GiveJade()
        {
            if (Session.StoryItems.Contains(MineDemo.Progression.StoryItems.Jade)) yield break;
            yield return Reveal(MineDemo.Progression.StoryItems.Jade);
        }
        IEnumerator Reveal(string id)
        {
            Session.AddStoryItem(id);
            var info = MineDemo.Progression.StoryItems.Get(id);
            string title = info != null ? info.title : id;
            var prefab = MineDemo.UI.FeedbackUILibrary.Instance != null ? MineDemo.UI.FeedbackUILibrary.Instance.jadeGift : null;
            if (prefab != null)
            {
                var go = Instantiate(prefab); go.name = "Keepsake Reveal";
                gift = go.GetComponent<MineDemo.VFX.JadeGiftRevealDisplay>();
                bool dismissed = false;
                if (gift != null)
                {
                    gift.Dismissed += () => dismissed = true;
                    var icon = id == MineDemo.Progression.StoryItems.Jade ? null : MineDemo.Progression.StoryItems.Icon(id);
                    if (gift.jewel != null && icon != null) { gift.jewel.sprite = icon; gift.jewel.preserveAspect = true; }
                    gift.Play(title.ToUpperInvariant(), info != null ? info.description : "");
                    var heading = gift.headingGroup != null ? gift.headingGroup.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(x => x.name == "Provenance") : null;
                    if (heading != null && id != MineDemo.Progression.StoryItems.Jade) PixelText.Set(heading, "VẬT PHẨM CỐT TRUYỆN");
                }
                TalkLine = title.ToUpperInvariant();
                for (float w = 0; gift != null && !dismissed && w < 600; w += Time.unscaledDeltaTime) yield return null;
                gift = null; if (go != null) Destroy(go);
            }
            Toast($"Đã nhận {title} · xem ở balo (I), tab Vật phẩm sự kiện", -305, 4.5f);
        }

        IEnumerator Say(GameObject prefab, string[] lines, System.Action done) => Say(prefab, lines, done, Elder, elderPortrait, guide != null && guide.gameObject.activeInHierarchy ? guide : null);

        public bool Cinematic { get; private set; }
        IEnumerator Say(GameObject prefab, string[] lines, System.Action done, string who, Sprite face0, Transform other)
        {
            var between = interlude; interlude = null;
            int betweenAt = Mathf.Max(1, interludeAt); interludeAt = 1;
            if (busy || prefab == null || lines.Length == 0) { done?.Invoke(); yield break; }
            busy = true;
            while (player.GameplayBlocked || SceneTransition.IsLoading) yield return null;
            player.SetGameplayBlocked(this, true);
            if (overlay != null && !overlay.activeSelf) overlay.SetActive(true);
            panel.gameObject.SetActive(false);
            if (hint != null) hint.SetActive(false);
            if (card != null) card.SetActive(false);
            yield return CloseIn(other, true);
            talk = Instantiate(prefab, overlay.transform, false);
            talk.name = "Elder Talk";
            var rt = (RectTransform)talk.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, 0); rt.pivot = new Vector2(.5f, .5f); rt.anchoredPosition = new Vector2(0, 150);
            T Child<T>(string n) where T : Component => talk.GetComponentsInChildren<T>(true).FirstOrDefault(t => t.name == n);
            var speaker = Child<TMP_Text>("Speaker"); var line = Child<TMP_Text>("Line");
            var next = Child<Button>("Continue"); var close = Child<Button>("Close"); var face = Child<Image>("Item icon");
            var nextLabel = next != null ? next.GetComponentInChildren<TMP_Text>(true) : null;
            if (face != null && face0 != null) { face.sprite = face0; face.preserveAspect = true; face.enabled = true; }
            if (speaker != null) speaker.text = who;
            if (next != null) next.onClick.AddListener(() => advance = true);
            if (close != null) close.onClick.AddListener(() => skip = true);
            for (int i = 0; i < lines.Length && (!skip || between != null); i++)
            {
                if (i == betweenAt && between != null)
                {
                    talk.SetActive(false); var b = between; between = null; skip = false;
                    yield return b();
                    talk.SetActive(true);
                }
                if (skip) break;
                var (says, text, look) = Speaker(lines[i], who, face0);
                if (speaker != null) speaker.text = says;
                if (face != null && look != null) { face.sprite = look; face.preserveAspect = true; face.enabled = true; }
                if (says == Elder || says == "Ông") MineDemo.Audio.GameAudio.Play("Npc/ElderTalk");
                TalkLine = text;
                if (line != null) line.text = text;
                if (nextLabel != null) nextLabel.text = i + 1 >= lines.Length ? "Kết thúc  ›" : "Nghe tiếp  ›";
                advance = false;
                yield return null;
                advance = false;
                while (!advance && !skip) yield return null;
            }
            if (between != null) { talk.SetActive(false); yield return between(); talk.SetActive(true); }
            advance = skip = false;
            { bool closed = false; WindowMotion.CloseView(talk, () => closed = true); for (float w = 0; !closed && w < 1.5f; w += Time.unscaledDeltaTime) yield return null; }
            Destroy(talk); talk = null; TalkLine = null;
            yield return CloseIn(other, false);
            panel.gameObject.SetActive(true); panelShown = true; hintWanted = false;
            yield return null;
            player.SetGameplayBlocked(this, false);
            busy = false;
            done?.Invoke();
        }

        RectTransform barTop, barBottom;
        Transform shotFocus; Transform shotFollowed; float shotSize;
        Canvas[] shotHidden;
        IEnumerator CloseIn(Transform other, bool closing)
        {
            var follow = FindAnyObjectByType<CameraFollow>();
            var cam = follow != null ? follow.GetComponent<Camera>() : null;
            if (barTop == null)
            {
                RectTransform Bar(string n, Vector2 anchor)
                {
                    var rt = (RectTransform)new GameObject(n, typeof(RectTransform), typeof(Image)).transform;
                    rt.SetParent(overlay.transform, false); rt.SetAsFirstSibling();
                    rt.anchorMin = new Vector2(0, anchor.y); rt.anchorMax = new Vector2(1, anchor.y); rt.pivot = anchor; rt.sizeDelta = new Vector2(0, 0);
                    var img = rt.GetComponent<Image>(); img.color = Color.black; img.raycastTarget = false;
                    return rt;
                }
                barTop = Bar("Cinema Bar Top", new Vector2(.5f, 1)); barBottom = Bar("Cinema Bar Bottom", new Vector2(.5f, 0));
            }
            if (closing)
            {
                Cinematic = true;
                shotHidden = System.Array.FindAll(FindObjectsByType<Canvas>(FindObjectsSortMode.None), c => c.enabled && c.isRootCanvas &&
                    !c.transform.IsChildOf(transform) && c.renderMode == RenderMode.ScreenSpaceOverlay && c.sortingOrder < 30000);
                foreach (var c in shotHidden) c.enabled = false;
                if (follow != null && cam != null)
                {
                    shotFollowed = follow.Target; shotSize = cam.orthographicSize;
                    shotFocus = new GameObject("Talk Shot").transform;
                    Vector3 Mid() => (other != null ? (player.transform.position + other.position) * .5f : player.transform.position) + new Vector3(0, .35f, 0);
                    shotFocus.position = Mid(); follow.Target = shotFocus;
                    float gap = other != null ? Vector2.Distance(player.transform.position, other.position) : 0;
                    float target = Mathf.Clamp(shotSize * .55f, 2.8f, shotSize) + gap * .12f;
                    for (float t = 0; t < .5f; t += Time.unscaledDeltaTime)
                    {
                        float k = Mathf.SmoothStep(0, 1, t / .5f);
                        cam.orthographicSize = Mathf.Lerp(shotSize, target, k);
                        barTop.sizeDelta = barBottom.sizeDelta = new Vector2(0, 72 * k);
                        yield return null;
                    }
                    cam.orthographicSize = target;
                }
                barTop.sizeDelta = barBottom.sizeDelta = new Vector2(0, 72);
            }
            else
            {
                if (cam != null && shotFocus != null)
                {
                    float from = cam.orthographicSize;
                    for (float t = 0; t < .4f; t += Time.unscaledDeltaTime)
                    {
                        float k = Mathf.SmoothStep(0, 1, t / .4f);
                        cam.orthographicSize = Mathf.Lerp(from, shotSize, k);
                        barTop.sizeDelta = barBottom.sizeDelta = new Vector2(0, 72 * (1 - k));
                        yield return null;
                    }
                    cam.orthographicSize = shotSize;
                    follow.Target = shotFollowed != null ? shotFollowed : player.transform;
                    Destroy(shotFocus.gameObject); shotFocus = null;
                }
                barTop.sizeDelta = barBottom.sizeDelta = Vector2.zero;
                if (shotHidden != null) foreach (var c in shotHidden) if (c) c.enabled = true;
                shotHidden = null;
                Cinematic = false;
            }
        }

        void Show(string title, string detail, string key, string hint, bool movement = false)
        {
            Objective = title + "\n" + detail + (string.IsNullOrEmpty(hint) ? "" : "\n" + hint);
            panel.SetContent(title, detail, key, hint);
            if (hintTexts != null)
            {
                hintTexts[0].text = string.IsNullOrEmpty(key) ? "!" : key;
                hintTexts[1].text = title;
                hintTexts[2].text = detail.Replace('\n', ' ');
                hintTexts[0].overflowMode = TextOverflowModes.Overflow;
            }
            panel.movementKeys.SetActive(movement);
            panel.action.SetActive(!movement && !string.IsNullOrEmpty(key));
            int total = (int)Step.Sleep - (int)Step.Movement + 1, current = Mathf.Clamp((int)Session.TutorialStep - (int)Step.Movement + 1, 1, total);
            panel.progress.textWrappingMode = TextWrappingModes.NoWrap;
            panel.progress.text = current + " / " + total;
            panel.progressFill.fillAmount = (float)current / total;
        }

        void DockPanel()
        {
            bool window = (chestUI != null && chestUI.IsOpen) || (backpack != null && backpack.IsOpen) || MineDemo.UI.QuestBoardUI.IsOpen || (stats != null && stats.ShowingStats) ||
                          (restaurantHud != null && (restaurantHud.MenuOpen || restaurantHud.PourOpen || restaurantHud.SummaryOpen));
            bool side = Where == Area.Restaurant;
            var anchor = side ? new Vector2(1, 1) : new Vector2(.5f, 1);
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = anchor;
            panelRect.anchoredPosition = side ? new Vector2(-14, -104) : new Vector2(-88, -8);
            panelRect.localScale = Vector3.one * (side ? .58f : .66f);
            if (side) UnderShiftClock();
            bool wantPanel = !window || hint == null;
            if (wantPanel != panelShown) { panelShown = wantPanel; Toggle(panelRect.gameObject, wantPanel, () => !panelShown); }
            if (hint != null && window != hintWanted) { hintWanted = window; Toggle(hint, window, () => !hintWanted); }
            if (card != null) card.SetActive(!window || (restaurantHud != null && restaurantHud.PourOpen));
        }

        public const float RestaurantPanelScale = .56f;
        static readonly Vector3[] clockCorners = new Vector3[4];
        void UnderShiftClock()
        {
            var shift = restaurantHud != null ? restaurantHud.Shift : null;
            var card = shift != null && shift.countdown != null ? shift.countdown.transform.parent as RectTransform : null;
            if (card == null || !card.gameObject.activeInHierarchy || panelRect.parent is not RectTransform holder) return;
            card.GetWorldCorners(clockCorners);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(holder, clockCorners[3], null, out var below)) return;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(.5f, .5f);
            panelRect.pivot = new Vector2(1, 1);
            panelRect.anchoredPosition = below - holder.rect.center + new Vector2(0, -6);
            panelRect.localScale = Vector3.one * RestaurantPanelScale;
        }

        bool panelShown = true, hintWanted;
        static void Toggle(GameObject view, bool show, System.Func<bool> stillHidden)
        {
            if (show) { view.SetActive(true); view.GetComponent<WindowMotion>()?.Show(); }
            else WindowMotion.CloseView(view, () => { if (view != null && stillHidden()) view.SetActive(false); });
        }

        void SetCard(GameObject prefab)
        {
            if (prefab == cardPrefab) return;
            if (card != null) Destroy(card);
            card = null; cardPrefab = prefab;
            if (prefab == null) return;
            card = Instantiate(prefab, overlay.transform, false);
            card.name = prefab.name;
            var rt = (RectTransform)card.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 0);
            rt.anchoredPosition = new Vector2(-10, 10);
            rt.localScale = Vector3.one * .62f;
            foreach (var g in card.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        }

        GameObject toast;
        void Toast(string text, float y = -150, float seconds = 2.4f)
        {
            if (toast != null) Destroy(toast);
            toast = new GameObject("Tutorial Toast", typeof(RectTransform), typeof(Image));
            toast.transform.SetParent(overlay.transform, false);
            var rt = (RectTransform)toast.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, 1);
            rt.anchoredPosition = new Vector2(0, y);
            var back = toast.GetComponent<Image>(); back.color = new Color(.13f, .08f, .05f, .82f); back.raycastTarget = false;
            var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(toast.transform, false);
            var lr = (RectTransform)label.transform; lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = lr.offsetMax = Vector2.zero;
            var t = label.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = 26; t.alignment = TextAlignmentOptions.Center; t.color = new Color(1, .86f, .42f);
            t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false;
            t.text = text;
            rt.sizeDelta = new Vector2(Mathf.Min(1200, t.GetPreferredValues(text).x + 36), 40);
            Destroy(toast, seconds);
        }

        IEnumerator PlayArrival()
        {
            player.SetGameplayBlocked(this, true);
            ownsMovementLock = true;
            hiddenCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            hiddenCanvases = System.Array.FindAll(hiddenCanvases, canvas => canvas.enabled && canvas.isRootCanvas &&
                !canvas.transform.IsChildOf(transform) && canvas.renderMode == RenderMode.ScreenSpaceOverlay);
            foreach (var canvas in hiddenCanvases) canvas.enabled = false;
            panel.gameObject.SetActive(false);
            if (openingFilm != null && openingFilm.Length > 0)
            {
                Film = OpeningFilm.Begin(openingFilm, font);
                Film.StartCoroutine(Film.Run());
                while (Film != null && Film.Playing) yield return null;
            }
            var harbor = FindAnyObjectByType<HarborArrival>();
            if (harbor != null)
            {
                var title = Title("ĐẢO SƯƠNG", "Bến cảng làng · Space để bỏ qua");
                if (grandmother == null && SpawnGrandmother(harbor.ship != null ? (Vector2)harbor.ship.position : harbor.LandingPoint, false, false) != null)
                    harbor.Companion = grandmother.transform;
                var play = StartCoroutine(harbor.Play(player));
                for (float t = 0; harbor.Playing; t += Time.deltaTime)
                {
                    if (title != null) title.alpha = Mathf.Clamp01(Mathf.Min((t - .8f) / .8f, (6.5f - t) / .8f));
                    yield return null;
                }
                if (title != null) Destroy(title.gameObject);
                harbor.Companion = null;
                yield return Reunion(harbor);
                Session.TutorialStep = Step.Movement;
                RestoreCanvases();
                panel.gameObject.SetActive(true);
                player.SetGameplayBlocked(this, false);
                ownsMovementLock = false;
                yield break;
            }
            cinema = Instantiate(arrivalPrefab.gameObject);
            var shot = cinema.GetComponent<IslandArrivalCinematic>();
            foreach (var child in cinema.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 30;
            shot.shotCamera.cullingMask = 1 << 30;
            shot.shotCamera.depth = 100;
            while (shot.TimeSeconds < IslandArrivalCinematic.Duration) yield return null;
            yield return Fade(1);
            Session.TutorialStep = Step.Movement;
            Destroy(cinema);
            RestoreCanvases();
            panel.gameObject.SetActive(true);
            player.SetGameplayBlocked(this, false);
            ownsMovementLock = false;
        }

        CanvasGroup Title(string heading, string sub)
        {
            var go = new GameObject("Arrival Title", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(overlay.transform, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, 1); rt.anchoredPosition = new Vector2(0, -70); rt.sizeDelta = new Vector2(900, 120);
            TMP_Text Line(string text, float size, float y, Color color)
            {
                var t = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                t.transform.SetParent(go.transform, false); t.rectTransform.anchoredPosition = new Vector2(0, y); t.rectTransform.sizeDelta = new Vector2(900, size * 1.4f);
                if (font != null) t.font = font;
                t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = color; t.raycastTarget = false;
                t.outlineWidth = .22f; t.outlineColor = new Color32(30, 18, 8, 255);
                return t;
            }
            Line(heading, 54, 20, new Color(1, .88f, .55f)).characterSpacing = 12;
            Line(sub, 20, -30, new Color(1, .95f, .85f));
            var group = go.GetComponent<CanvasGroup>(); group.alpha = 0; group.blocksRaycasts = false;
            return group;
        }

        void PlacePlayer(Vector3 position)
        {
            player.transform.position = position;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = position; body.linearVelocity = Vector2.zero; }
            foreach (var camera in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None)) camera.Snap();
        }

        ScenePortal Door(ScenePortal.Destination d) =>
            FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).Where(p => p.Target == d).OrderBy(p => p.InteractionPrompt != null ? 1 : 0).FirstOrDefault();

        [Header("Roads (Hub): the elder keeps to the dirt roads")]
        public UnityEngine.Tilemaps.Tilemap roadGround;
        public UnityEngine.Tilemaps.TileBase[] roadTiles;
        public Vector2 plazaCenter, plazaRadii;
        [Min(1)] public float grassCost = 8;
        HashSet<UnityEngine.Tilemaps.TileBase> roadSet;
        readonly Collider2D[] hits = new Collider2D[8];
        bool Free(Vector2 p)
        {
            if (WalkableSurface2D.FindAt(p) == null && WalkableSurface2D.FindAt(player.transform.position) != null) return false;
            var filter = new ContactFilter2D { useTriggers = false };
            int n = Physics2D.OverlapCircle(p, .28f, filter, hits);
            for (int i = 0; i < n; i++)
            {
                var col = hits[i];
                if (col.transform.IsChildOf(player.transform)) continue;
                if (col.attachedRigidbody != null && col.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic) continue;
                return false;
            }
            return true;
        }

        public bool OnRoad(Vector2 p)
        {
            if (roadGround == null || roadTiles == null || roadTiles.Length == 0) return true;
            if (plazaRadii.x > 0 && plazaRadii.y > 0 && (new Vector2((p.x - plazaCenter.x) / plazaRadii.x, (p.y - plazaCenter.y) / plazaRadii.y)).sqrMagnitude <= 1.15f) return true;
            roadSet ??= new HashSet<UnityEngine.Tilemaps.TileBase>(roadTiles.Where(t => t != null));
            var tile = roadGround.GetTile(roadGround.WorldToCell(p));
            return tile != null && roadSet.Contains(tile);
        }

        List<Vector3> FindPath(Vector2 from, Vector2 to)
        {
            const float cell = .5f;
            var min = Vector2.Min(from, to) - new Vector2(14, 14); var max = Vector2.Max(from, to) + new Vector2(14, 14);
            int w = Mathf.CeilToInt((max.x - min.x) / cell), h = Mathf.CeilToInt((max.y - min.y) / cell);
            var straight = new List<Vector3> { to };
            if (w * h > 160000) return straight;
            Vector2 P(int x, int y) => min + new Vector2((x + .5f) * cell, (y + .5f) * cell);
            int Index(Vector2 p) => Mathf.Clamp(Mathf.FloorToInt((p.x - min.x) / cell), 0, w - 1) + Mathf.Clamp(Mathf.FloorToInt((p.y - min.y) / cell), 0, h - 1) * w;
            var state = new sbyte[w * h]; var road = new sbyte[w * h]; var came = new int[w * h]; var cost = new float[w * h];
            for (int i = 0; i < came.Length; i++) { came[i] = -1; cost[i] = float.MaxValue; }
            bool Open(int i) { if (state[i] == 0) state[i] = (sbyte)(Free(P(i % w, i / w)) ? 1 : 2); return state[i] == 1; }
            float Weight(int i) { if (road[i] == 0) road[i] = (sbyte)(OnRoad(P(i % w, i / w)) ? 1 : 2); return road[i] == 1 ? 1 : grassCost; }
            int start = Index(from), goal = -1; float best = float.MaxValue; int bestCell = start;
            var heap = new List<(float c, int i)>();
            void Push(float c, int i)
            {
                heap.Add((c, i)); int k = heap.Count - 1;
                while (k > 0) { int up = (k - 1) / 2; if (heap[up].c <= heap[k].c) break; (heap[up], heap[k]) = (heap[k], heap[up]); k = up; }
            }
            (float c, int i) Pop()
            {
                var top = heap[0]; heap[0] = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1);
                for (int k = 0; ;)
                {
                    int l = k * 2 + 1, r = l + 1, m = k;
                    if (l < heap.Count && heap[l].c < heap[m].c) m = l;
                    if (r < heap.Count && heap[r].c < heap[m].c) m = r;
                    if (m == k) break;
                    (heap[m], heap[k]) = (heap[k], heap[m]); k = m;
                }
                return top;
            }
            cost[start] = 0; came[start] = start; Push(0, start);
            int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, dy = { 0, 0, 1, -1, 1, -1, 1, -1 };
            while (heap.Count > 0)
            {
                var (cc, c) = Pop();
                if (cc > cost[c]) continue;
                var cp = P(c % w, c / w);
                float d = Vector2.Distance(cp, to);
                if (d < best) { best = d; bestCell = c; }
                if (d < .9f) { goal = c; break; }
                for (int k = 0; k < 8; k++)
                {
                    int x = c % w + dx[k], y = c / w + dy[k];
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    int n = x + y * w;
                    if (!Open(n)) continue;
                    if (k >= 4 && (!Open(c % w + dx[k] + (c / w) * w) || !Open(c % w + (c / w + dy[k]) * w))) continue;
                    float step = (k >= 4 ? 1.4142f : 1) * Weight(n);
                    if (cc + step >= cost[n]) continue;
                    cost[n] = cc + step; came[n] = c; Push(cost[n], n);
                }
            }
            if (goal < 0) goal = bestCell;
            var cells = new List<Vector2>();
            for (int c = goal; ; c = came[c]) { cells.Add(P(c % w, c / w)); if (c == start) break; }
            cells.Reverse();
            var grassBefore = new int[cells.Count + 1];
            for (int i = 0; i < cells.Count; i++) grassBefore[i + 1] = grassBefore[i] + (OnRoad(cells[i]) ? 0 : 1);
            var result = new List<Vector3>();
            int at = 0;
            while (at < cells.Count - 1)
            {
                int far = at + 1;
                for (int j = cells.Count - 1; j > at + 1; j--) if (Clear(cells[at], cells[j], grassBefore[j + 1] - grassBefore[at])) { far = j; break; }
                result.Add(cells[far]); at = far;
            }
            if (best < 2.5f) result.Add(to);
            return result.Count > 0 ? result : straight;
        }

        bool Clear(Vector2 a, Vector2 b, int grassAllowed)
        {
            float len = Vector2.Distance(a, b);
            int grass = 0;
            for (float t = 0; t <= len; t += .25f)
            {
                var p = Vector2.Lerp(a, b, t / len);
                if (!Free(p)) return false;
                if (!OnRoad(p) && ++grass > grassAllowed * 2 + 1) return false;
            }
            return true;
        }

        void CreateOverlay()
        {
            overlay = new GameObject("Island Tutorial UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            var view = Instantiate(guidePrefab, overlay.transform, false);
            view.name = "Tutorial Guide";
            panel = view.GetComponentInChildren<TutorialGuideDisplay>(true);
            panelRect = (RectTransform)view.transform;
            foreach (var g in view.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            if (hintPrefab != null)
            {
                hint = Instantiate(hintPrefab, overlay.transform, false);
                hint.name = "Tutorial Hint";
                var hr = (RectTransform)hint.transform;
                hr.anchorMin = hr.anchorMax = hr.pivot = new Vector2(.5f, 0);
                hr.anchoredPosition = new Vector2(0, 4); hr.localScale = Vector3.one * .8f;
                foreach (var g in hint.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
                TMP_Text H(string n) => hint.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(x => x.name == n);
                hintTexts = new[] { H("Key"), H("Title"), H("Detail") };
                if (hintTexts.Any(x => x == null)) hintTexts = null;
                hint.SetActive(false);
            }
            var fade = new GameObject("Transition", typeof(RectTransform), typeof(Image));
            fade.transform.SetParent(overlay.transform, false);
            var fadeRect = (RectTransform)fade.transform;
            fadeRect.anchorMin = Vector2.zero; fadeRect.anchorMax = Vector2.one;
            fadeRect.offsetMin = fadeRect.offsetMax = Vector2.zero;
            transition = fade.GetComponent<Image>();
            transition.color = Color.clear;
            transition.raycastTarget = false;
            DockPanel();
        }

        IEnumerator Fade(float alpha)
        {
            if (transition == null) yield break;
            float initial = transition.color.a;
            for (float elapsed = 0; elapsed < .35f; elapsed += Time.unscaledDeltaTime)
            {
                transition.color = new Color(0, 0, 0, Mathf.Lerp(initial, alpha, elapsed / .35f));
                yield return null;
            }
            transition.color = new Color(0, 0, 0, alpha);
        }

        public bool QuestLessonRunning => Session.QuestLessonStep >= GameSession.QuestLesson.Lead && Session.QuestLessonStep < GameSession.QuestLesson.Done;
        bool questGreeted;
        Vector3 BoardFront
        {
            get
            {
                var board = MineDemo.Quests.QuestBoard.Current;
                return board != null ? board.transform.position + Vector3.down * 1.3f : transform.position;
            }
        }

        void StartQuestLesson()
        {
            if (overlay == null) CreateOverlay();
            overlay.SetActive(true); panel.gameObject.SetActive(true);
            if (Session.QuestLessonStep == GameSession.QuestLesson.Lead) BeginEscortTo(Step.Complete, BoardFront);
            else ShowGuideAt(BoardFront + new Vector3(1.4f, .3f));
        }

        void QuestPanel(string title, string detail, string key, string hint)
        {
            Show(title, detail, key, hint);
            panel.progress.text = "Ngày 2"; panel.progressFill.fillAmount = 1;
        }

        void UpdateQuestLesson()
        {
            var step = Session.QuestLessonStep;
            if (Where == Area.Home)
            {
                if (step == GameSession.QuestLesson.Lead)
                {
                    LeadOut();
                    QuestPanel("Theo ông lão", ElderGone ? "Ông lão đã ra ngoài.\nRa cửa để đi theo ông." : "Ông lão đi trước ra cửa,\ncháu theo sau.", "WASD", "Ông dẫn cháu ra bảng nhiệm vụ.");
                }
                else QuestPanel("Bảng nhiệm vụ", "Ra quảng trường, đến bảng nhiệm vụ\nvà nhận một việc.", "WASD", "Ông lão chờ cháu ở đó.");
                return;
            }
            if (Where != Area.Hub) return;
            switch (step)
            {
                case GameSession.QuestLesson.Lead:
                    if (!questGreeted && !busy && !player.GameplayBlocked)
                    {
                        questGreeted = true;
                        StartCoroutine(Say(storyPrefab, new[] { "Đi nào! Bảng nhiệm vụ ở quảng trường, cạnh đài phun nước. Người trong làng hay nhờ việc ở đó." }, null));
                    }
                    MoveGuide();
                    QuestPanel("Theo ông lão", GuideWaiting ? "Ông đang chờ cháu.\nDùng W A S D đi tới chỗ ông." : "Đi theo ông lão ra quảng trường.\nÔng sẽ chờ nếu cháu đi chậm.", "WASD", "Ông dẫn cháu tới bảng nhiệm vụ.");
                    if (EscortDone && Near(guide.position, 3f) && !busy && questGreeted)
                        StartCoroutine(Say(storyPrefab, new[]
                        {
                            "Đây là bảng nhiệm vụ của làng. Ai cần giúp gì thì ghi lên đây: thịt, da thú, quả rừng…",
                            "Cháu nhận việc ở bảng, rồi mang đủ đồ đến tận nhà người nhờ, nhấn F để giao và nhận tiền công. Mỗi lúc nhận tối đa 3 việc.",
                            "Thử xem bảng đi: đến gần bảng và nhấn F."
                        }, () => Session.QuestLessonStep = GameSession.QuestLesson.OpenBoard));
                    break;
                case GameSession.QuestLesson.OpenBoard:
                    QuestPanel("Xem bảng nhiệm vụ", "Đến gần bảng nhiệm vụ và nhấn F.", "F", "Bảng ở quảng trường, cạnh ông lão.");
                    if (MineDemo.UI.QuestBoardUI.IsOpen) Session.QuestLessonStep = GameSession.QuestLesson.Accept;
                    break;
                case GameSession.QuestLesson.Accept:
                    if (MineDemo.UI.QuestBoardUI.IsOpen)
                        QuestPanel("Nhận một việc", "Bấm NHẬN VIỆC ở một việc cháu làm được.", "CHUỘT", "Đủ đồ thì đem đến nhà người nhờ.");
                    else if (Session.ActiveQuests.Count == 0)
                        QuestPanel("Nhận một việc", "Mở lại bảng (F) và nhận một việc.", "F", "Bảng ở quảng trường, cạnh ông lão.");
                    if (Session.ActiveQuests.Count > 0 && !MineDemo.UI.QuestBoardUI.IsOpen && !busy)
                        StartCoroutine(Say(storyPrefab, new[]
                        {
                            "Tốt lắm! Việc đã nhận được ghi trong sổ nhiệm vụ: nhấn J, xem mục Phụ.",
                            "Gom đủ đồ thì đến nhà người nhờ, nhấn F để giao. Ông về đây, chúc cháu may mắn!"
                        }, () =>
                        {
                            Session.QuestLessonStep = GameSession.QuestLesson.Done;
                            if (guide) guide.gameObject.SetActive(false);
                        }));
                    break;
            }
        }

        GrandfatherChefVisualDisplay elderLook;
        SpriteRenderer elderLookRenderer;
        Vector3 elderLast;
        public GrandfatherChefVisualDisplay ElderLook => elderLook;
        void DressElder()
        {
            if (guide == null || elderVisualPrefab == null || elderLook != null) return;
            var go = Instantiate(elderVisualPrefab, guide, false);
            go.name = "Elder Visual"; go.transform.localPosition = Vector3.zero;
            elderLook = go.GetComponentInChildren<GrandfatherChefVisualDisplay>(true);
            elderLookRenderer = go.GetComponentInChildren<SpriteRenderer>(true);
            var root = guide.GetComponent<SpriteRenderer>();
            if (root != null) { elderLookRenderer.sortingLayerID = root.sortingLayerID; elderLookRenderer.sharedMaterial = root.sharedMaterial; root.enabled = false; }
            if (elderLookRenderer.sprite != null) elderPortrait = ElderFace(elderLookRenderer.sprite);
            elderLast = guide.position;
        }

        static Sprite ElderFace(Sprite s) =>
            s.rect.width < 64 ? s : Sprite.Create(s.texture, new Rect(s.rect.x + 21, s.rect.y + 30, 22, 24), new Vector2(.5f, .5f), s.pixelsPerUnit);

        void LateUpdate()
        {
            if (overlay != null && overlay.TryGetComponent<Canvas>(out var tutorialCanvas))
            {
                var curtain = SceneTransitionCurtain.Instance;
                tutorialCanvas.enabled = !(SceneTransition.IsLoading || (curtain != null && (curtain.IsBusy || curtain.Opacity > .01f)));
            }
            UpdateArrow();
            GrandmotherStaysBehind();
            if (elderLook == null || guide == null || !guide.gameObject.activeInHierarchy) return;
            var root = guide.GetComponent<SpriteRenderer>();
            guide.localScale = Vector3.one;
            Vector2 step = guide.position - elderLast; elderLast = guide.position;
            Vector2 velocity = Time.deltaTime > 0 && step.magnitude < 2 ? step / Time.deltaTime : Vector2.zero;
            Vector2 face = velocity.sqrMagnitude > .04f ? velocity : elderFaces ?? (player != null ? (Vector2)(player.transform.position - guide.position) : Vector2.down);
            elderLook.SetLocomotion(velocity.sqrMagnitude > .04f ? velocity : Vector2.zero, face);
            if (root != null)
            {
                elderLookRenderer.sortingOrder = root.sortingOrder;
                var c = elderLookRenderer.color; c.a = root.color.a; elderLookRenderer.color = c;
            }
        }

        bool StoryAllowed => Session.TutorialStep != Step.None || !System.Environment.GetCommandLineArgs().Any(a => a.StartsWith("--") && a.EndsWith("-check"));
        CharacterStatsUI stats;
        bool statsOpened;
        float statsClosedFor;
        public bool LevelLessonRunning { get; private set; }
        bool StoryMoments()
        {
            if (!StoryAllowed || Session.TutorialStep == Step.Arrival || SceneTransition.IsLoading) return false;
            if (!Session.LevelLessonDone && !busy && Session.Level.UnspentPoints > 0 && !player.GameplayBlocked && !LevelLessonRunning)
            {
                LevelLessonRunning = true;
                StartCoroutine(Say(storyPrefab, new[]
                {
                    "Cháu lên cấp rồi! Mỗi lần lên cấp, cháu được thêm 1 điểm chỉ số để tự rèn luyện.",
                    "Nhấn phím C (hoặc mở balo bằng phím I rồi chọn tab Chỉ số) để xem bảng chỉ số, chọn một dòng rồi bấm cộng điểm.",
                    "Thể chất thêm máu, Thể lực thêm năng lượng, Sức mạnh đánh đau hơn, Phòng thủ đỡ đòn tốt hơn, Sức mang chở được nhiều đồ hơn."
                }, () =>
                {
                    stats = FindAnyObjectByType<CharacterStatsUI>(FindObjectsInactive.Include);
                    if (stats != null) { stats.SetOpen(true); statsOpened = true; }
                    else { Session.LevelLessonDone = true; LevelLessonRunning = false; }
                    Toast("Chọn một chỉ số rồi bấm DÙNG 1 ĐIỂM");
                }));
                return true;
            }
            if (LevelLessonRunning && statsOpened && stats != null && !busy)
            {
                if (Session.Level.UnspentPoints == 0)
                {
                    Toast("Đã cộng điểm!");
                    Session.LevelLessonDone = true; LevelLessonRunning = false; statsOpened = false;
                    if (Session.TutorialActive && stats.ShowingStats) stats.SetOpen(false);
                    return false;
                }
                if (panel != null)
                {
                    Show("Cộng điểm chỉ số", "Chọn một chỉ số (Xem) rồi bấm DÙNG 1 ĐIỂM.", "C", "Cộng điểm xong mới đi tiếp được.");
                    if (Session.TutorialActive || overlay.activeSelf) DockPanel();
                }
                if (!stats.ShowingStats)
                {
                    statsClosedFor += Time.unscaledDeltaTime;
                    if (statsClosedFor > .35f) { statsClosedFor = 0; stats.SetOpen(true); Toast("Cộng điểm chỉ số xong mới đi tiếp được!"); }
                }
                else statsClosedFor = 0;
                return true;
            }
            if (LevelLessonRunning) return true;
            if (Where == Area.Hub && !Session.MerchantGreeted && !busy && !player.GameplayBlocked)
            {
                var merchant = FindAnyObjectByType<TravelingMerchant>();
                var clock = FindAnyObjectByType<HubTimeOfDay>();
                var stall = merchant != null && merchant.Visual != null ? merchant.Visual.transform.position : merchant != null ? merchant.transform.position : Vector3.zero;
                if (merchant != null && clock != null && clock.Day >= 3 && merchant.IsHere && (Near(stall, 6.5f) || Near(merchant.transform.position, 6.5f)))
                {
                    var body = merchant.Visual != null ? merchant.Visual : merchant.gameObject;
                    var look = body.GetComponentsInChildren<SpriteRenderer>().Where(s => s.enabled && s.gameObject.activeInHierarchy && s.sprite != null).OrderByDescending(s => s.bounds.size.y).FirstOrDefault();
                    StartCoroutine(Say(storyPrefab, new[]
                    {
                        "Ồ, một gương mặt mới! Chào cháu, ta là lái buôn. Cứ bốn ngày ta lại ghé chợ làng một lần.",
                        "Ta mang quần áo và trang sức ma pháp từ phương xa: mặc vào thì khỏe hơn, nhanh hơn, mang được nhiều hơn.",
                        "Hàng chỉ bày đúng hôm ta ghé thôi. Nhấn F ở quầy để xem nhé, chúc cháu săn được nhiều!"
                    }, () => Session.MerchantGreeted = true, "Lái buôn", MerchantFace(look), look != null ? look.transform : merchant.transform));
                    return true;
                }
            }
            return busy && !Session.TutorialActive;
        }

        static Sprite MerchantFace(SpriteRenderer look)
        {
            if (look == null || look.sprite == null) return null;
            var s = look.sprite;
            if (!s.name.StartsWith("vendor-idle") || s.rect.width < 150) return s;
            return Sprite.Create(s.texture, new Rect(s.rect.x + 60, s.rect.y + 50, 40, 44), new Vector2(.5f, .5f), s.pixelsPerUnit);
        }

        bool coaching; float coachUntil = -1; Vector2[] coachSides; readonly List<SpriteRenderer> sideArrows = new List<SpriteRenderer>();
        public bool Coaching => coaching;
        public string CoachTitle { get; private set; } = "";
        public int SideArrowsShown => sideArrows.Count(a => a != null && a.enabled);

        public void Coach(string title, string detail, string key, string hint, Vector2[] sides)
        {
            if (overlay == null) CreateOverlay();
            if (!overlay.activeSelf) overlay.SetActive(true);
            coaching = true; coachUntil = -1; coachSides = sides; CoachTitle = title;
            Show(title, detail, key, hint);
            panel.progress.text = ""; panel.progressFill.fillAmount = 1;
            panel.gameObject.SetActive(true); panelShown = true;
            if (hint != null && this.hint != null) { this.hint.SetActive(false); hintWanted = false; }
            DockPanel();
        }
        public void CoachNote(string title, string detail, float seconds) { Coach(title, detail, "", "", null); coachUntil = Time.unscaledTime + seconds; }
        public void EndCoach(float after) { if (!coaching) return; if (after <= 0) StopCoach(); else coachUntil = Time.unscaledTime + after; }

        void StopCoach()
        {
            coaching = false; coachSides = null; CoachTitle = "";
            foreach (var a in sideArrows) if (a != null) a.enabled = false;
        }

        bool CoachUpdate()
        {
            if (!coaching) return false;
            if (coachUntil > 0 && Time.unscaledTime >= coachUntil) { StopCoach(); return false; }
            int n = coachSides != null ? coachSides.Length : 0;
            while (sideArrows.Count < n) sideArrows.Add(MakeArrow("Side Arrow " + sideArrows.Count));
            for (int i = 0; i < sideArrows.Count; i++)
            {
                var a = sideArrows[i]; if (a == null) continue;
                a.enabled = i < n && talk == null;
                if (!a.enabled) continue;
                Vector2 dir = coachSides[i].normalized, from = (Vector2)player.transform.position + new Vector2(0, .55f);
                a.transform.position = (Vector3)(from + dir * (1.1f + Mathf.Sin(Time.unscaledTime * 7) * .12f));
                a.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            }
            return true;
        }

        bool storyRunning;
        GameObject grandmother;
        public bool StoryTalkRunning => storyRunning;
        public GameObject Grandmother => grandmother;

        bool StoryBeats()
        {
            AnimateStoryGuest();
            if (storyRunning) return true;
            if (!StoryAllowed || busy || player == null || player.GameplayBlocked || SceneTransition.IsLoading || LevelLessonRunning) return false;
            if (Session.TutorialStep == Step.Arrival || QuestLessonRunning) return false;
            bool storyTime = !Session.TutorialActive || Session.TutorialStep == Step.Sleep && Where == Area.Home;
            if (ChapterOne.SoupDue && storyTime && (Where == Area.Home || Where == Area.Restaurant && RestaurantQuiet))
            {
                TellStory(new[]
                {
                    "Ông: Hai suất ấy là công của cháu. Mai thử thêm món canh rau này, mình không phải chuyến nào cũng săn thịt.",
                    "Cháu: Vậy từ mai cháu giúp ông lo quán. Còn chuyện chiếc vòng, mình sẽ cùng tìm nhé.",
                    "Ông: Ừ. Ông vẫn giữ các thư cũ. Có người từng ghé quán biết về chuyến thám hiểm ấy."
                }, false, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M1Soup);
                    ChapterOne.Advance();
                    ChapterOne.Teach("forest_greens_soup", "Ông đã ghi món mới vào sổ của cháu");
                });
                return true;
            }
            if (ChapterOne.DinnerDue && Where == Area.Home && (!Session.TutorialActive || Session.TutorialStep == Step.Sleep))
            {
                TellStory(new[]
                {
                    "Bà: Canh còn nóng đấy. Ăn chậm thôi, đi đường cả ngày rồi.",
                    "Cháu: Mùi này giống hệt những bữa cơm hồi nhỏ.",
                    "Ông: Ông cứ nghĩ mãi đến ngày được đón hai bà cháu ở đây.",
                    "Cháu: Mai ông chỉ cháu khu rừng nhé. Cháu sẽ mang nguyên liệu về cho quán.",
                    "Bà: Được rồi. Nhưng tối nào cũng phải về ăn cơm đấy."
                }, true, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M1Dinner);
                    ChapterOne.Advance();
                    MineDemo.Progression.SaveGame.Save();
                });
                return true;
            }
            return ChapterBeats(storyTime);
        }

        bool chapterBeatPlayed;
        float nextStockCount;
        public void ChapterBeatAgain() => chapterBeatPlayed = false;
        GameObject storyGuest;
        Sprite[] storyGuestFrames;

        bool ChapterBeats(bool storyTime)
        {
            if (!storyTime || Session.StoryMilestone < 2) return false;
            bool home = Where == Area.Home, inRestaurant = Where == Area.Restaurant;
            if (inRestaurant && service != null && service.State != ServiceState.Closed) chapterBeatPlayed = false;
            if (ForestBeats()) return true;
            if (chapterBeatPlayed) return false;
            if (Where != Area.Hunt && Time.unscaledTime >= nextStockCount) { nextStockCount = Time.unscaledTime + 1; ChapterOne.CountStock(); }
            bool quiet = inRestaurant && RestaurantQuiet;
            if (ChapterOne.RegularDue && quiet)
                return Chapter(new[]
                {
                    "Khách quen: Hôm qua món thỏ ngon lắm. Hôm nay quán có món gì khác không?",
                    "Bà: Thử món nấm này nhé. Nấm thường xào với cỏ thơm, nhớ chừa chỗ trong túi cho cỏ thơm nữa.",
                    "Ông: Cháu không cần mang hết cả khu rừng về. Chọn đủ cho thực đơn tối nay là được."
                }, ChapterOne.Regular, true, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M2Lesson);
                    ChapterOne.Teach("sauteed_common_mushroom", "Bà dạy món mới cho khách quen");
                    ChapterOne.CountStock();
                });
            if (ChapterOne.EggWishDue && quiet)
                return Chapter(new[]
                {
                    "Khách quen: Món nấm xào vừa miệng lắm. Giá mà có thêm món trứng kiểu nhà làm nữa thì tuyệt.",
                    "Bà: Trứng gà rừng thì bà biết. Quá hai trăm mét, gà hay giấu tổ trong mấy lùm cây rậm.",
                    "Cháu: Vậy chuyến sau cháu tìm trứng về cho bà."
                }, ChapterOne.Regular, true, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M2Done);
                    ChapterOne.Advance();
                });
            if (ChapterOne.EggLessonDue && (home || quiet))
            {
                if (home) GrandmotherStirring();
                return Chapter(new[]
                {
                    "Bà: Trứng còn ấm đây này. Hồi nhỏ cứ nghe tiếng gà ngoài sân là cháu đòi món này.",
                    "Cháu: Bà chỉ cháu nhé. Cháu muốn khách tới quán cũng được ăn thử.",
                    "Bà: Đảo trứng với rau rừng, lửa vừa thôi. Bán kèm gà quay nữa là đủ một mâm."
                }, null, !home, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M3Lesson);
                    ChapterOne.Teach("forest_egg_greens", "Bà dạy món trứng hồi nhỏ của cháu");
                    ChapterOne.CountStock();
                });
            }
            if (ChapterOne.LetterDue && (home || quiet))
            {
                interlude = () => Reveal(MineDemo.Progression.StoryItems.LetterCopy); interludeAt = 2;
                return Chapter(new[]
                {
                    "Ông: Món trứng của bà bán hết veo. Khách còn hỏi mai có nữa không.",
                    "Ông: Lá thư cũ nhắc tới chiếc vòng của cháu có một dấu vẽ ở góc. Ông chép lại cho cháu đây.",
                    "Ông: Cất bản sao lá thư này. Có dịp gặp người từng đi biển, cháu thử hỏi xem họ nhận ra điều gì không.",
                    "Cháu: Cháu sẽ giữ cẩn thận."
                }, null, false, () =>
                {
                    Session.AddStoryItem(MineDemo.Progression.StoryItems.LetterCopy);
                    Session.SetStoryFlag(ChapterOne.M3Done);
                    ChapterOne.Advance();
                });
            }
            if (ChapterOne.SparrowLessonDue && (home || quiet))
            {
                if (home) GrandmotherStirring();
                return Chapter(new[]
                {
                    "Ông: Chim sẻ nướng với cỏ thơm, hồi trẻ ông hay làm cho cả đoàn.",
                    "Bà: Còn quả rừng thì trộn việt quất, mâm xôi với dâu rừng là thành món tráng miệng.",
                    "Ông: Người đi biển thích món có vị rừng lắm. Mời họ một bữa, biết đâu lại hỏi được chuyện lá thư."
                }, null, !home, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M4Lesson);
                    ChapterOne.Teach("roasted_sparrow", "Ông dạy món của đoàn săn năm xưa");
                    ChapterOne.Teach("mixed_forest_berries", "Bà dạy món tráng miệng quả rừng");
                    ChapterOne.Advance();
                });
            }
            if (ChapterOne.SailorTalkDue && quiet)
            {
                interlude = () => Reveal(MineDemo.Progression.StoryItems.StreamNotes); interludeAt = 3;
                return Chapter(new[]
                {
                    "Khách đi biển: Lâu lắm rồi mới được bữa ngon thế này. Cảm ơn cháu.",
                    "Cháu: Bác có nhận ra dấu trong bản sao thư này không?",
                    "Khách đi biển: Ta từng chở đồ cho đoàn dùng dấu ấy. Họ đi theo tuyến suối, rồi vào nhánh có cây cổ thụ.",
                    "Ông: Vậy là có hướng để tìm rồi. Nhưng cháu cứ làm quen đường suối trước; đi xa phải biết cả đường về."
                }, ChapterOne.Sailor, false, () =>
                {
                    Session.AddStoryItem(MineDemo.Progression.StoryItems.StreamNotes);
                    Session.SetStoryFlag(ChapterOne.M4Clue);
                    ChapterOne.Advance();
                });
            }
            if (ChapterOne.VenisonLessonDue && (home || quiet))
                return Chapter(new[]
                {
                    "Ông: Thịt hươu nặng hơn thịt thỏ. Có thể chia hai chuyến, đừng cố tới mức không về nổi.",
                    "Cháu: Lần sau cháu sẽ chừa chỗ trước khi đi.",
                    "Ông: Hươu áp chảo với thảo mộc, ông chỉ một lần là cháu làm được.",
                    "Ông: Phía trước có chỗ trở về. Tìm được nó, cháu sẽ đỡ phải đi lại cả đoạn đường này."
                }, null, false, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M5Lesson);
                    ChapterOne.Teach("venison_pan_seared", "Ông dạy món hươu đầu tiên");
                    ChapterOne.Advance();
                });
            if (ChapterOne.BoarLessonDue && (home || quiet))
                return Chapter(new[]
                {
                    "Ông: Cháu né được cú lao của nó rồi đấy. Nhìn hướng đầu nó là đoán được, phải không?",
                    "Cháu: Lúc đầu cháu sợ lắm, nhưng né sang bên thì nó lao hụt.",
                    "Ông: Thịt lợn rừng nướng với cỏ thơm là ngon nhất. Ông chỉ cho."
                }, null, false, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M6Lesson);
                    ChapterOne.Teach("herb_roasted_boar", "Ông dạy sau bài né lợn rừng");
                    ChapterOne.Advance();
                });
            if (ChapterOne.ReturnTalkDue && (home || quiet))
                return Chapter(new[]
                {
                    "Ông: Cháu đã biết tự tìm đường lui rồi. Cần nghỉ thì về, không ai bắt phải săn hết hôm nay.",
                    "Cháu: Có chỗ trở về này, lần sau cháu có thể dành sức tìm nhánh cây cổ thụ."
                }, null, false, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M6Done);
                    ChapterOne.Advance();
                });
            if (ChapterOne.MushroomLessonDue && (home || quiet))
                return Chapter(new[]
                {
                    "Cháu: Ông ơi, dấu khắc dưới Cây cổ thụ giống hệt ghi chép của bác đi biển.",
                    "Ông: Nhánh ấy dẫn tới một căn nhà cũ. Mang ghi chép về đã, rồi mình tính chuyến tiếp.",
                    "Ông: Nấm rừng om với thịt hươu, còn nấm trắng thì áp chảo. Hai món này đủ cho cháu đi xa thêm một đoạn."
                }, null, false, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M7Lesson);
                    ChapterOne.Teach("venison_forest_mushroom", "Ông dạy sau khi cháu ghi được dấu khắc");
                    ChapterOne.Teach("seared_white_mushroom", "Ông dạy sau khi cháu ghi được dấu khắc");
                    ChapterOne.Advance();
                });
            if (ChapterOne.DiaryTalkDue && (home || quiet))
                return Chapter(new[]
                {
                    "Ông: Dấu ở căn nhà khớp với thư cũ. Ta đang lần đúng đường, nhưng chưa biết ai đã viết trang này.",
                    "Cháu: Trang cuối chỉ tới dấu vách ở phế tích cuối rừng.",
                    "Ông: Từ từ thôi. Dân làng vừa hỏi đặt một bữa tiệc, mình chuẩn bị cho chu đáo đã."
                }, null, false, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M8Done);
                    ChapterOne.Advance();
                });
            if (ChapterOne.MenuLessonDue && (home || quiet))
            {
                if (home) GrandmotherStirring();
                return Chapter(new[]
                {
                    "Bà: Dân làng đặt một bữa tiệc ở quán đấy. Rau quý trộn với lý chua và bạc hà, khách nào cũng thích.",
                    "Ông: Còn thịt hươu thì nướng với hương thảo. Hai món này đủ sang để lên thực đơn tiệc.",
                    "Cháu: Cháu sẽ nấu thử trong ca tới."
                }, null, !home, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M9Lesson);
                    ChapterOne.Teach("premium_greens_salad", "Bà dạy cho thực đơn bữa tiệc");
                    ChapterOne.Teach("rosemary_venison", "Ông dạy cho thực đơn bữa tiệc");
                    ChapterOne.Advance();
                });
            }
            if (ChapterOne.CompareTalkDue && (home || quiet))
                return Chapter(new[]
                {
                    "Ông: Trang sổ ghi họ đi tiếp lên đồi. Đặt cạnh lá thư thì thấy đoạn cuối đã bị mất.",
                    "Cháu: Cháu sẽ kiểm tra lối ấy, tới tận phế tích cuối rừng. Nguyên liệu cho bữa tiệc cũng nằm trên đường.",
                    "Bà: Cứ xem kho trước. Nhà mình đã có sẵn một phần, không cần gánh hết về trong một chuyến."
                }, null, true, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M9Done);
                    ChapterOne.Advance();
                });
            if (ChapterOne.FeastTalkDue && (home || quiet))
            {
                var lines = new List<string>
                {
                    "Bà: Cả làng còn nhắc mãi bữa tiệc hôm nay. Cháu làm ông bà nở mày nở mặt quá.",
                    "Cháu: Ông ơi, bản chà ở phế tích trùng với dấu trong nhật ký và góc lá thư.",
                    "Ông: Vậy thư và cuốn sổ cùng nói về một đoàn. Người viết sổ có thể biết chuyện chiếc vòng của cháu.",
                    "Ông: Phần sổ còn lại chắc đã theo đoàn ra cảng. Lần tới mình hỏi người giữ sổ ở cảng xem sao."
                };
                if (Session.HasStoryFlag(ChapterOne.DogHome)) lines.Insert(1, "Bà: Chó trắng cũng được phần một khúc xương to đấy.");
                return Chapter(lines.ToArray(), null, true, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M10Done);
                    ChapterOne.Advance();
                });
            }
            if (ChapterOne.DogWelcomeDue && home)
                return Chapter(new[]
                {
                    "Bà: Trải tấm này cạnh bếp nhé, đừng sát lửa quá.",
                    "Ông: Cháu không bỏ nó lại. Từ nay nhà mình có thêm một người bạn rồi."
                }, null, true, () =>
                {
                    Session.SetStoryFlag(ChapterOne.DogWelcomed);
                    Toast("Chó trắng nằm nghỉ cạnh bếp · ngủ một đêm cho chân nó lành", -305, 4.5f);
                });
            if (ChapterOne.DogMorningDue && home)
                return Chapter(new[]
                {
                    "Cháu: Chân còn đau thì cứ nghỉ. Khi nào khỏe hẳn, tao sẽ dẫn mày đi cùng."
                }, null, false, () =>
                {
                    Session.SetStoryFlag(ChapterOne.DogRested);
                }, false);
            return false;
        }

        bool ForestBeats()
        {
            if (Where != Area.Hunt || Session.TutorialActive) return false;
            if (ChapterOne.MarkTalkDue)
                return Chapter(new[]
                {
                    "Cháu: Dấu này giống bản ghi người khách đưa. Vậy đoàn đã đi qua đây thật.",
                    Session.HasStoryFlag(ChapterOne.DogHealed) ? "Cháu: Nhánh này dẫn xuống căn nhà cũ. Về kể cho ông nghe đã."
                        : Session.HasStoryFlag(ChapterOne.DogFound) ? "Cháu: Con chó ở bãi cỏ gần điểm về vẫn còn bị sói vây... Mình phải quay lại giúp nó."
                        : "Cháu: Hình như có tiếng chó ở bãi cỏ gần điểm về 600 m... Mình phải ghé xem."
                }, null, false, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M7MarkTold);
                    Toast("Đã ghi dấu khắc vào sổ · về kể cho ông nghe", -305, 4.5f);
                }, false);
            if (ChapterOne.CookbookTalkDue)
            {
                interlude = () => Reveal(MineDemo.Progression.StoryItems.OldCookbook); interludeAt = 1;
                return Chapter(new[]
                {
                    "Cháu: Trang này vẫn đọc được. Trong sổ có cả món ăn và ghi chép chuyến đi.",
                    "Cháu: Dấu vẽ ở góc trang giống hệt lá thư cũ. Phải mang về cho ông xem."
                }, null, false, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M8CookbookTold);
                    ChapterOne.CookbookRecipes();
                }, false);
            }
            if (ChapterOne.RubbingTalkDue)
            {
                interlude = () => Reveal(MineDemo.Progression.StoryItems.RuinRubbing); interludeAt = 1;
                return Chapter(new[]
                {
                    "Cháu: Bản chà ở phế tích trùng với dấu trong nhật ký.",
                    "Cháu: Về thôi. Quán còn bữa tiệc phải lo, rồi đưa ông xem tờ này."
                }, null, false, () =>
                {
                    Session.SetStoryFlag(ChapterOne.M10RubbingTold);
                    ChapterOne.FeastRecipe();
                }, false);
            }
            return false;
        }

        void StoryToast(string text)
        {
            if (!StoryAllowed) return;
            if (overlay == null) CreateOverlay();
            if (panel == null) return;
            if (!Session.TutorialActive)
            {
                if (!overlay.activeSelf) overlay.SetActive(true);
                if (talk == null) panel.gameObject.SetActive(false);
            }
            Toast(text, -305, 4f);
        }
        void MilestoneDone(int m)
        {
            var milestone = ChapterOne.Milestones.FirstOrDefault(x => x.number == m);
            if (milestone != null) StoryToast(m >= ChapterOne.Milestones.Length ? $"Hoàn thành Mốc {m} · {milestone.title} · Hết chương 1" : $"Hoàn thành Mốc {m} · {milestone.title}");
        }

        bool Chapter(string[] lines, string guest, bool family, System.Action done, bool withElder = true)
        {
            chapterBeatPlayed = true;
            if (guest != null) ShowStoryGuest(guest);
            bool grandmaOut = family && Where == Area.Restaurant;
            TellStory(lines, family, () =>
            {
                done?.Invoke();
                if (storyGuest != null) StartCoroutine(GuestLeaves(storyGuest));
                storyGuest = null;
                if (grandmaOut && grandmother != null) grandmother.SetActive(false);
                MineDemo.Progression.SaveGame.Save();
            }, withElder);
            return true;
        }

        void GrandmotherStirring()
        {
            if (grandmother == null) GrandmotherAtStove();
            if (grandmother == null) return;
            grandmother.SetActive(true);
            grandmother.GetComponentInChildren<GrandmotherCookVisualDisplay>(true)?.SetCooking(true, false);
        }

        void ShowStoryGuest(string guest)
        {
            service ??= FindAnyObjectByType<RestaurantService>();
            var look = service != null ? service.StoryLook(guest) : null;
            if (look == null || look.idle == null || look.idle.Length == 0 || player == null) return;
            Vector2 p = player.transform.position, at = p + new Vector2(-1.3f, .2f);
            if (!Free(at)) at = p + new Vector2(1.3f, -.3f);
            if (!Free(at)) at = p + new Vector2(0, -1.1f);
            storyGuest = new GameObject("Story Guest (" + guest + ")");
            storyGuest.transform.position = at;
            var sr = storyGuest.AddComponent<SpriteRenderer>();
            if (service.CustomerMaterial != null) sr.sharedMaterial = service.CustomerMaterial;
            sr.sprite = look.idle[0];
            sr.sortingOrder = 1000 - Mathf.RoundToInt(at.y * 100);
            storyGuestFrames = look.idle;
        }

        void AnimateStoryGuest()
        {
            if (storyGuest == null || storyGuestFrames == null || storyGuestFrames.Length == 0) return;
            var sr = storyGuest.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sprite = storyGuestFrames[(int)(Time.time * 6) % storyGuestFrames.Length];
        }

        IEnumerator GuestLeaves(GameObject who)
        {
            var sr = who != null ? who.GetComponent<SpriteRenderer>() : null;
            for (float t = 0; sr != null && t < .6f; t += Time.deltaTime) { sr.color = new Color(1, 1, 1, 1 - t / .6f); yield return null; }
            if (who != null) Destroy(who);
        }

        bool RestaurantQuiet
        {
            get
            {
                service ??= FindAnyObjectByType<RestaurantService>();
                restaurantHud ??= FindAnyObjectByType<RestaurantHUD>();
                return service != null && service.State == ServiceState.Closed &&
                       (restaurantHud == null || !restaurantHud.MenuOpen && !restaurantHud.SummaryOpen && !restaurantHud.PourOpen) &&
                       (chestUI == null || !chestUI.IsOpen);
            }
        }

        void TellStory(string[] lines, bool family, System.Action done, bool withElder = true)
        {
            storyRunning = true;
            if (overlay == null) CreateOverlay();
            if (!overlay.activeSelf) overlay.SetActive(true);
            panel.gameObject.SetActive(false);
            bool elderHere = guide != null && guide.gameObject.activeSelf;
            if (!elderHere && guide != null && withElder)
            {
                Vector2 p = player.transform.position, at = p + new Vector2(1.3f, .4f);
                if (!Free(at)) at = p + new Vector2(-1.3f, .4f);
                ShowGuideAt(at);
                elderLast = guide.position;
            }
            if (family) BringGrandmother();
            StartCoroutine(Say(storyPrefab, lines, () =>
            {
                storyRunning = false;
                done?.Invoke();
                if (!Session.TutorialActive)
                {
                    if (!elderHere && guide != null) guide.gameObject.SetActive(false);
                    overlay.SetActive(toast != null);
                    if (toast != null) panel.gameObject.SetActive(false);
                }
                else panel.gameObject.SetActive(true);
            }, "Ông", elderPortrait, guide != null && guide.gameObject.activeSelf ? guide : null));
        }

        void BringGrandmother()
        {
            Vector2 p = player.transform.position;
            Vector2 at = guide != null && guide.gameObject.activeSelf ? (Vector2)guide.position + new Vector2(1.1f, -.2f) : p + new Vector2(-1.3f, .4f);
            if (!Free(at)) at = p + new Vector2(-1.3f, .4f);
            if (!Free(at)) at = p + new Vector2(0, -1.1f);
            if (grandmother == null) SpawnGrandmother(at, false, false);
            else { grandmother.SetActive(true); PlaceGrandmother(at, false, false); }
        }

        GameObject SpawnGrandmother(Vector2 at, bool cooking, bool faceAway)
        {
            var prefab = MineDemo.UI.FeedbackUILibrary.Instance != null ? MineDemo.UI.FeedbackUILibrary.Instance.grandmother : null;
            if (prefab == null || player == null) return null;
            grandmother = Instantiate(prefab, at, Quaternion.identity);
            grandmother.name = "Grandmother";
            var body = player.GetComponentsInChildren<SpriteRenderer>().OrderByDescending(r => r.bounds.size.y).FirstOrDefault();
            foreach (var sr in grandmother.GetComponentsInChildren<SpriteRenderer>(true))
                if (body != null) { sr.sortingLayerID = body.sortingLayerID; sr.sharedMaterial = body.sharedMaterial; }
            PlaceGrandmother(at, cooking, faceAway);
            return grandmother;
        }

        void PlaceGrandmother(Vector2 at, bool cooking, bool faceAway)
        {
            if (grandmother == null) return;
            grandmother.transform.position = at;
            grandmother.transform.localScale = Vector3.one;
            grandmother.GetComponentInChildren<GrandmotherCookVisualDisplay>(true)?.SetCooking(cooking, faceAway);
            SortGrandmother();
        }

        void SortGrandmother()
        {
            if (grandmother == null) return;
            int order = 1000 - Mathf.RoundToInt(grandmother.transform.position.y * 100);
            foreach (var sr in grandmother.GetComponentsInChildren<SpriteRenderer>(true)) sr.sortingOrder = order;
        }

        public bool ReunionPlayed { get; private set; }
        public bool ReunionPlaying { get; private set; }
        Vector2? elderFaces;

        Vector2 HarborElderSpot(HarborArrival harbor)
        {
            Vector2 elder = harbor.LandingPoint + new Vector3(-1.8f, .9f);
            if (!Free(elder)) elder = harbor.LandingPoint + Vector3.left * 1.8f;
            return elder;
        }

        IEnumerator Reunion(HarborArrival harbor)
        {
            var prefab = MineDemo.UI.FeedbackUILibrary.Instance != null ? MineDemo.UI.FeedbackUILibrary.Instance.reunion : null;
            if (grandmother == null || guide == null || prefab == null) yield break;
            ReunionPlaying = true;
            Vector2 elderStart = HarborElderSpot(harbor), center = elderStart + new Vector2(.625f, 0), grandmaStart = center + new Vector2(.6875f, 0);
            ShowGuideAt(elderStart);
            elderLast = guide.position;
            elderFaces = Vector2.right;
            Vector2 from = grandmother.transform.position;
            for (float t = 0, n = Mathf.Max(.5f, Vector2.Distance(from, grandmaStart) / 2.4f); t < n; t += Time.deltaTime)
            {
                grandmother.transform.position = Vector2.Lerp(from, grandmaStart, t / n);
                grandmother.transform.localScale = new Vector3(1, 1 + Mathf.Abs(Mathf.Sin(t * 10)) * .04f, 1);
                SortGrandmother();
                yield return null;
            }
            PlaceGrandmother(grandmaStart, false, false);
            yield return new WaitForSeconds(.35f);
            var hug = Instantiate(prefab, center, Quaternion.identity);
            hug.name = "Grandparents Reunion";
            var hugLook = hug.GetComponentInChildren<MineDemo.VFX.GrandparentsReunionVisualDisplay>(true);
            var body = player.GetComponentsInChildren<SpriteRenderer>().OrderByDescending(r => r.bounds.size.y).FirstOrDefault();
            foreach (var sr in hug.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (body != null) { sr.sortingLayerID = body.sortingLayerID; sr.sharedMaterial = body.sharedMaterial; }
                sr.sortingOrder = 1000 - Mathf.RoundToInt(center.y * 100);
            }
            var hidden = guide.GetComponentsInChildren<SpriteRenderer>(true).Concat(grandmother.GetComponentsInChildren<SpriteRenderer>(true)).Where(r => r.enabled).ToArray();
            foreach (var r in hidden) r.enabled = false;
            hugLook?.Play();
            var k = Keyboard.current;
            for (float t = 0; t < MineDemo.VFX.GrandparentsReunionVisualDisplay.Duration + .9f; t += Time.deltaTime)
            {
                if (k != null && (k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) break;
                if (hugLook != null && hugLook.Finished && t > MineDemo.VFX.GrandparentsReunionVisualDisplay.Duration + .6f) break;
                yield return null;
            }
            Destroy(hug);
            guide.position = center + new Vector2(-.1875f, 0); elderLast = guide.position;
            PlaceGrandmother(center + new Vector2(.1875f, 0), false, false);
            foreach (var r in hidden) if (r != null) r.enabled = true;
            for (float t = 0; t < .45f; t += Time.deltaTime)
            {
                float u = t / .45f;
                guide.position = Vector2.Lerp(center + new Vector2(-.1875f, 0), elderStart, u);
                grandmother.transform.position = Vector2.Lerp(center + new Vector2(.1875f, 0), grandmaStart, u);
                SortGrandmother();
                yield return null;
            }
            guide.position = elderStart;
            PlaceGrandmother(grandmaStart, false, false);
            elderFaces = null;
            ReunionPlayed = true; ReunionPlaying = false;
        }

        void GrandmotherStaysBehind()
        {
            if (grandmother == null || !grandmother.activeSelf || !ReunionPlayed || ReunionPlaying || Where != Area.Hub) return;
            grandmother.transform.localScale = Vector3.one;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 v = cam.WorldToViewportPoint(grandmother.transform.position);
            bool seen = v.x > -.15f && v.x < 1.15f && v.y > -.15f && v.y < 1.25f;
            if (!seen) grandmother.SetActive(false);
        }

        void GrandmotherAtStove()
        {
            var kitchen = FindAnyObjectByType<HomeKitchen>();
            if (kitchen == null || grandmother != null) return;
            var col = kitchen.GetComponent<Collider2D>();
            Vector2 stove = col != null ? (Vector2)col.bounds.center : (Vector2)kitchen.transform.position;
            float below = col != null ? col.bounds.min.y : stove.y;
            Vector2 at = new Vector2(stove.x, below - .3f);
            if (!Free(at)) at = new Vector2(stove.x + .6f, below - .3f);
            SpawnGrandmother(at, true, true);
        }

        (string who, string text, Sprite face) Speaker(string line, string who, Sprite face)
        {
            if (line.StartsWith("Ông: ")) return ("Ông", line.Substring(5), elderPortrait != null ? elderPortrait : face);
            if (line.StartsWith("Bà: ")) return ("Bà", line.Substring(4), GrandmotherFace() ?? face);
            if (line.StartsWith("Cháu: ")) return ("Cháu", line.Substring(6), PlayerFace() ?? face);
            foreach (var guest in new[] { ChapterOne.Regular, ChapterOne.Sailor })
            {
                string name = ChapterOne.GuestName(guest) + ": ";
                if (line.StartsWith(name)) return (ChapterOne.GuestName(guest), line.Substring(name.Length), storyGuestFrames != null && storyGuestFrames.Length > 0 ? storyGuestFrames[0] : face);
            }
            return (who, line, face);
        }

        Sprite GrandmotherFace() => grandmother != null ? grandmother.GetComponentsInChildren<SpriteRenderer>(true).Select(s => s.sprite).FirstOrDefault(s => s != null) : null;
        Sprite PlayerFace() => player != null ? player.GetComponentsInChildren<SpriteRenderer>().Where(r => r.sprite != null).OrderByDescending(r => r.bounds.size.y).Select(r => r.sprite).FirstOrDefault() : null;

        void OnEnable()
        {
            ScenePortal.TutorialGate = AllowDoor; HomeBed.SleepGate = AllowSleep;
            ChapterOne.Completed += MilestoneDone; ChapterOneForest.Found += StoryToast;
        }

        float refusedAt = -10;
        void Refuse(string why)
        {
            if (overlay == null || Time.unscaledTime < refusedAt + 1.5f) return;
            refusedAt = Time.unscaledTime;
            if (!overlay.activeSelf) overlay.SetActive(true);
            Toast(why);
        }
        string FinishFirst => LevelLessonRunning ? "Cộng điểm chỉ số xong mới đi tiếp được!"
            : "Làm xong hướng dẫn trước đã" + (string.IsNullOrEmpty(Objective) ? "!" : ": " + Objective.Split('\n')[0]);

        bool AllowDoor(ScenePortal.Destination d)
        {
            bool open = DoorOpen(d);
            if (!open) Refuse(FinishFirst);
            return open;
        }

        public bool DoorOpen(ScenePortal.Destination d)
        {
            const ScenePortal.Destination Hub = ScenePortal.Destination.Hub, Home = ScenePortal.Destination.Home;
            if (LevelLessonRunning) return false;
            if (QuestLessonRunning) return Where != Area.Hub && d == Hub;
            if (!Session.TutorialActive) return true;
            var s = Session.TutorialStep;
            switch (Where)
            {
                case Area.Hub:
                    if (s <= Step.FollowGuide) return d == Home && Session.TutorialIntroDone;
                    if (s == Step.GoToHunt) return d == ScenePortal.Destination.Hunt;
                    if (s >= Step.FollowToRestaurant && s <= Step.FinishShift) return d == ScenePortal.Destination.Restaurant && Session.TutorialBlacksmithDone;
                    return d == Home;
                case Area.Home: return d == Hub && s >= Step.GoToHunt && s <= Step.GoHomeToSleep;
                case Area.Hunt: return d == Hub && s >= Step.ReturnVillage;
                default: return d == Hub && s >= Step.GoHomeToSleep;
            }
        }

        bool AllowSleep()
        {
            if (LevelLessonRunning) { Refuse(FinishFirst); return false; }
            if (!Session.TutorialActive || Session.TutorialStep >= Step.GoHomeToSleep) return true;
            Refuse("Chưa tới lúc ngủ: làm xong hướng dẫn hôm nay trước đã.");
            return false;
        }

        SpriteRenderer arrow, mark;
        public bool ArrowShown => arrow != null && arrow.enabled;
        public Vector3 ArrowDirection => arrow != null ? arrow.transform.right : Vector3.zero;
        public Vector3? WayGoal
        {
            get
            {
                if (player == null || busy || Cinematic || LevelLessonRunning || coaching) return null;
                if (QuestLessonRunning)
                {
                    if (Where == Area.Home) return Door(ScenePortal.Destination.Hub)?.transform.position;
                    if (Where != Area.Hub) return null;
                    return Session.QuestLessonStep == GameSession.QuestLesson.Lead && path.Count > 0 ? EscortTarget : BoardFront;
                }
                if (!Session.TutorialActive || Session.TutorialStep <= Step.Arrival) return null;
                var s = Session.TutorialStep;
                switch (Where)
                {
                    case Area.Hub:
                        if (escortFor == Step.None || path.Count == 0) return null;
                        return EscortDone && doorIn.HasValue && (s != Step.FollowGuide || Session.TutorialIntroDone) ? doorIn : EscortTarget;
                    case Area.Home:
                        return s >= Step.GoToHunt && s <= Step.GoHomeToSleep ? Door(ScenePortal.Destination.Hub)?.transform.position : (Vector3?)null;
                    case Area.Hunt:
                        return s == Step.ReturnVillage ? Door(ScenePortal.Destination.Hub)?.transform.position : (Vector3?)null;
                    default:
                        if (s == Step.StorePantry) return chestUI != null && chestUI.IsOpen ? null : PantrySpot;
                        return s == Step.GoHomeToSleep ? Door(ScenePortal.Destination.Hub)?.transform.position : (Vector3?)null;
                }
            }
        }

        StorageChest pantryChest;
        public Vector3? PantrySpot
        {
            get
            {
                if (pantryChest == null) pantryChest = FindObjectsByType<StorageChest>(FindObjectsSortMode.None).FirstOrDefault(c => c.Type == StorageChest.Kind.Pantry);
                return pantryChest != null ? pantryChest.transform.position : (Vector3?)null;
            }
        }

        public MineDemo.Quests.QuestGiver HandInGiver
        {
            get
            {
                if (player == null || busy || Cinematic || coaching || LevelLessonRunning || QuestLessonRunning || Where != Area.Hub || player.GameplayBlocked) return null;
                if (Session.ActiveQuests.Count == 0) return null;
                MineDemo.Quests.QuestGiver best = null; float nearest = float.MaxValue;
                foreach (var g in MineDemo.Quests.QuestGiver.Live)
                {
                    if (g == null || !g.CanHandIn) continue;
                    float d = Vector2.Distance(player.transform.position, g.transform.position);
                    if (d < nearest) { nearest = d; best = g; }
                }
                return best;
            }
        }
        public string HandInToldFor { get; private set; }
        void HandInToast(MineDemo.Quests.QuestGiver giver)
        {
            var q = giver.ActiveQuest;
            if (q == null || HandInToldFor == q.Id || talk != null || toast != null || SceneTransition.IsLoading) return;
            if (overlay == null) CreateOverlay();
            if (panel == null) return;
            HandInToldFor = q.Id;
            if (!Session.TutorialActive) { if (!overlay.activeSelf) overlay.SetActive(true); panel.gameObject.SetActive(false); }
            Toast($"Đủ đồ cho việc \"{q.Title}\" rồi · theo mũi tên đến {giver.DisplayName} để giao", -150, 4f);
        }

        void UpdateArrow()
        {
            var goal = overlay != null && overlay.activeSelf ? WayGoal : null;
            if (!goal.HasValue && HandInGiver is MineDemo.Quests.QuestGiver handIn) { goal = handIn.transform.position; HandInToast(handIn); }
            bool show = goal.HasValue && !Near(goal.Value, 2.2f) && !SceneTransition.IsLoading;
            if (show && arrow == null) { arrow = MakeArrow("Way Arrow"); mark = MakeArrow("Way Mark"); }
            if (arrow == null) return;
            arrow.enabled = mark.enabled = show;
            if (!show) return;
            float t = Time.unscaledTime;
            Vector2 from = (Vector2)player.transform.position + new Vector2(0, .55f);
            Vector2 dir = ((Vector2)goal.Value - from).normalized;
            arrow.transform.position = (Vector3)(from + dir * (1.15f + Mathf.Sin(t * 6) * .12f));
            arrow.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            mark.transform.position = goal.Value + new Vector3(0, 1.5f + Mathf.Abs(Mathf.Sin(t * 4)) * .3f, 0);
            mark.transform.rotation = Quaternion.Euler(0, 0, -90);
        }

        static Sprite arrowSprite;
        SpriteRenderer MakeArrow(string name)
        {
            if (arrowSprite == null)
            {
                const int n = 16;
                var fill = new bool[n, n];
                for (int x = 1; x <= 8; x++) for (int y = 6; y <= 9; y++) fill[x, y] = true;
                for (int x = 8; x <= 14; x++) for (int y = 0; y < n; y++) if (Mathf.Abs(y - 7.5f) <= (14 - x) + .5f) fill[x, y] = true;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Tutorial Way Arrow" };
                var gold = new Color32(255, 214, 92, 255); var light = new Color32(255, 244, 190, 255); var dark = new Color32(46, 26, 10, 255); var none = new Color32(0, 0, 0, 0);
                for (int x = 0; x < n; x++)
                    for (int y = 0; y < n; y++)
                    {
                        bool edge = !fill[x, y] && (x > 0 && fill[x - 1, y] || x < n - 1 && fill[x + 1, y] || y > 0 && fill[x, y - 1] || y < n - 1 && fill[x, y + 1]);
                        tex.SetPixel(x, y, fill[x, y] ? (y >= 8 ? light : gold) : edge ? dark : none);
                    }
                tex.Apply();
                arrowSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 20);
            }
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(transform, false);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = arrowSprite;
            var body = player.GetComponentsInChildren<SpriteRenderer>().OrderByDescending(r => r.bounds.size.y).FirstOrDefault();
            if (body != null) { sr.sortingLayerID = body.sortingLayerID; sr.sharedMaterial = body.sharedMaterial; }
            sr.sortingOrder = 32000;
            sr.enabled = false;
            return sr;
        }

        public bool ElderCaughtUp { get; private set; }
        bool CatchUp()
        {
            if (guide == null || !guide.gameObject.activeSelf || busy || waypoint >= path.Count || path.Count == 0) return false;
            if (!Near(EscortTarget, 2.5f) || Near(guide.position, 3f)) return false;
            Vector2 p = player.transform.position, spot = p + new Vector2(1.2f, .4f);
            if (!Free(spot)) spot = p + new Vector2(-1.2f, .4f);
            if (!Free(spot)) spot = p + new Vector2(0, -1f);
            ShowGuideAt(spot);
            elderLast = guide.position;
            waypoint = path.Count;
            ElderCaughtUp = true;
            Toast("Ông lão đã tới chỗ cháu.");
            return true;
        }

        void OnDisable()
        {
            ChapterOne.Completed -= MilestoneDone; ChapterOneForest.Found -= StoryToast;
            if (ScenePortal.TutorialGate == (System.Func<ScenePortal.Destination, bool>)AllowDoor) ScenePortal.TutorialGate = null;
            if (HomeBed.SleepGate == (System.Func<bool>)AllowSleep) HomeBed.SleepGate = null;
            if (arrow != null) arrow.enabled = false;
            if (mark != null) mark.enabled = false;
            if (shotHidden != null) { foreach (var c in shotHidden) if (c) c.enabled = true; shotHidden = null; }
            if (player && (ownsMovementLock || talk != null)) player.SetGameplayBlocked(this, false);
            if (cinema) Destroy(cinema);
            if (overlay) overlay.SetActive(false);
            RestoreCanvases();
        }

        void RestoreCanvases()
        {
            if (hiddenCanvases == null) return;
            foreach (var canvas in hiddenCanvases) if (canvas) canvas.enabled = true;
            hiddenCanvases = null;
        }
    }
}
