using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.UI;
using MineDemo.World;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class TradeRuntimeChecks : MonoBehaviour
{
    readonly List<string> report = new List<string>();
    int failed;
    string output;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Environment.GetCommandLineArgs().Contains("--trade-check")) return;
        var g = new GameObject("Trade Runtime Checks"); DontDestroyOnLoad(g); g.AddComponent<TradeRuntimeChecks>();
    }

    void Check(bool success, string label) { report.Add((success ? "PASS: " : "FAIL: ") + label); Debug.Log(report[report.Count - 1]); if (!success) failed++; }
    void Capture(string file)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(output, file));
        foreach (var s in MineDemo.UI.PixelFontApplier.Spilling) report.Add("INFO spill @" + file + ": " + s);
    }

    static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
    static bool PointerClick(UnityEngine.UI.Selectable button, out string top)
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        top = es == null ? "no EventSystem" : "nothing";
        if (es == null || button == null) return false;
        var rt = (RectTransform)button.transform; var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        var data = new UnityEngine.EventSystems.PointerEventData(es) { position = p, button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
        var hits = new List<UnityEngine.EventSystems.RaycastResult>(); es.RaycastAll(data, hits);
        if (hits.Count == 0) return false;
        top = PathOf(hits[0].gameObject.transform);
        var handler = UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(hits[0].gameObject);
        if (handler == null) return false;
        UnityEngine.EventSystems.ExecuteEvents.Execute(handler, data, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        return handler == button.gameObject;
    }
    IEnumerator Start()
    {
        output = Environment.GetCommandLineArgs().First(a => a.StartsWith("--village-output=")).Substring(17);
        Directory.CreateDirectory(output);
        Application.runInBackground = true;
        {
            var g = GameSession.EnsureInstance(); g.TutorialStep = GameSession.IslandLesson.Complete; g.LevelLessonDone = true; g.MerchantGreeted = true;
        }
        yield return SceneManager.LoadSceneAsync("HubScene"); yield return new WaitForSeconds(.8f);
        var game = GameSession.Instance;
        var clock = FindAnyObjectByType<HubTimeOfDay>();
        var merchant = FindAnyObjectByType<TravelingMerchant>();
        var forge = FindAnyObjectByType<BlacksmithCounter>();
        var trade = FindAnyObjectByType<TradeUI>();
        var move = FindAnyObjectByType<PlayerMovement>(); var input = move.GetComponent<PlayerInputController>(); input.enabled = false;
        var vendor = GameObject.Find("Village Hub/NPCs").transform.Find("Market Vendor").gameObject;
        Check(merchant != null && forge != null && trade != null && clock != null, "Hub has the travelling merchant stall, the blacksmith counter and the trade UI");
        {
            yield return new WaitForSecondsRealtime(.7f);
            var lib = FeedbackUILibrary.Instance;
            var tmp = FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Where(x => x.isActiveAndEnabled).ToArray();
            var legacy = FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None).Where(x => x.isActiveAndEnabled).ToArray();
            var other = tmp.Where(x => x.font != lib.pixelRegular && x.font != lib.pixelStrong).Select(x => x.name).ToArray();
            Check(lib.pixelRegular != null && tmp.Length > 10 && other.Length == 0, $"Every text in the village uses the Hunter Pixel fonts ({tmp.Length} TMP, {legacy.Length} legacy; others: {string.Join(", ", other.Take(6))})");
            Capture("PixelFontVillage.png");
        }

        clock.SetTestTime(1, 10); yield return null;
        Check(!merchant.IsHere && !vendor.activeSelf && merchant.InteractionPrompt.Contains("ngày 3"), "Day 1: no merchant; the stall says he comes on day 3 (" + merchant.InteractionPrompt + ")");
        var days = Enumerable.Range(1, 12).Where(merchant.IsMerchantDay).ToArray();
        Check(days.SequenceEqual(new[] { 3, 6, 9, 12 }), "Merchant days from 1 to 12: " + string.Join(", ", days));
        clock.SetTestTime(3, 10); yield return null; yield return null;
        Check(merchant.IsHere && vendor.activeSelf && merchant.InteractionPrompt == "[F] Xem hàng của lái buôn", "Day 3: the merchant is at the stall");
        clock.SetTestTime(4, 10); yield return null; yield return null;
        Check(!merchant.IsHere && !vendor.activeSelf, "Day 4: he has left again");
        clock.SetTestTime(6, 9); yield return null; yield return null;
        Check(merchant.IsHere && vendor.activeSelf, "Day 6: he is back");

        var lowLevel = game.Configuration.Resources.Where(merchant.CanSell).Select(r => r.Id).ToArray();
        Check(lowLevel.Contains("hunter_tunic") && lowLevel.Contains("rabbit_fur_vest") && !lowLevel.Contains("wind_ring") && !lowLevel.Contains("leather_vest") && !lowLevel.Contains("wolf_hide_vest"),
            "Level 1 on day 6: the merchant offers the first set only (" + string.Join(", ", lowLevel) + ")");
        game.Level.Restore(5, 0, 0, null);
        int expectedOffers = game.Configuration.Resources.Count(merchant.CanSell);
        merchant.Interact(move.gameObject); yield return null;
        Check(trade.ShopOpen && input.GameplayBlocked && trade.Offers.Count == expectedOffers && trade.Offers.Any(o => o.item?.Id == "leather_vest") && trade.Offers.All(o => o.item != null && o.item.IsWearable && o.item.BuyPrice > 0),
            $"[F] opens the merchant's goods at level 5: {expectedOffers} clothes / jewellery items with prices (open {trade.ShopOpen}, {trade.Offers.Count}: {string.Join(", ", trade.Offers.Select(o => o.item == null ? "null" : o.item.Id + "/" + o.item.Wear + "/" + o.item.BuyPrice))})");
        Capture("MerchantShop.png");
        {
            yield return new WaitForSecondsRealtime(.5f);
            var view = trade.CodexView;
            Check(view != null && !view.selling && view.items.Length == trade.Offers.Count && view.itemButtons.Count(b => b.gameObject.activeSelf) == trade.Offers.Count,
                "The merchant opens Codex's woodland buy shop with one card per offer (" + (view != null ? view.items.Length + " alpha " + view.GetComponent<CanvasGroup>()?.alpha + " pos " + ((RectTransform)view.transform).anchoredPosition + " scale " + view.transform.lossyScale + " canvas " + view.GetComponentInParent<Canvas>()?.name + "/" + view.GetComponentInParent<Canvas>()?.enabled + " root " + view.transform.root.name : "0") + ")");
            Capture("MerchantShopWoodland.png"); yield return null; yield return null;
            var sellable = game.Configuration.Resources.FirstOrDefault(r => r.SellingPrice > 0 && !r.IsTool && !r.IsWearable);
            if (sellable != null)
            {
                game.Inventory.Add(sellable, 3); int coinsBeforeSale = game.CurrentCoins;
                view.sellTab.onClick.Invoke(); yield return new WaitForSecondsRealtime(.4f);
                var sellView = trade.CodexView;
                Check(sellView != null && sellView.selling && sellView.items.Any(i => i.name == sellable.DisplayName), "The sell tab lists the backpack's sellable items (" + sellable.DisplayName + ")");
                Capture("MerchantSellWoodland.png"); yield return null; yield return null;
                Check(trade.Sell(sellable, 2) && game.CurrentCoins == coinsBeforeSale + 2 * sellable.SellingPrice && game.Inventory.GetQuantity(sellable.Id) == 1,
                    "Selling 2 " + sellable.DisplayName + " pays " + 2 * sellable.SellingPrice + " coins and leaves 1 in the bag");
                {
                    int idx = Array.FindIndex(sellView.items, i => i.name == sellable.DisplayName); int c0 = game.CurrentCoins;
                    bool a = PointerClick(sellView.itemButtons[idx], out string top1); yield return null; yield return null;
                    bool b = PointerClick(sellView.confirm, out string top2); yield return new WaitForSecondsRealtime(.3f);
                    Check(a && b && game.CurrentCoins > c0, $"A real mouse click sells: card hit '{top1}', confirm hit '{top2}' (coins {c0} → {game.CurrentCoins})");
                }
                game.Inventory.TryRemove(sellable, 1);
                sellView.buyTab.onClick.Invoke(); yield return new WaitForSecondsRealtime(.4f);
                Check(trade.CodexView != null && !trade.CodexView.selling, "The buy tab switches back to the goods");
            }
        }
        var tunic = trade.Offers.First(o => o.item.Id == "hunter_tunic").item; var ring = trade.Offers.First(o => o.item.Id == "wind_ring").item;
        int coins = game.CurrentCoins; float weight = game.Inventory.MaxWeight;
        Check(trade.Buy(tunic) && game.CurrentCoins == coins - tunic.BuyPrice, $"Buying {tunic.DisplayName} costs {tunic.BuyPrice} coins");
        bool worn = Enumerable.Range(0, CarriedInventory.EquipmentSlotCount).Any(i => game.Inventory.GetEquipmentSlot(i)?.Resource == tunic);
        Check(worn && Mathf.Approximately(GearStats.DamageReduction(game.Inventory), .1f) && game.Inventory.MaxWeight > weight, "The tunic is put on at once: −10 % damage and a higher carry limit");
        Check(!trade.Buy(tunic) && trade.LastMessage.Contains("đã có"), "The same piece cannot be bought twice");
        if (game.CurrentCoins >= ring.BuyPrice) game.SpendCoins(game.CurrentCoins);
        Check(!trade.Buy(ring) && trade.LastMessage.Contains("Không đủ vàng"), "Without enough coins nothing is bought");
        game.CreditCoins(500);
        Check(trade.Buy(ring), "With coins the wind ring is bought");
        yield return null; yield return null;
        Check(Mathf.Abs(move.SpeedMultiplier - 1.1f) < .01f, "The wind ring makes the Player 10 % faster (x" + move.SpeedMultiplier.ToString("0.00") + ")");
        var vest = trade.Offers.First(o => o.item.Id == "leather_vest").item;
        trade.Buy(vest);
        Check(Enumerable.Range(0, CarriedInventory.EquipmentSlotCount).Count(i => game.Inventory.GetEquipmentSlot(i)?.Resource?.Wear == WearSlot.Clothes) == 1 && game.Inventory.GetQuantity(vest.Id) == 1,
            "Only one set of clothes is worn: the second one goes to the bag");
        trade.CloseAll(); yield return null;
        Check(!trade.ShopOpen && !input.GameplayBlocked, "Closing the shop unblocks the Player");

        forge.Interact(move.gameObject); yield return null;
        Check(trade.ChoiceOpen && input.GameplayBlocked, "Talking to the blacksmith asks: upgrade & repair, or buy weapons");
        Capture("BlacksmithChoice.png");
        Check(trade.SmithChoiceOpen && trade.SmithView.choiceDetails[0].text.Contains("balo") && !trade.SmithView.choices[1].gameObject.activeSelf && trade.SmithView.choiceLabels[2].text.Contains("Mua"),
              "The blacksmith offers two services: weapons and backpack workshop, buy weapons");
        yield return new WaitForSecondsRealtime(.6f); Capture("BlacksmithChoiceCodex.png");
        {
            var rows = trade.SmithView.choices.Select(b => { var c = new Vector3[4]; ((RectTransform)b.transform).GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }).ToArray();
            Check(!rows[0].Overlaps(rows[2]) && rows[0].yMin - rows[2].yMax < 20, $"The two blacksmith rows sit one right under the other, no gap ({rows[0].yMin - rows[2].yMax:0} px)");
        }
        trade.SmithView.RequestChoice(2);
        for (float w = 0; w < 2 && !trade.ShopOpen; w += Time.unscaledDeltaTime) yield return null;
        Check(trade.ShopOpen && !trade.SmithChoiceOpen, "Mua vũ khí closes the window, then opens the weapon shop");
        trade.CloseAll(); yield return null;
        {
            forge.Interact(move.gameObject); yield return new WaitForSecondsRealtime(.7f);
            bool hit = PointerClick(trade.SmithView.choices[2], out string topSmith);
            for (float w = 0; w < 2 && !trade.ShopOpen; w += Time.unscaledDeltaTime) yield return null;
            Check(hit && trade.ShopOpen, $"A real mouse click on Mua vũ khí reaches the button ('{topSmith}') and opens the weapon shop");
            trade.CloseAll(); yield return null;
        }
        forge.Interact(move.gameObject); yield return null;
        trade.CloseAll(); forge.OpenWeaponShop(); yield return null;
        var bow = game.Configuration.FindResource("hunting_bow"); var knife = game.Configuration.FindResource("hunting_knife");
        Check(trade.ShopOpen && trade.Offers.Count(o => o.item != null && o.item.IsTool) == 3 && trade.Offers.Count(o => o.item == null) == 2,
            "The weapon shop sells bow, knife and sword; spear and great blade are coming soon");
        Check(!trade.Buy(knife) && trade.LastMessage.Contains("đã có"), "A weapon already in the bag is not sold again");
        Capture("WeaponShop.png");
        {
            var arrow = game.Configuration.FindResource("hunting_arrow");
            if (game.CurrentCoins < 40) game.CreditCoins(40);
            int coins0 = game.CurrentCoins, have = game.Inventory.GetQuantity("hunting_arrow");
            Check(arrow != null && trade.Offers.Any(o => o.item == arrow) && trade.Buy(arrow) && trade.Buy(arrow) && trade.Buy(arrow) &&
                  game.Inventory.GetQuantity("hunting_arrow") == have + 3 && game.CurrentCoins == coins0 - 30,
                  $"The weapon shop sells arrows at 10 gold each (3 bought: {game.Inventory.GetQuantity("hunting_arrow") - have}, {coins0 - game.CurrentCoins} gold)");
        }
        trade.CloseAll(); yield return null;

        Check(bow.MaxDurability > 0 && game.Wear.Current(bow) == bow.MaxDurability, $"The bow has {bow.MaxDurability} durability");
        game.Wear.SetCurrent(bow, 1);
        Check(game.Wear.Use(bow) && game.Wear.IsBroken(bow) && !game.Wear.Use(bow), "The last point breaks the bow; a broken bow cannot be used");
        game.Inventory.SelectHand(game.Inventory.SlotOf(HandTool.Bow)); yield return null;
        var hud = FindAnyObjectByType<CharacterHud>();
        var woodland = FindAnyObjectByType<HudController>();
        Check(woodland != null && woodland.HandLabel.Contains("Cung săn") && woodland.HandLabel.Contains("HỎNG"), "The HUD flags the broken bow in the hand (" + woodland?.HandLabel + ")");
        forge.OpenWeaponWorkshop(); yield return new WaitForSecondsRealtime(.6f);
        var shop = trade.WorkshopView;
        Check(trade.WorkshopOpen && shop != null && shop.SelectedWeaponId == bow.Id && input.GameplayBlocked && shop.Current.durability == 0,
              "Nâng cấp & sửa vũ khí opens Codex's weapon workshop on the broken bow (" + shop?.SelectedWeaponId + ")");
        Capture("WorkshopRepair.png"); yield return null;
        game.CreditCoins(200); trade.RefreshWorkshop(); yield return null;
        coins = game.CurrentCoins; int cost = game.Wear.RepairCost(bow);
        shop.RequestOperation(MineDemo.VFX.WeaponWorkshopDisplay.Operation.Repair); yield return null;
        Check(cost > 0 && !shop.IsPending && game.CurrentCoins == coins - cost && game.Wear.Current(bow) == game.Wear.Max(bow) && shop.Current.durability == game.Wear.Max(bow),
              $"Sửa in the workshop costs {cost} coins and restores the bow (coins {coins} → {game.CurrentCoins}, {game.Wear.Current(bow)}/{game.Wear.Max(bow)}, card {shop.Current.durability}, pending {shop.IsPending}, {trade.LastMessage})");
        game.CreditCoins(1000); trade.RefreshWorkshop(); yield return null;
        var pelt = game.Configuration.FindResource("rabbit_pelt");
        int pelts = game.Upgrades.Owned("rabbit_pelt"); if (pelts > 0) game.Storage.TryRemove("rabbit_pelt", Mathf.Min(pelts, game.Storage.GetQuantity("rabbit_pelt")), false);
        trade.RefreshWorkshop(); coins = game.CurrentCoins; int ops = trade.WorkshopOperations;
        shop.RequestOperation(MineDemo.VFX.WeaponWorkshopDisplay.Operation.Upgrade); yield return null;
        var need = shop.Current.upgradeMaterials;
        Check(game.Upgrades.GetLevel(UpgradeKind.Bow) == 1 && game.CurrentCoins == coins && trade.WorkshopOperations == ops && need.Length == 1 && need[0].id == "rabbit_pelt" && need[0].required == 3,
              "Without 3 rabbit pelts the bow upgrade is refused and nothing is spent (" + string.Join(", ", need.Select(m => m.name + " " + m.owned + "/" + m.required)) + ")");
        Capture("WorkshopMissingPelts.png");
        game.Inventory.Add(pelt, 3); trade.RefreshWorkshop(); yield return null;
        int upCost = game.Upgrades.GetDefinition(UpgradeKind.Bow).CostToLevel(2).Coins; coins = game.CurrentCoins;
        shop.RequestOperation(MineDemo.VFX.WeaponWorkshopDisplay.Operation.Upgrade); yield return null;
        Check(game.Upgrades.GetLevel(UpgradeKind.Bow) == 2 && game.Upgrades.DamageMultiplier(UpgradeKind.Bow) > 1.05f && game.CurrentCoins == coins - upCost &&
              game.Upgrades.Owned("rabbit_pelt") == 0 && shop.Current.tier == 2,
              $"Nâng cấp takes {upCost} coins and the 3 rabbit pelts once: the bow is Lv2 (x{game.Upgrades.DamageMultiplier(UpgradeKind.Bow):0.00} damage)");
        yield return new WaitForSecondsRealtime(.4f); Capture("WorkshopBow.png");
        {
            Check(shop.SelectWeapon(TradeUI.BackpackId) && shop.Current.currentStat.StartsWith("Sức chứa") && shop.durabilityText.text.Contains("KHÔNG CÓ ĐỘ BỀN"),
                  "The backpack sits in the workshop tray: its capacity, and no durability (" + shop.Current?.currentStat + ")");
            var def = game.Upgrades.GetDefinition(UpgradeKind.Backpack); int lv = game.Upgrades.GetLevel(UpgradeKind.Backpack);
            var bagCost = def.CostToLevel(lv + 1);
            foreach (var e in bagCost.Resources) game.Inventory.Add(e.Resource, Mathf.Max(0, e.Quantity - game.Upgrades.Owned(e.Resource.Id)));
            game.CreditCoins(bagCost.Coins); trade.RefreshWorkshop(); yield return null;
            int slotsBefore = game.Inventory.Capacity;
            shop.RequestOperation(MineDemo.VFX.WeaponWorkshopDisplay.Operation.Upgrade); yield return null;
            Check(game.Upgrades.GetLevel(UpgradeKind.Backpack) == lv + 1 && game.Inventory.Capacity > slotsBefore && shop.SelectedWeaponId == TradeUI.BackpackId,
                  $"Nâng cấp on the backpack raises it to Lv{lv + 1}: {slotsBefore} → {game.Inventory.Capacity} slots");
            yield return new WaitForSecondsRealtime(.4f); Capture("WorkshopBackpack.png");
        }
        shop.close.onClick.Invoke(); yield return new WaitForSecondsRealtime(.6f);
        Check(!trade.WorkshopOpen && !input.GameplayBlocked, "Closing the workshop unblocks the Player");
        var backpack = FindAnyObjectByType<BackpackUI>(); var slots = FindAnyObjectByType<SlotInventoryUI>(FindObjectsInactive.Include);
        var berry = game.Configuration.FindResource("wild_strawberry");
        game.Inventory.Add(berry, 3); int berrySlot = Enumerable.Range(0, game.Inventory.Capacity).First(i => game.Inventory.GetSlot(i)?.Resource == berry);
        backpack.SetOpen(true); yield return new WaitForSecondsRealtime(.4f);
        {
            var win = slots.CodexWindow; var c = new Vector3[4]; if (win != null) win.GetWorldCorners(c);
            Check(win != null && win.localScale.x > 1.05f && c[0].x >= 0 && c[0].y >= 0 && c[2].x <= Screen.width && c[2].y <= Screen.height,
                  $"The backpack window is bigger and stays on screen (scale {(win != null ? win.localScale.x : 0):0.00}, {c[0]}..{c[2]})");
        }
        {
            var cellRt = slots.GetComponentsInChildren<InventorySlotView>(true).First(v => v.area == InventorySlotArea.Bag && v.index == berrySlot).transform as RectTransform;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(null, cellRt.position);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState { position = at });
            yield return null; yield return null;
        }
        slots.SelectBagSlot(berrySlot); yield return null;
        Check(slots.InfoVisible, "Clicking a bag item shows its info with the drop buttons");
        {
            var panel = slots.GetComponentInParent<Canvas>().rootCanvas.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "Item Info");
            var c = new Vector3[4]; panel.GetWorldCorners(c);
            var mouse = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
            float dx = Mathf.Min(Mathf.Abs(c[0].x - mouse.x), Mathf.Abs(c[2].x - mouse.x)), dy = Mathf.Min(Mathf.Abs(c[0].y - mouse.y), Mathf.Abs(c[2].y - mouse.y));
            Check(dx < 40 && dy < 40 && c[0].x >= 0 && c[0].y >= 0 && c[2].x <= Screen.width && c[2].y <= Screen.height,
                  $"The item details open right at the mouse pointer ({mouse} vs panel {c[0]}..{c[2]})");
        }
        yield return new WaitForSecondsRealtime(.6f);
        Capture("BackpackInfo.png"); yield return new WaitForSecondsRealtime(.1f);
        int pickupsBefore = FindObjectsByType<ResourcePickup>(FindObjectsSortMode.None).Length;
        Check(slots.DropToGround(berrySlot, 1) && game.Inventory.GetQuantity(berry.Id) == 2 && FindObjectsByType<ResourcePickup>(FindObjectsSortMode.None).Length == pickupsBefore + 1,
            "VỨT 1 drops one strawberry on the ground as a pickup");
        backpack.SetOpen(false); yield return new WaitForSecondsRealtime(.4f);
        Check(!slots.InfoVisible, "Closing the backpack hides the item info");
        {
            var settings = FindAnyObjectByType<GameplaySettingsMenu>();
            if (settings != null)
            {
                settings.Open(); yield return new WaitForSecondsRealtime(.6f);
                var display = settings.Panel != null ? settings.Panel.GetComponentInChildren<MineDemo.VFX.SettingsDisplay>(true) : null;
                var win = display != null ? (RectTransform)display.transform : null; var c = new Vector3[4]; if (win != null) win.GetWorldCorners(c);
                Check(settings.IsOpen && win != null && c[2].x - c[0].x > Screen.width * .5f && c[0].x >= 0 && c[0].y >= 0 && c[2].x <= Screen.width && c[2].y <= Screen.height,
                      $"The settings window is bigger and stays on screen ({c[2].x - c[0].x:0} px wide of {Screen.width})");
                Capture("SettingsBig.png");
                report.Add($"INFO settings scale {GameplaySettingsMenu.SettingsScale:0.00}, fit {GameplaySettingsMenu.SettingsFit:0.00}");
                var oldSession = GameSession.Instance; int oldCoins = oldSession.CurrentCoins;
                var menuRt = settings.MainMenuButton != null ? (RectTransform)settings.MainMenuButton.transform : null;
                var closeRt = settings.Panel.GetComponentInChildren<MineDemo.VFX.SettingsDisplay>(true).close.transform as RectTransform;
                string topMenu = ""; bool first = menuRt != null && PointerClick(settings.MainMenuButton, out topMenu); yield return new WaitForSecondsRealtime(.6f);
                var ask = ConfirmWindow.Current;
                Check(first && ask != null && ask.Title == "VỀ MENU CHÍNH" && menuRt.sizeDelta == closeRt.sizeDelta && SceneManager.GetActiveScene().name == "HubScene" && settings.IsOpen,
                      $"Menu chính (as big as Đóng) opens Codex's confirm window ('{topMenu}')");
                Capture("SettingsMainMenuConfirm.png");
                bool stay = ask != null && PointerClick(ask.Cancel, out _); yield return new WaitForSecondsRealtime(.6f);
                Check(stay && !ConfirmWindow.IsOpen && settings.IsOpen && SceneManager.GetActiveScene().name == "HubScene", "Ở lại closes the question and keeps playing");
                PointerClick(settings.MainMenuButton, out _); yield return new WaitForSecondsRealtime(.6f);
                PointerClick(ConfirmWindow.Current.Confirm, out _);
                for (float w = 0; w < 12 && (SceneManager.GetActiveScene().name != "MainMenuScene" || MineDemo.World.SceneTransition.IsLoading); w += Time.unscaledDeltaTime) yield return null;
                yield return new WaitForSecondsRealtime(1f);
                var fresh = GameSession.EnsureInstance();
                Check(SceneManager.GetActiveScene().name == "MainMenuScene" && fresh != oldSession && Time.timeScale == 1 && fresh.TutorialStep == GameSession.IslandLesson.None,
                      $"Về menu chính goes back to the main menu with this game dropped ({oldCoins} coins before, a fresh session now)");
                Capture("BackToMainMenu.png");
            }
        }
        File.WriteAllLines(Path.Combine(output, "Trade.txt"), report);
        Application.Quit(failed == 0 ? 0 : 1);
    }
}
