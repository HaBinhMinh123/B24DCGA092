using System;
using System.Linq;
using TMPro;
using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.VFX;
using MineDemo.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class HudController : MonoBehaviour
    {
        [Tooltip("Old HUD objects this HUD replaces (vitals card, clock, map and settings buttons, minimap, hotbar).")]
        public GameObject[] retired = Array.Empty<GameObject>();
        public CharacterHud characterHUD;
        public BackpackUI backpack;
        public Button mapButton, settingsButton;
        [Tooltip("The old minimap image button (opens the large map) and clock button (time test window), driven from this HUD.")]
        public Button minimapButton, clockButton;
        public RawImage sourceMinimap;
        [Tooltip("Icon for the O shortcut (settings); the Codex set has no gear.")]
        public Sprite settingsIcon;
        [Tooltip("Indoor scenes (home, restaurant): the right cluster shows only the day and the clock, in the top right corner (laid out by WoodlandHUDSetup).")]
        public bool indoor;
        [Tooltip("Codex clock: the moon replaces the sun from 18:00 to 06:00 (Textures/AfternoonClock/Moon.png).")]
        public Sprite moonIcon;
        private MineDemo.VFX.AfternoonClockDisplay clockFx;
        public bool ClockWarning => clockFx != null && clockFx.IsWarning;
        public bool ClockNight => clockFx != null && clockFx.IsNight;
        private GameSession game;
        private HubTimeOfDay clock;
        private PlayerInputController input;
        private Image portrait, healthFill, energyFill, mapTexture;
        private Sprite hunterPortrait;
        private RawImage minimap;
        private Minimap liveMinimap;
        private int nextAtlasLook;
        public Minimap Live => liveMinimap;
        private Text day, healthValue, energyValue, hint, weekday, time;
        private Text[] rowValues = new Text[3];
        private LoadBar load;
        private Image[] shortcutSlots = new Image[4];
        private Sprite slotSprite, selectedSprite;
        private RectTransform rect, help;
        private CharacterStatsUI stats;
        public CharacterStatsUI Stats => stats;

        public string HandLabel { get; private set; }
        public string LoadLabel => hunting != null ? hunting.weightValue.text : load != null && load.valueLabel != null ? load.valueLabel.text : null;

        [Tooltip("Codex Visual_HuntingHUD (new icon set, health / energy meters): when set it replaces this Woodland visual, " +
                 "which stays in the scene invisible and click-through; this binder drives the new view instead.")]
        public HuntingHUDDisplay hunting;
        public HuntingHUDDisplay Hunting => hunting;
        private RectTransform huntingRect, banWell;
        private GameplayHelpUI helpUI;
        public Button HuntingButton(HuntingHUDDisplay.Action action) =>
            hunting != null ? hunting.bindings.FirstOrDefault(b => b.action == action && b.button != null)?.button : null;

        private TimeSkipUI timeSkip;
        public TimeSkipUI TimeSkip => timeSkip != null ? timeSkip : (TryGetComponent(out timeSkip) ? timeSkip : timeSkip = gameObject.AddComponent<TimeSkipUI>());

        private void AwakeHunting()
        {
            if (!TryGetComponent<CanvasGroup>(out var own)) own = gameObject.AddComponent<CanvasGroup>();
            own.alpha = 0; own.blocksRaycasts = false; own.interactable = false;
            huntingRect = (RectTransform)hunting.transform;
            clockFx = hunting.clock;
            if (clockFx != null) clockFx.source = null;
            banWell = hunting.weapon != null ? hunting.weapon.rectTransform : null;
            hunting.Requested += OnHuntingRequest;
            if (!hunting.TryGetComponent(out stats)) stats = hunting.gameObject.AddComponent<CharacterStatsUI>();
            foreach (var number in new[] { hunting.goldValue, hunting.xpValue, hunting.weightValue })
                if (number != null) { number.fontSize = 14; number.fontSizeMax = 14; }
            if (hunting.transform.Find("Vitals") is RectTransform vitals)
            {
                vitals.localScale = Vector3.one * VitalsScale;
                if (vitals.Find("Energy caption")?.GetComponent<TMP_Text>() is TMP_Text energyCaption) energyCaption.text = "THỂ LỰC";
                foreach (var key in new[] { "Health", "Energy" })
                {
                    var caption = vitals.Find(key + " caption") as RectTransform;
                    var value = (key == "Health" ? hunting.healthValue : hunting.energyValue);
                    if (value == null) continue;
                    value.textWrappingMode = TextWrappingModes.NoWrap; value.overflowMode = TextOverflowModes.Overflow;
                    const float wider = 24;
                    value.rectTransform.sizeDelta += new Vector2(wider, 0);
                    value.rectTransform.anchoredPosition -= new Vector2(wider * (1 - value.rectTransform.pivot.x), 0);
                    if (caption != null) caption.sizeDelta -= new Vector2(wider, 0);
                }
            }
            if (indoor) IndoorHuntingLayout();
            LayoutCorners();
            var font = transform.Find("Vitals/Day")?.GetComponent<Text>()?.font;
            var well = banWell != null ? banWell.parent as RectTransform : null;
            stats.Build(font, well != null ? well : banWell);
        }

        public const float VitalsScale = .8f;
        public const float PlateScale = .88f;
        public const float PlateRight = 6, PlateTop = 4;

        private RectTransform guideSlot;
        public RectTransform GuideSlot => guideSlot;
        public const float KeyLetterSize = 24;
        private void LayoutCorners()
        {
            var dock = hunting.transform.Find("Shortcuts") as RectTransform;
            var slotO = dock != null ? dock.Find("Shortcut O") as RectTransform : null;
            if (hunting.transform.Find("Vitals/Guide crest") is RectTransform crest && slotO != null)
            {
                const float cell = 60;
                guideSlot = Instantiate(slotO.gameObject, dock, false).GetComponent<RectTransform>();
                guideSlot.name = "Shortcut F1";
                guideSlot.anchoredPosition = slotO.anchoredPosition + new Vector2(cell, 0);
                var icon = guideSlot.Find("Icon")?.GetComponent<Image>();
                var compass = crest.Find("Guide icon")?.GetComponent<Image>();
                if (icon != null && compass != null) { icon.sprite = compass.sprite; icon.preserveAspect = true; }
                if (guideSlot.Find("Keycap/Binding")?.GetComponent<TMP_Text>() is TMP_Text f1) f1.text = "F1";
                if (hunting.notification != null && hunting.notification.transform is RectTransform marker)
                {
                    marker.SetParent(guideSlot, false);
                    marker.anchorMin = marker.anchorMax = marker.pivot = new Vector2(1, 1);
                    marker.anchoredPosition = new Vector2(6, 6);
                }
                if (!guideSlot.TryGetComponent<Button>(out var press)) press = guideSlot.gameObject.AddComponent<Button>();
                press.onClick.RemoveAllListeners();
                press.onClick.AddListener(() => OnHuntingRequest(HuntingHUDDisplay.Action.Guide));
                if (guideSlot.TryGetComponent<Image>(out var frame)) frame.raycastTarget = true;
                crest.gameObject.SetActive(false);
                foreach (var plank in new[] { "Dock", "Dock shadow" })
                    if (dock.Find(plank) is RectTransform p) p.sizeDelta += new Vector2(cell, 0);
                dock.sizeDelta += new Vector2(cell, 0);
            }
            if (dock != null)
                foreach (var key in dock.GetComponentsInChildren<TMP_Text>(true))
                    if (key.name == "Binding" && key.transform.parent is RectTransform cap) SharpKey(key, cap);
            if (!indoor && hunting.transform.Find("MapAndResources") is RectTransform plate)
            {
                float oldBottom = -plate.anchoredPosition.y + plate.sizeDelta.y * plate.localScale.y;
                plate.localScale = new Vector3(PlateScale, PlateScale, 1);
                plate.anchoredPosition = new Vector2(-PlateRight - plate.sizeDelta.x * PlateScale, -PlateTop);
                float newBottom = PlateTop + plate.sizeDelta.y * PlateScale;
                if (hunting.transform.Find("Reward feedback") is RectTransform reward)
                    reward.anchoredPosition = new Vector2(-PlateRight - 2, reward.anchoredPosition.y + (oldBottom - newBottom));
            }
        }

        private static void SharpKey(TMP_Text key, RectTransform cap)
        {
            PixelFontApplier.Keep(key);
            var strong = FeedbackUILibrary.Instance != null ? FeedbackUILibrary.Instance.pixelStrong : null;
            if (strong != null) key.font = strong;
            Vector2 center = cap.anchoredPosition + new Vector2((.5f - cap.pivot.x) * cap.sizeDelta.x, (.5f - cap.pivot.y) * cap.sizeDelta.y);
            cap.sizeDelta = new Vector2(Mathf.Max(cap.sizeDelta.x, key.text.Length > 1 ? 40 : 34), Mathf.Max(cap.sizeDelta.y, 30));
            cap.anchoredPosition = center - new Vector2((.5f - cap.pivot.x) * cap.sizeDelta.x, (.5f - cap.pivot.y) * cap.sizeDelta.y);
            var box = key.rectTransform;
            box.anchorMin = Vector2.zero; box.anchorMax = Vector2.one; box.offsetMin = box.offsetMax = Vector2.zero;
            key.enableAutoSizing = false; key.fontSize = KeyLetterSize;
            key.textWrappingMode = TextWrappingModes.NoWrap; key.overflowMode = TextOverflowModes.Overflow;
            key.alignment = TextAlignmentOptions.Center; key.characterSpacing = 0;
            key.margin = new Vector4(0, -KeyLetterSize * .2f, 0, KeyLetterSize * .2f);
            key.raycastTarget = false;
        }

        private bool journalPlaced;
        private int journalTries;
        public bool JournalPlaced => journalPlaced;
        private void PlaceJournal()
        {
            if (journalPlaced || characterHUD == null || ++journalTries < 2) return;
            var journal = characterHUD.transform.Find("Quest Journal") as RectTransform;
            var frame = hunting.transform.Find("Vitals/Hunter leather frame") as RectTransform;
            if (journal == null || frame == null || journal.parent is not RectTransform holder) { journalPlaced = true; return; }
            var c = new Vector3[4];
            frame.GetWorldCorners(c); float vitalsBottom = c[0].y;
            journal.GetWorldCorners(c); float journalTop = c[1].y;
            float gap = 8 * huntingRect.lossyScale.y;
            float worldUp = vitalsBottom - gap - journalTop;
            journalPlaced = true;
            if (worldUp <= 0) return;
            Vector2 local = holder.InverseTransformVector(new Vector3(0, worldUp, 0));
            var motion = journal.GetComponent<PanelMotion>();
            if (motion != null) motion.Offset(local); else journal.anchoredPosition += local;
        }

        private void IndoorHuntingLayout()
        {
            var minimap = hunting.transform.Find("MapAndResources/Minimap");
            if (minimap != null) minimap.gameObject.SetActive(false);
        }

        private void OnHuntingRequest(HuntingHUDDisplay.Action action)
        {
            bool free = input == null || !input.GameplayBlocked;
            switch (action)
            {
                case HuntingHUDDisplay.Action.PreviousWeapon: if (free) game?.Inventory.CycleHand(-1); break;
                case HuntingHUDDisplay.Action.NextWeapon: if (free) game?.Inventory.CycleHand(1); break;
                case HuntingHUDDisplay.Action.Backpack: Shortcut(0); break;
                case HuntingHUDDisplay.Action.Journal: Shortcut(1); break;
                case HuntingHUDDisplay.Action.Map: Shortcut(2); break;
                case HuntingHUDDisplay.Action.Settings: Shortcut(3); break;
                case HuntingHUDDisplay.Action.Guide: if (helpUI != null) helpUI.Toggle(); break;
                case HuntingHUDDisplay.Action.Character: break;
                case HuntingHUDDisplay.Action.Clock:
                    if (Keyboard.current != null && Keyboard.current.shiftKey.isPressed && clockButton != null) clockButton.onClick.Invoke();
                    else if (TimeSkip != null) TimeSkip.Open();
                    break;
            }
        }

        private static string Quiver(ResourceDefinition held)
        {
            if (held == null || held.Tool != HandTool.Bow) return "";
            int n = MineDemo.Hunting.HuntingBow.Arrows;
            return n > 0 ? $" · {n} tên" : " · <color=#FF7A5C>hết tên</color>";
        }

        private void DriveHunting(ResourceDefinition held, string wear, double hours, int dayNumber)
        {
            var c = game.Character; var bag = game.Inventory;
            hunting.SetVitals(c.Health, c.MaxHealth, c.Stamina, c.MaxStamina);
            var rest = PlayerStamina.Current;
            if (rest != null && rest.Exhausted) hunting.energyValue.text = "Kiệt sức · về nhà ngủ";
            else if (rest != null && Time.time - rest.RefusedAt < 1.5f) hunting.energyValue.text = "<color=#FF7A5C>Không đủ năng lượng!</color>";
            hunting.SetGold(game.CurrentCoins);
            var level = game.Level;
            if (level != null) hunting.SetExperience(level.Level, level.Xp, level.XpToNext, level.Level >= 99);
            hunting.SetLoad(bag.Weight, bag.MaxWeight);
            bool broken = held != null && game.Wear.IsBroken(held);
            hunting.SetWeapon(held != null ? held.Sprite : null, held != null ? held.DisplayName + wear : "Tay không", broken);
            hunting.SetClock(dayNumber, $"Ngày {dayNumber} · {Weekday(dayNumber)}", (float)(((hours % 24) + 24) % 24));
            if (liveMinimap == null && !indoor && Time.frameCount >= nextAtlasLook)
            {
                nextAtlasLook = Time.frameCount + 30;
                liveMinimap = Minimap.Attach(hunting.minimap, FindAnyObjectByType<WorldAtlasUI>());
            }
            if (liveMinimap != null) { if (hunting.minimapFallback != null) hunting.minimapFallback.SetActive(false); }
            else
            {
                var texture = sourceMinimap != null ? sourceMinimap.texture : null;
                if (hunting.minimap.texture != texture) hunting.SetMapTexture(texture, sourceMinimap != null ? sourceMinimap.uvRect : new Rect(0, 0, 1, 1));
                else if (texture != null) hunting.minimap.uvRect = sourceMinimap.uvRect;
            }
            hunting.SetNotification(characterHUD != null && characterHUD.GuideCompleted < 3);
            Tint(HuntingButton(HuntingHUDDisplay.Action.Backpack), backpack != null && backpack.IsOpen);
            Tint(HuntingButton(HuntingHUDDisplay.Action.Journal), characterHUD != null && characterHUD.JournalVisible);
        }

        private static void Tint(Button button, bool open)
        {
            if (button == null || button.targetGraphic == null) return;
            var color = open ? new Color(1f, .9f, .62f) : Color.white;
            if (button.targetGraphic.color != color) button.targetGraphic.color = color;
        }

        private void Awake()
        {
            rect = (RectTransform)transform;
            if (hunting != null) { AwakeHunting(); return; }
            Text T(string path) => transform.Find(path)?.GetComponent<Text>();
            Image I(string path) => transform.Find(path)?.GetComponent<Image>();
            portrait = I("Vitals/Portrait"); hunterPortrait = portrait != null ? portrait.sprite : null;
            day = T("Vitals/Day"); hint = T("Vitals/EquipmentHint");
            healthFill = I("Vitals/HealthFill"); energyFill = I("Vitals/EnergyFill"); healthValue = T("Vitals/HealthValue"); energyValue = T("Vitals/EnergyValue");
            for (int i = 0; i < 3; i++) rowValues[i] = T($"MapAndResources/ResourceRow{i}/Value");
            var journalIcon = transform.Find("Shortcuts/JournalSlot/Icon")?.GetComponent<Image>();
            var thirdIcon = I("MapAndResources/ResourceRow2/Icon"); if (thirdIcon != null && journalIcon != null) thirdIcon.sprite = journalIcon.sprite;
            minimap = transform.Find("MapAndResources/MapMask/MapTexture")?.GetComponent<RawImage>();
            weekday = T("MapAndResources/Weekday"); time = T("MapAndResources/Clock");
            var weather = I("MapAndResources/Weather");
            if (time != null)
            {
                if (!TryGetComponent(out clockFx)) clockFx = gameObject.AddComponent<MineDemo.VFX.AfternoonClockDisplay>();
                clockFx.writeTimeText = false; clockFx.timeLabel = time;
                clockFx.periodIcon = weather; clockFx.sunSprite = weather != null ? weather.sprite : null; clockFx.moonSprite = moonIcon != null ? moonIcon : clockFx.sunSprite;
                var dotGo = new GameObject("Danger Dot", typeof(RectTransform), typeof(Image));
                var dot = (RectTransform)dotGo.transform; var tr = time.rectTransform;
                dot.SetParent(tr.parent, false); dot.anchorMin = tr.anchorMin; dot.anchorMax = tr.anchorMax; dot.pivot = new Vector2(.5f, .5f);
                dot.anchoredPosition = tr.anchoredPosition + new Vector2(-tr.pivot.x * tr.sizeDelta.x - 2, (.5f - tr.pivot.y) * tr.sizeDelta.y);
                dot.sizeDelta = new Vector2(8, 8);
                var dotImage = dotGo.GetComponent<Image>(); dotImage.raycastTarget = false; dotImage.color = new Color32(224, 52, 40, 255);
                var round = I("Vitals/PortraitWell"); if (round != null) dotImage.sprite = round.sprite;
                clockFx.warningBadge = dotGo; dotGo.SetActive(false);
            }
            load = GetComponentInChildren<LoadBar>(true);
            string[] slots = { "BackpackSlot", "JournalSlot", "MapSlot", "CompanionSlot" };
            for (int i = 0; i < 4; i++) shortcutSlots[i] = I("Shortcuts/" + slots[i]);
            slotSprite = shortcutSlots[1] != null ? shortcutSlots[1].sprite : null; selectedSprite = shortcutSlots[0] != null ? shortcutSlots[0].sprite : null;
            if (settingsIcon != null) { var o = I("Shortcuts/CompanionSlot/Icon"); if (o != null) o.sprite = settingsIcon; }
            var group = GetComponent<CanvasGroup>(); if (group != null) { group.blocksRaycasts = true; group.interactable = true; }
            if (GetComponent<Canvas>() != null && GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
            for (int i = 0; i < 4; i++) { int index = i; Clickable(shortcutSlots[i], () => Shortcut(index)); }
            Clickable(I("MapAndResources/MapMask"), () => Shortcut(2));
            Clickable(I("MapAndResources/ClockBackground") ?? I("MapAndResources/DateStrip"), () => { if (clockButton != null) clockButton.onClick.Invoke(); });
            if (!TryGetComponent(out stats)) stats = gameObject.AddComponent<CharacterStatsUI>();
            stats.Build(day != null ? day.font : null, transform.Find("Vitals/PortraitWell") as RectTransform ?? (portrait != null ? portrait.rectTransform : null));
        }

        private static void Clickable(Image image, Action action)
        {
            if (image == null) return;
            image.raycastTarget = true;
            if (!image.TryGetComponent<Button>(out var button)) button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None; button.onClick.AddListener(() => action());
        }

        private void OnEnable()
        {
            game = GameSession.EnsureInstance();
            clock = FindAnyObjectByType<HubTimeOfDay>(FindObjectsInactive.Include);
            if (clockFx != null) clockFx.source = clock;
            input = FindAnyObjectByType<PlayerInputController>();
            if (characterHUD == null) characterHUD = FindAnyObjectByType<CharacterHud>(FindObjectsInactive.Include);
            if (backpack == null) backpack = FindAnyObjectByType<BackpackUI>(FindObjectsInactive.Include);
            helpUI = FindAnyObjectByType<GameplayHelpUI>(FindObjectsInactive.Include);
            help = helpUI?.ToggleButton?.transform as RectTransform;
        }

        private void OnDestroy() { if (hunting != null) hunting.Requested -= OnHuntingRequest; }

        private void Fit() { Fit(rect); if (huntingRect != null) Fit(huntingRect); }
        private static void Fit(RectTransform rect)
        {
            var parent = rect.parent as RectTransform; if (parent == null) return;
            var size = parent.rect.size; if (size.y <= 0) return;
            float k = size.y / 720f;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f);
            rect.localScale = new Vector3(k, k, 1); rect.anchoredPosition = Vector2.zero; rect.sizeDelta = size / k - size;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            bool free = input == null || !input.GameplayBlocked;
            if (keys != null && free)
            {
                if (keys.tKey.wasPressedThisFrame) Shortcut(1);
                if (keys.oKey.wasPressedThisFrame) Shortcut(3);
                if (keys.kKey.wasPressedThisFrame) TimeSkip.Open();
                if (hunting != null && hunting.motion != null)
                {
                    if (keys.qKey.wasPressedThisFrame) hunting.motion.PulseKey(false);
                    if (keys.eKey.wasPressedThisFrame) hunting.motion.PulseKey(true);
                }
            }
        }

        private RectTransform weaponBan;
        private float banPoppedAt = -10;
        public bool WeaponBanShown => weaponBan != null && weaponBan.gameObject.activeSelf;
        public int WeaponBanPops { get; private set; }
        private void UpdateWeaponBan(ResourceDefinition held)
        {
            bool banned = !MineDemo.Hunting.HuntExhaustion.Active;
            var wellImage = banWell != null ? banWell : portrait != null ? portrait.rectTransform : null;
            if (banned && weaponBan == null && wellImage != null)
            {
                var prefab = FeedbackUILibrary.Instance != null ? FeedbackUILibrary.Instance.prohibited : null;
                if (prefab == null) return;
                var well = wellImage;
                weaponBan = (RectTransform)Instantiate(prefab, well.parent, false).transform;
                weaponBan.name = "Weapon Prohibited";
                weaponBan.SetSiblingIndex(well.GetSiblingIndex() + 1);
                weaponBan.anchorMin = well.anchorMin; weaponBan.anchorMax = well.anchorMax; weaponBan.pivot = new Vector2(.5f, .5f);
                weaponBan.anchoredPosition = well.anchoredPosition + (new Vector2(.5f, .5f) - well.pivot) * well.rect.size;
                float side = Mathf.Min(well.rect.width, well.rect.height) >= 64 ? 64 : 32;
                weaponBan.sizeDelta = new Vector2(side, side);
                foreach (var g in weaponBan.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            }
            if (weaponBan == null) return;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            bool overUI = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (banned && mouse != null && !overUI && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) PopWeaponBan();
            float age = Time.unscaledTime - banPoppedAt;
            bool show = banned && (held != null || age < 1.2f);
            if (weaponBan.gameObject.activeSelf != show) weaponBan.gameObject.SetActive(show);
            if (show) weaponBan.localScale = Vector3.one * (1 + .35f * Mathf.Clamp01(1 - age / .3f));
        }
        public void PopWeaponBan() { banPoppedAt = Time.unscaledTime; WeaponBanPops++; }

        private void LateUpdate()
        {
            if (game == null) return;
            Fit();
            foreach (var old in retired) Retire(old);
            if (hunting != null)
            {
                if (help != null) Retire(help.gameObject);
                PlaceJournal();
                var inHand = game.Inventory.HeldItem?.Resource;
                UpdateWeaponBan(inHand);
                string wornBy = WeaponWear.Wears(inHand) ? (game.Wear.IsBroken(inHand) ? " <color=#FF7A5C>(HỎNG)</color>" : $" {game.Wear.Current(inHand)}/{game.Wear.Max(inHand)}") : "";
                wornBy += Quiver(inHand);
                HandLabel = inHand != null ? inHand.DisplayName + wornBy : "Tay không";
                double h = Hours();
                DriveHunting(inHand, wornBy, h, (int)Math.Floor(h / 24) + 1);
                return;
            }
            KeepHelpBelowLoad();
            var c = game.Character; var bag = game.Inventory;
            var held = bag.HeldItem?.Resource;
            if (portrait != null)
            {
                portrait.sprite = held != null && held.Sprite != null ? held.Sprite : hunterPortrait; portrait.preserveAspect = true;
                portrait.color = held != null ? Color.white : new Color(1, 1, 1, 0);
            }
            UpdateWeaponBan(held);
            string wear = WeaponWear.Wears(held) ? (game.Wear.IsBroken(held) ? " <color=#FF7A5C>(HỎNG)</color>" : $" {game.Wear.Current(held)}/{game.Wear.Max(held)}") : "";
            wear += Quiver(held);
            HandLabel = held != null ? held.DisplayName + wear : "Tay không";
            if (hint != null) hint.text = $"Q / E  {HandLabel}      F  Tương tác";
            Fill(healthFill, healthValue, c.Health, c.MaxHealth);
            Fill(energyFill, energyValue, c.Stamina, c.MaxStamina);
            var rest = PlayerStamina.Current;
            if (energyValue != null && rest != null && rest.Exhausted) energyValue.text = "Kiệt sức · về nhà ngủ";
            else if (energyValue != null && rest != null && Time.time - rest.RefusedAt < 1.5f) energyValue.text = "<color=#FF7A5C>Không đủ năng lượng!</color>";
            double hours = Hours();
            int dayNumber = (int)Math.Floor(hours / 24) + 1, minutes = (int)(((hours % 24) + 24) % 24 * 60);
            if (day != null) day.text = "NGÀY " + dayNumber;
            if (weekday != null) weekday.text = indoor ? $"Ngày {dayNumber} · {Weekday(dayNumber)}" : Weekday(dayNumber);
            if (time != null) time.text = $"{minutes / 60:00}:{minutes % 60:00}";
            if (rowValues[0] != null) rowValues[0].text = game.CurrentCoins.ToString("N0");
            if (rowValues[1] != null) rowValues[1].text = $"{bag.UsedSlots}/{bag.Capacity}";
            if (rowValues[2] != null) rowValues[2].text = characterHUD != null ? $"{characterHUD.GuideCompleted}/3" : "-";
            if (load != null) load.SetLoad(bag.Weight, bag.MaxWeight);
            if (minimap != null)
            {
                var texture = sourceMinimap != null ? sourceMinimap.texture : null;
                minimap.enabled = texture != null;
                if (texture != null) { minimap.texture = texture; minimap.uvRect = sourceMinimap.uvRect; }
            }
            bool[] open = { backpack != null && backpack.IsOpen, characterHUD != null && characterHUD.JournalVisible, false, false };
            for (int i = 0; i < 4; i++) if (shortcutSlots[i] != null) shortcutSlots[i].sprite = open[i] ? selectedSprite : slotSprite;
        }

        private void KeepHelpBelowLoad()
        {
            if (help == null || load == null || !help.gameObject.activeInHierarchy || !load.gameObject.activeInHierarchy) return;
            var corners = new Vector3[4];
            ((RectTransform)load.transform).GetWorldCorners(corners); float bottom = corners[0].y - 8 * rect.lossyScale.y;
            help.GetWorldCorners(corners); float top = corners[1].y;
            if (top > bottom + .01f) help.position += Vector3.up * (bottom - top);
        }

        private static void Fill(Image fill, Text value, float current, float max)
        {
            if (fill != null) fill.fillAmount = max > 0 ? Mathf.Clamp01(current / max) : 0;
            if (value != null) value.text = $"{current:0} / {max:0}";
        }

        private double Hours()
        {
            float start = clock != null ? clock.StartingHour : 8, length = clock != null ? clock.DayDurationSeconds : 600;
            return start + game.HubElapsedSeconds / Math.Max(30, length) * 24;
        }

        public static string Weekday(int day) => new[] { "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy", "Chủ Nhật" }[(day - 1) % 7];

        private WorldAtlasUI atlas; private bool atlasSearched;
        public WorldAtlasUI Atlas { get { if (!atlasSearched) { atlasSearched = true; atlas = FindAnyObjectByType<WorldAtlasUI>(FindObjectsInactive.Include); } return atlas; } }

        public void Shortcut(int index)
        {
            if (index == 0 && backpack != null) backpack.SetOpen(!backpack.IsOpen);
            else if (index == 1 && characterHUD != null) { if (characterHUD.JournalVisible) characterHUD.HideJournal(); else characterHUD.ShowJournal(); }
            else if (index == 2 && Atlas != null) Atlas.Toggle();
            else if (index == 2) { if (minimapButton != null) minimapButton.onClick.Invoke(); else if (mapButton != null) mapButton.onClick.Invoke(); }
            else if (index == 3 && settingsButton != null) settingsButton.onClick.Invoke();
        }

        private static void Retire(GameObject old)
        {
            if (old == null) return;
            if (!old.TryGetComponent<CanvasGroup>(out var group)) group = old.AddComponent<CanvasGroup>();
            if (group.alpha != 0) group.alpha = 0;
            group.interactable = false; group.blocksRaycasts = false;
        }
    }
}
