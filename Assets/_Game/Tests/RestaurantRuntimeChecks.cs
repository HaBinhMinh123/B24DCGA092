using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using MineDemo.Interaction;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.Restaurant;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class RestaurantRuntimeChecks : MonoBehaviour
{
    readonly List<string> report = new List<string>();
    int failed;
    string output;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Environment.GetCommandLineArgs().Contains("--restaurant-check")) return;
        var g = new GameObject("Restaurant Runtime Checks"); DontDestroyOnLoad(g); g.AddComponent<RestaurantRuntimeChecks>();
    }

    void Check(bool success, string label) { report.Add((success ? "PASS: " : "FAIL: ") + label); Debug.Log(report[report.Count - 1]); if (!success) failed++; }
    void Capture(string file)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(output, file));
        foreach (var s in MineDemo.UI.PixelFontApplier.Spilling) report.Add("INFO spill @" + file + ": " + s);
    }

    IEnumerator Start()
    {
        output = Environment.GetCommandLineArgs().First(a => a.StartsWith("--village-output=")).Substring(17);
        Directory.CreateDirectory(output);
        Application.runInBackground = true;
        yield return SceneManager.LoadSceneAsync("RestaurantScene"); yield return new WaitForSeconds(1f);
        var game = GameSession.Instance;
        var service = FindAnyObjectByType<RestaurantService>(); var hud = FindAnyObjectByType<RestaurantHUD>(); var pass = FindAnyObjectByType<PassCounter>();
        var move = FindAnyObjectByType<PlayerMovement>(); var body = move.GetComponent<Rigidbody2D>(); var input = move.GetComponent<PlayerInputController>(); input.enabled = false;
        var interaction = move.GetComponent<PlayerInteraction>();
        Check(SceneManager.GetActiveScene().name == "RestaurantScene" && service != null && hud != null && pass != null, "RestaurantScene has the service, HUD and pass counter");
        Check(MineDemo.Audio.GameAudio.Ambience == "Ambience/Restaurant" && MineDemo.Audio.GameAudio.AmbiencePlaying && MineDemo.Audio.GroundSurface.At(move.transform.position) == MineDemo.Audio.GameAudio.Wood, "The restaurant plays its crowd ambience; footsteps inside sound of wood (" + MineDemo.Audio.GameAudio.Ambience + ")");
        var classic = new[] { "grilled_rabbit", "rabbit_skewer", "rabbit_mushroom_stew", "roast_chicken", "boar_steak", "beer" };
        var known = service.Recipes.Select(r => r.Id).OrderBy(i => i).ToArray();
        Check(known.Length == 6 && classic.All(known.Contains), "A new game knows the five classic dishes and beer, nothing else (" + string.Join(", ", known) + ")");
        var story = MineDemo.World.ChapterOne.StoryRecipes.Select(MineDemo.World.ChapterOne.Recipe).ToArray();
        Check(story.Length == 15 && story.All(r => r != null && !r.Unlocked) && story.Select(r => r.Id).Distinct().Count() == 15,
              "Fifteen story dishes, one source each, all locked at first (" + story.Count(r => r != null) + ")");
        var soupDish = story.First(r => r.Id == "forest_greens_soup");
        service.SetOnMenu(soupDish, true);
        Check(!service.OnMenu(soupDish) && !service.CanOffer(soupDish), "A dish not learnt cannot go on the menu or be ordered");
        bool taught = MineDemo.World.ChapterOne.Teach("forest_greens_soup", "Ông đã ghi món mới vào sổ của cháu");
        bool again = MineDemo.World.ChapterOne.Teach("forest_greens_soup", "again");
        yield return null; yield return null; yield return new WaitForSecondsRealtime(.8f);
        var card = MineDemo.World.RecipeUnlockCards.View;
        Check(taught && !again && soupDish.Unlocked && service.Recipes.Contains(soupDish) && game.KnownRecipes.Count == 6 &&
              card != null && card.IsShowing && card.CurrentId == "forest_greens_soup" && MineDemo.World.RecipeUnlockCards.Shown.Count(id => id == "forest_greens_soup") == 1,
              "The story teaches a dish once: it joins the menu and Codex's recipe card shows it (" + card?.CurrentId + ")");
        Capture("RecipeUnlocked.png");
        var byId = service.Recipes.ToDictionary(r => r.Id);
        Check(byId["grilled_rabbit"].Price == 25 && byId["grilled_rabbit"].CookSeconds == 3 && byId["rabbit_skewer"].Price == 55 && byId["rabbit_mushroom_stew"].Price == 85 &&
              byId["roast_chicken"].Price == 60 && byId["boar_steak"].Price == 100 && byId["boar_steak"].CookSeconds == 7, "Prices and cooking times follow the cooking table");
        var badRecipes = service.Recipes.Where(r => r.Dish == null || !r.Ingredients.All(i => i.resource != null && game.Configuration.FindResource(i.resource.Id) != null)).Select(r => r.Id + (r.Dish == null ? " (no art)" : " (ingredient)")).ToArray();
        Check(badRecipes.Length == 0, "Every recipe has dish art and configured ingredients" + (badRecipes.Length > 0 ? ": " + string.Join(", ", badRecipes) : ""));
        Check(service.State == ServiceState.Closed && hud.SignText == "ĐÓNG CỬA", "The restaurant starts closed");
        Check(GameObject.Find("Five Quick Slots") == null, "No hotbar (HÀNH TRANG) in the restaurant");
        {
            var binder = FindAnyObjectByType<MineDemo.UI.HudController>(); yield return null;
            bool armed = game.Inventory.HeldItem != null;
            if (!armed) { binder.PopWeaponBan(); yield return null; }
            Check(binder != null && binder.WeaponBanShown, "In the restaurant the weapon well shows the prohibited icon" + (armed ? "" : " (on an attack click)"));
        }
        {
            var run = body.GetComponent<MineDemo.Player.PlayerSprint>(); Vector2 start = body.position; float dayEnergy = game.Character.Stamina;
            Check(run != null && run.Active && !input.DashEnabled && run.Breath == run.MaxBreath && !run.BarShown, "The restaurant runs on Shift (no dash); full breath, its bar hidden");
            var shiftHud = hud.GetComponentInChildren<MineDemo.VFX.RestaurantShiftDisplay>(true);
            Check(shiftHud == null || (!shiftHud.servedValue.gameObject.activeInHierarchy && !shiftHud.incomeValue.gameObject.activeInHierarchy), "The guests-served and gold-earned cards are gone from the shift HUD");
            float walk = move.CurrentSpeed; move.SetMoveInput(Vector2.right); run.TestHeld = true; yield return new WaitForSeconds(1f);
            Check(run.Running && Mathf.Abs(move.CurrentSpeed - walk * (1 + run.SpeedBonus)) < .01f && run.Breath < run.MaxBreath * .9f && run.BarShown && move.Sprinting,
                  $"Holding Shift while walking runs faster ({walk:0.00} → {move.CurrentSpeed:0.00}); the breath bar under the feet drains ({run.Breath:0})");
            Capture("RestaurantHurry.png");
            run.TestHeld = false; move.ClearInput(); float low = run.Breath; yield return new WaitForSeconds(1.6f);
            Check(!run.Running && Mathf.Abs(move.CurrentSpeed - walk) < .01f && run.Breath > low && run.Breath < run.MaxBreath, $"Without Shift: normal speed, the breath comes back little by little ({low:0} → {run.Breath:0})");
            body.position = start; move.SetMoveInput(Vector2.left); run.TestHeld = true; yield return new WaitForSeconds(7f);
            Check(run.Winded && !run.Running && Mathf.Abs(move.CurrentSpeed - walk) < .01f, "Run dry, running stops until a quarter of the breath is back");
            Check(Mathf.Approximately(game.Character.Stamina, dayEnergy), "Running never touches the day's energy");
            run.TestHeld = null; move.ClearInput(); body.position = start; body.linearVelocity = Vector2.zero; yield return new WaitForSeconds(.2f);
        }
        var rabbit = game.Configuration.FindResource("rabbit_meat"); var mushroom = game.Configuration.FindResource("common_mushroom");
        foreach (var id in new[] { "rabbit_meat", "common_mushroom", "chicken_meat", "boar_meat", "woodland_herb" })
        { var r = game.Configuration.FindResource(id); int n = game.Inventory.GetQuantity(id); if (n > 0) game.Inventory.TryRemove(r, n); int s = game.Storage.GetQuantity(id); if (s > 0) game.Storage.TryRemove(id, s); }
        game.Inventory.Add(rabbit, 6); game.Inventory.Add(mushroom, 1);
        Check(service.Portions(byId["grilled_rabbit"]) == 6 && service.Portions(byId["rabbit_skewer"]) == 3 && service.Portions(byId["rabbit_mushroom_stew"]) == 1 &&
              service.Portions(byId["roast_chicken"]) == 0 && service.Portions(byId["boar_steak"]) == 0, "Portions count the backpack and storage ingredients");
        var pantryChest = FindObjectsByType<MineDemo.World.StorageChest>(FindObjectsSortMode.None).Single(c => c.Type == MineDemo.World.StorageChest.Kind.Pantry);
        var chestUI = FindAnyObjectByType<MineDemo.UI.ChestUI>();
        pantryChest.Interact(move.gameObject); yield return null;
        Check(chestUI.IsOpen && chestUI.Deposit(rabbit) && game.Pantry.GetQuantity("rabbit_meat") == 6 && game.Inventory.GetQuantity("rabbit_meat") == 0 && service.Portions(byId["grilled_rabbit"]) == 6,
            "The pantry stores the rabbit meat and the kitchen still counts it");
        Check(!chestUI.Deposit(game.Configuration.FindResource("hunting_knife")) && chestUI.LastMessage.Contains("chỉ nhận đồ ăn"), "The pantry refuses a weapon");
        Capture("RestaurantPantry.png");
        Check(chestUI.Withdraw(rabbit) && game.Inventory.GetQuantity("rabbit_meat") == 6 && game.Pantry.GetQuantity("rabbit_meat") == 0, "Rabbit meat is taken back into the bag");
        chestUI.Close(); yield return null;

        body.position = new Vector2(0, 4.15f); body.linearVelocity = Vector2.zero;
        move.SetMoveInput(Vector2.up); yield return new WaitForFixedUpdate(); move.ClearInput(); yield return null; yield return null;
        Check(interaction.GetCurrentTarget() is PassCounter && pass.InteractionPrompt == "[F] Thực đơn · Mở cửa", "Facing the pass shows [F] Thực đơn · Mở cửa (" + pass.InteractionPrompt + ")");
        interaction.TryInteract(); yield return null;
        Check(hud.MenuOpen && input.GameplayBlocked, "[F] at the pass opens the menu and blocks gameplay");
        service.SetOnMenu(byId["roast_chicken"], false); service.SetOnMenu(byId["boar_steak"], false);
        {
            var lv = game.Level; int keepLevel = lv.Level, keepXp = lv.Xp, keepUnspent = lv.UnspentPoints; var keepPoints = lv.ExportPoints();
            int DishesOn() => service.Recipes.Count(r => !r.IsDrink && service.OnMenu(r));
            var off = service.Recipes.FirstOrDefault(r => !r.IsDrink && !service.OnMenu(r) && service.Portions(r) > 0);
            Check(keepLevel <= 3 && service.MenuSlots == 2 && DishesOn() == 2 && off != null && service.DailyBrief.Contains("tối đa 2 món"),
                $"Level {keepLevel}: the menu holds 2 dishes even with 3 cookable ({DishesOn()} on; {service.DailyBrief.Split('\n')[0]})");
            service.SetOnMenu(off, true); yield return null;
            Check(DishesOn() == 2 && !service.OnMenu(off) && hud.LastToast != null && hud.LastToast.Contains("tối đa 2 món"), $"A third dish is refused at level {keepLevel} ({hud.LastToast})");
            Check(!service.SetPlan(service.Recipes.Where(r => !r.IsDrink && service.Portions(r) > 0).ToDictionary(r => r.Id, r => 1)) && !service.HasPlan, "The ledger cannot plan more dishes than the level allows");
            Check(RestaurantEconomy.MenuSlotsForLevel(1) == 2 && RestaurantEconomy.MenuSlotsForLevel(3) == 2 && RestaurantEconomy.MenuSlotsForLevel(4) == 3 && RestaurantEconomy.MenuSlotsForLevel(8) == 3 &&
                  RestaurantEconomy.MenuSlotsForLevel(9) == 4 && RestaurantEconomy.MenuSlotsForLevel(15) == 4, "Menu slots: level 1–3 → 2, 4–8 → 3, 9–15 → 4");
            lv.Restore(4, 0, 0, keepPoints); yield return null;
            service.SetOnMenu(off, true); yield return null;
            Check(service.MenuSlots == 3 && DishesOn() == 3 && service.OnMenu(off), $"Level 4: a third dish goes on the menu ({DishesOn()} on)");
            lv.Restore(9, 0, 0, keepPoints); yield return null;
            Check(service.MenuSlots == 4 && service.DailyBrief.Contains("tối đa 4 món"), "Level 9: up to 4 dishes");
            lv.Restore(keepLevel, keepXp, keepUnspent, keepPoints); yield return null;
            Check(service.MenuSlots == 2 && DishesOn() == 2, $"Back to level {keepLevel}: 2 dishes again");
        }
        yield return new WaitForSecondsRealtime(.3f); Capture("RestaurantMenu.png"); yield return null;
        service.AutoSpawn = false;
        var drinkShare = typeof(RestaurantService).GetField("drinkShare", BindingFlags.Instance | BindingFlags.NonPublic);
        drinkShare.SetValue(service, 0f);
        var clock = FindAnyObjectByType<MineDemo.World.HubTimeOfDay>();
        bool early = clock != null && clock.Hour < RestaurantService.OpensAt;
        hud.OpenRestaurant(); yield return null;
        Check(early && service.State == ServiceState.Closed && !service.CanOpen && hud.LastToast != null && hud.LastToast.Contains("19:00"),
            $"Before 19:00 the restaurant does not open ({(clock != null ? clock.Hour : -1):0.0} h; {hud.LastToast})");
        MineDemo.UI.TimeSkipUI.MoveClockTo(19); yield return null;
        hud.OpenRestaurant(); yield return null;
        drinkShare.SetValue(service, 0f);
        Check(service.State == ServiceState.Open && !hud.MenuOpen && !input.GameplayBlocked && hud.SignText.Contains("ĐANG MỞ CỬA"), "MỞ CỬA opens the restaurant, closes the menu and unblocks the Player");
        Check(hud.OpeningPlaying && hud.OpeningsPlayed == 1, "Opening plays the Codex opening sign over the dining room");
        yield return new WaitForSecondsRealtime(.9f); Capture("RestaurantOpening.png");
        for (float t = 0; t < 5 && hud.OpeningPlaying; t += Time.unscaledDeltaTime) yield return null;
        Check(!hud.OpeningPlaying && hud.OpeningsPlayed == 1 && !input.GameplayBlocked, "The opening sign plays once, clears by itself and never holds the Player");
        Check(MineDemo.Audio.GameAudio.PlayCount("Ui/RestaurantOpen") == 1, "Opening rings the bell and fanfare once (Ui/RestaurantOpen)");
        var shift = hud.Shift;
        var oldSign = hud.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Service Sign");
        int shown = shift != null ? Mathf.CeilToInt(service.TimeLeft) : -1;
        Check(hud.UsesShiftHud && shift.isActiveAndEnabled && oldSign != null && !oldSign.gameObject.activeInHierarchy &&
              shift.CurrentPhase == MineDemo.VFX.RestaurantShiftDisplay.Phase.Open && shift.countdown.text.Contains(":") && shift.countdown.text != "--:--" &&
              Mathf.Abs(shift.Remaining01 - service.TimeLeft / service.ServiceSeconds) < .02f,
              $"The Codex shift HUD replaces the sign and follows the service clock ({shift?.countdown.text}, bar {shift?.Remaining01:0.00}, {shift?.stateTitle.text})");
        {
            var view = FindAnyObjectByType<MineDemo.UI.HudController>()?.Hunting;
            var cluster = view != null ? view.transform.Find("MapAndResources") : null;
            bool Shown(string n) => cluster != null && cluster.Find(n) != null && cluster.Find(n).gameObject.activeInHierarchy;
            var plate = view != null ? view.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Indoor oak plate") : null;
            Check(cluster != null && plate != null && plate.gameObject.activeInHierarchy && view.goldValue.gameObject.activeInHierarchy && view.weekday.gameObject.activeInHierarchy &&
                  !Shown("Experience") && !Shown("Weight") && !Shown("Minimap"),
                  "Indoors Codex's oak plate shows only the gold and the day / time");
            Check(view.goldValue.transform.position.y > view.weekday.transform.position.y && view.transform.Find("Vitals").localScale.x < .85f && shift.transform.localScale.x < .8f,
                  $"Gold sits above the day strip; the vitals panel and the shift clock are smaller ({view.transform.Find("Vitals").localScale.x:0.00}, {shift.transform.localScale.x:0.00})");
        }
        Capture("RestaurantShiftHud.png");

        int rabbitBefore = game.Inventory.GetQuantity("rabbit_meat"), mushroomBefore = game.Inventory.GetQuantity("common_mushroom");
        var customer = service.TrySpawnCustomer();
        Check(customer != null, "A customer comes in through the door");
        for (float t = 0; t < 20 && customer.Current == RestaurantCustomer.Phase.Entering; t += Time.deltaTime) yield return null;
        var order = customer.Order;
        Check(customer.WaitingForFood && order != null && service.OnMenu(order) && customer.BubbleVisible && Vector2.Distance(customer.transform.position, customer.Seat.position) < .05f,
            "The customer sits at a free seat and shows the ordered dish above their head (" + order?.DisplayName + ")");
        Check(customer.PatienceFill01 < .1f && !customer.EmotionShowing && customer.Emotion != null,
              $"A fresh order: almost no red in the bubble and no emotion icon yet (fill {customer.PatienceFill01:0.00})");
        Check(Vector2.Distance(customer.DishCentreInBubble, customer.BubbleBodyCentre) < .04f,
              $"The ordered dish sits in the middle of the bubble's body ({customer.DishCentreInBubble} vs {customer.BubbleBodyCentre})");
        {
            var seatProps = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r => r.name == "Bar Stool" || r.name == "Chair" || r.transform.parent != null && (r.transform.parent.name == "Bar Stool" || r.transform.parent.name == "Chair")).ToArray();
            var under = seatProps.OrderBy(r => Vector2.Distance(r.transform.position, customer.Seat.position)).FirstOrDefault();
            bool near = under != null && Vector2.Distance(under.transform.position, customer.Seat.position) < .6f;
            Check(!near || customer.SortingOrder > under.sortingOrder,
                  $"The seated customer is drawn in front of the seat under them ({customer.SortingOrder} vs {(near ? under.name + " " + under.sortingOrder : "bench seat")})");
            int stools = 0, behind = 0;
            foreach (var seat in service.Seats)
            {
                var stool = seatProps.Where(r => Vector2.Distance(r.transform.position, seat.position) < .6f).OrderByDescending(r => r.sortingOrder).FirstOrDefault();
                if (stool == null) continue;
                stools++;
                int seatedOrder = 1000 - Mathf.RoundToInt(seat.position.y * 100) + (seat.sortBias != 0 ? seat.sortBias : 25);
                if (seatedOrder <= stool.sortingOrder) behind++;
            }
            Check(stools >= 4 && behind == 0, $"Every stool and chair seat puts its customer in front of the seat ({stools} seats with a stool or chair, {behind} behind)");
        }
        {
            yield return new WaitForSeconds(.5f);
            var seatedSprite = customer.GetComponentInChildren<SpriteRenderer>().sprite;
            Check(customer.UsesSeatingFrames && customer.Seated && seatedSprite != null && seatedSprite.texture.name == "Seating", "The customer plays Codex's sit-down then seated animation, facing the dish (" + seatedSprite?.name + ", " + customer.SeatFacing + ")");
            Vector2 back = body.position; body.position = customer.Seat.position + new Vector2(0, -2.2f); yield return new WaitForSeconds(.4f);
            Capture("RestaurantSeated.png"); yield return null;
            body.position = back; body.linearVelocity = Vector2.zero; yield return new WaitForSeconds(.4f);
        }
        int usedRabbit = order.Ingredients.Where(i => i.resource == rabbit).Sum(i => i.amount), usedMushroom = order.Ingredients.Where(i => i.resource == mushroom).Sum(i => i.amount);
        Check(game.Inventory.GetQuantity("rabbit_meat") == rabbitBefore - usedRabbit && game.Inventory.GetQuantity("common_mushroom") == mushroomBefore - usedMushroom,
            $"The order takes its ingredients from the backpack ({usedRabbit} rabbit, {usedMushroom} mushroom; rabbit {rabbitBefore}→{game.Inventory.GetQuantity("rabbit_meat")}, storage {game.Storage.GetQuantity("rabbit_meat")}, queue {service.Queue.Count}, cooking {service.Cooking?.DisplayName})");
        yield return null;
        Check(service.Cooking == order || service.Queue.Contains(order), "The order goes to the kitchen and starts cooking");
        Check(hud.TicketCount >= 1, "The kitchen ticket shows on the HUD");
        bool Row(RecipeDefinition r, MineDemo.VFX.RestaurantOrdersDisplay.Stage s) => hud.OrderRows.Any(o => o.recipeId == r.Id && o.stage == s && o.quantity >= 1);
        string Rows() => string.Join(", ", hud.OrderRows.Select(o => $"{o.name} {o.stage} x{o.quantity}"));
        yield return null;
        Check(hud.Orders != null && hud.OrdersShown && (Row(order, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Cooking) || Row(order, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Waiting)) &&
              hud.Orders.rows[0].root.activeSelf && hud.Orders.rows[0].dish.text == order.DisplayName,
              $"Codex's order board lists the waiting dish ({Rows()})");
        Capture("RestaurantCooking.png");
        if (service.KitchenCook != null)
        {
            Vector2 atCounter = body.position;
            body.position = (Vector2)service.KitchenCook.transform.position + new Vector2(1.5f, -2.2f); body.linearVelocity = Vector2.zero;
            FindAnyObjectByType<MineDemo.World.CameraFollow>()?.Snap(); yield return new WaitForSeconds(.3f);
            var parts = service.KitchenCook.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite != null).ToArray();
            var vp = Camera.main.WorldToViewportPoint(service.KitchenCook.transform.position);
            Check(service.KitchenCook.Cooking && parts.Length > 0 && parts.All(r => r.isVisible && r.color.a > .9f) && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1,
                  $"The grandmother cooks in the kitchen while the dish is on, in view ({parts.Length} parts, order {(parts.Length > 0 ? parts[0].sortingOrder : 0)}, viewport {(Vector2)vp})");
            Capture("RestaurantGrandmotherCook.png");
            body.position = atCounter; body.linearVelocity = Vector2.zero; FindAnyObjectByType<MineDemo.World.CameraFollow>()?.Snap(); yield return null;
        }
        for (float t = 0; t < order.CookSeconds + 3 && service.Ready.Count == 0; t += Time.deltaTime) yield return null;
        Check(service.Ready.Count == 1 && service.Ready[0] == order && service.Cooking == null, "When cooked the dish waits on the pass (" + order.CookSeconds + " s)");

        yield return null;
        Check(pass.InteractionPrompt.StartsWith("[F] Lấy "), "The pass offers the finished dish (" + pass.InteractionPrompt + ")");
        interaction.TryInteract(); yield return null;
        Check(service.Carried == order && service.Ready.Count == 0, "[F] takes the dish into the Player's hands (one item, no tray)");
        Check(Row(order, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Carrying) && hud.OrdersShown, $"The board marks the dish as being carried ({Rows()})");
        var driver = move.GetComponent<HunterCharacterAnimator>();
        yield return null; yield return null;
        Check(driver != null && driver.carryTray != null && driver.State != null && driver.State.StartsWith("CarryTray_") && hud.CarryPanelShown,
              "Holding a dish plays Codex's tray carry animation and shows the carried item (" + driver?.State + ")");
        Vector2 back2 = body.position; move.SetMoveInput(Vector2.left); yield return new WaitForSeconds(.25f);
        Check(driver.State == "CarryTray_Walk_Left", "Walking with the dish plays CarryTray_Walk in the facing direction (" + driver.State + ")");
        move.ClearInput(); body.position = back2; body.linearVelocity = Vector2.zero; yield return new WaitForSeconds(.2f);
        Check(driver.State.StartsWith("CarryTray_Idle_"), "Standing with the dish plays CarryTray_Idle (" + driver.State + ")");
        var icon = service.CarriedIcon;
        Check(icon != null && icon.enabled && icon.sprite == order.Dish && icon.transform.position.y > body.position.y + 1.6f,
              $"A small icon of the dish floats above the Player's head ({icon?.sprite?.name} at {(icon != null ? icon.transform.position.y - body.position.y : 0):0.00})");
        Capture("RestaurantCarryTray.png"); yield return null;
        Check(customer.InteractionPrompt == "[F] Phục vụ " + order.DisplayName.ToLowerInvariant(), "With the dish in hand the customer offers [F] Phục vụ");
        int coins = game.CurrentCoins;
        ((IInteractable)customer).Interact(move.gameObject); yield return null;
        Check(customer.Current == RestaurantCustomer.Phase.Eating && service.Carried == null && !customer.BubbleVisible, "Serving puts the dish on the table and the customer eats");
        Check(hud.OrderRows.Count == 0 && !hud.OrdersShown, $"With the last order served the board hides ({Rows()})");
        Check(customer.EmotionShowing && (customer.EmotionNow == MineDemo.VFX.CustomerEmotionDisplay.Emotion.Delighted || customer.EmotionNow == MineDemo.VFX.CustomerEmotionDisplay.Emotion.Happy),
              "A quickly served customer shows a happy emotion icon (" + customer.EmotionNow + ")");
        yield return new WaitForSeconds(.3f);
        Capture("RestaurantServed.png");
        for (float t = 0; t < service.EatSeconds + 2 && service.Served == 0; t += Time.deltaTime) yield return null;
        int paid = game.CurrentCoins - coins;
        int fee = RestaurantEconomy.Cost(false);
        Check(service.Served == 1 && paid >= order.Price - fee && paid <= order.Price + Mathf.CeilToInt(order.Price * .3f) - fee && service.NetIncome == paid,
            $"After eating the customer pays the price plus a tip, less the {fee}-coin service cost ({paid} for a {order.Price} dish; income {service.Income}, tips {service.Tips}, costs {service.Expenses}, level {game.Level.Level})");
        var burst = service.LastPayment;
        Check(service.PaymentsPlayed == 1 && burst != null && burst.IsPlaying && burst.amountLabel.text == "+" + paid && burst.VisibleCoinCount >= 5,
              $"Paying plays the Codex coin burst once with the total (played {service.PaymentsPlayed}, {burst?.amountLabel.text}, {burst?.tipLabel.text}, {burst?.VisibleCoinCount} coins)");
        yield return new WaitForSeconds(.35f); Capture("RestaurantPayment.png"); yield return null;
        Check(customer == null || customer.Current == RestaurantCustomer.Phase.Leaving, "The customer then walks out");

        drinkShare.SetValue(service, 1f);
        var drinker = service.TrySpawnCustomer();
        for (float t = 0; t < 20 && drinker.Current == RestaurantCustomer.Phase.Entering; t += Time.deltaTime) yield return null;
        var beer = service.Recipes.First(r => r.IsDrink);
        yield return null;
        Check(drinker.WaitingForFood && drinker.Order == beer && service.Queue.Count == 0 && service.Cooking == null, "A customer orders a beer (no kitchen ticket)");
        Check(hud.TicketCount == 1, "The beer order shows as a 'Cần rót' ticket");
        var boardRect = (RectTransform)hud.Orders.board.transform; var corners = new Vector3[4]; boardRect.GetWorldCorners(corners);
        Check(corners[2].x > Screen.width * .7f && corners[1].y < Screen.height * .9f && corners[0].y > 0, $"The order board sits on the right under the gold and clock plate, clear of the quest journal ({corners[0]} .. {corners[2]})");
        Check(Row(beer, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Pour) && hud.OrdersShown && hud.Orders.rows[0].icon.sprite == hud.Orders.beerIcon,
              $"The board asks for a beer to pour, with the foaming mug icon ({Rows()})");
        Capture("RestaurantOrders.png");
        Check(service.BeerMug != null && drinker.BubbleIcon.sprite == service.BeerMug &&
              Vector2.Distance(drinker.DishCentreInBubble, drinker.BubbleBodyCentre) < .05f,
              "The beer bubble shows Codex's tankard of beer in the middle of the bubble");
        {
            var cam = Camera.main; float size = cam.orthographicSize; var follow = cam.GetComponent<MineDemo.World.CameraFollow>(); var target = follow != null ? follow.Target : null;
            var far = new GameObject("Far Look").transform; far.position = (Vector2)drinker.transform.position + new Vector2(drinker.transform.position.x > 0 ? -14 : 14, -6);
            if (follow != null) follow.Target = far;
            cam.orthographicSize = size * .75f;
            for (int i = 0; i < 40; i++) yield return null;
            yield return new WaitForEndOfFrame();
            Vector3 vp = cam.WorldToViewportPoint(drinker.transform.position + Vector3.up * 2.25f);
            bool offView = vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1;
            Vector3 bubbleVp = cam.WorldToViewportPoint(drinker.BubbleIcon.transform.position);
            Check(offView && drinker.BubbleAtEdge && drinker.EdgeArrow != null && drinker.EdgeArrow.enabled && bubbleVp.x > 0 && bubbleVp.x < 1 && bubbleVp.y > 0 && bubbleVp.y < 1,
                  $"With the customer off screen the order bubble waits at the screen edge with an arrow (customer at {vp.x:0.00},{vp.y:0.00}, bubble at {bubbleVp.x:0.00},{bubbleVp.y:0.00})");
            Capture("RestaurantOrderAtEdge.png");
            if (follow != null) follow.Target = drinker.transform;
            cam.orthographicSize = size; Destroy(far.gameObject);
            for (int i = 0; i < 40; i++) yield return null;
            yield return new WaitForEndOfFrame();
            Check(!drinker.BubbleAtEdge && !drinker.EdgeArrow.enabled && Vector2.Distance(drinker.BubbleIcon.transform.position, drinker.transform.position) < 3f,
                  "Back in view the bubble returns over the customer's head");
            if (follow != null) follow.Target = target;
        }
        body.position = new Vector2(7.05f, 4.0f); body.linearVelocity = Vector2.zero;
        move.SetMoveInput(Vector2.right); yield return new WaitForFixedUpdate(); move.ClearInput(); yield return null; yield return null;
        var tap = FindAnyObjectByType<BeerTap>();
        Check(interaction.GetCurrentTarget() is BeerTap && tap.InteractionPrompt == "[F] Rót bia", "Facing the keg shows [F] Rót bia (" + tap.InteractionPrompt + ")");
        bool hold = false; hud.HoldSource = () => hold;
        interaction.TryInteract(); yield return null;
        Check(hud.PourOpen && input.GameplayBlocked && service.ActivePour != null, "[F] at the keg opens the pouring glass and blocks gameplay");
        Check(hud.UsesCodexPour, "The pour uses Codex's keg, tap and glass");
        yield return null;
        Check(!hud.OrdersShown, "The order board steps aside while the pouring glass is open");
        {
            Rect R(Transform t) { var c = new Vector3[4]; ((RectTransform)t).GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
            var parts = hud.GetComponentsInChildren<RectTransform>(true);
            var glass = R(parts.First(t => t.GetComponent<MineDemo.VFX.BeerPourDisplay>() != null));
            var help = R(parts.First(t => t.name == "Pour Help"));
            var shiftRect = R(hud.Shift.transform);
            var plateT = FindAnyObjectByType<MineDemo.UI.HudController>()?.Hunting?.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Indoor oak plate");
            var plate = plateT != null ? R(plateT) : Rect.zero;
            Check(!glass.Overlaps(help) && help.yMax <= glass.yMin + 1 && !glass.Overlaps(shiftRect) && (plateT == null || !glass.Overlaps(plate)),
                  $"The pouring glass overlaps nothing (glass {glass}, help {help}, shift {shiftRect}, plate {plate})");
            Capture("RestaurantPourOpen.png");
        }
        hold = true; yield return new WaitForSeconds(.95f); hold = false;
        float foamBefore = service.ActivePour.Foam, beerHeld = service.ActivePour.Beer;
        Check(foamBefore > 0 && beerHeld > .15f, $"Holding pours beer and builds foam (beer {beerHeld:0.00}, foam {foamBefore:0.00})");
        yield return new WaitForSeconds(.5f);
        Check(service.ActivePour.Foam < foamBefore && Mathf.Approximately(service.ActivePour.Beer, beerHeld), $"Releasing lets the foam settle while the beer stays ({service.ActivePour.Foam:0.00})");
        hold = true;
        for (float t = 0; t < 4 && service.ActivePour != null; t += Time.deltaTime) yield return null;
        hold = false;
        Check(service.LastPourGrade == PourGrade.Perfect && service.Carried == beer, "Short pour, settle, then one long hold: a perfect 80/20 glass in the Player's hands (" + service.LastPourGrade + ")");
        Capture("RestaurantPour.png");
        yield return new WaitForSecondsRealtime(1.9f);
        Check(!hud.PourOpen && !input.GameplayBlocked, "The pour panel closes after showing the grade");
        yield return null;
        Check(driver.State != null && driver.State.StartsWith("CarryBeer_"), "Holding the glass plays Codex's beer carry animation (" + driver.State + ")");
        {
            var carried = service.CarriedIcon; float above = carried != null ? carried.transform.position.y - body.position.y : 0;
            Check(carried != null && carried.sprite == service.BeerMug && above > 1.6f && above < 2.2f,
                  $"The glass in hand shows the tankard just over the Player's head ({above:0.00} above the feet)");
        }
        Capture("RestaurantCarryBeer.png"); yield return null;
        interaction.TryInteract(); yield return null;
        Check(!hud.PourOpen && service.ActivePour == null && service.Carried == beer && hud.LastToast != null && hud.LastToast.Contains("Tay đang bưng"),
              "With full hands the keg pours nothing: one item at a time (" + hud.LastToast + ")");
        coins = game.CurrentCoins; int tipsBeforeBeer = service.Tips;
        Check(drinker.InteractionPrompt == "[F] Phục vụ bia", "The beer customer can be served");
        ((IInteractable)drinker).Interact(move.gameObject); yield return null;
        Check(service.Carried == null, "Serving hands over the glass; the hands are free again");
        yield return null; yield return null;
        Check(driver.State != null && !driver.State.StartsWith("Carry"), "With empty hands the hunter's own animation comes back (" + driver.State + ")");
        for (float t = 0; t < service.EatSeconds + 2 && service.Served == 1; t += Time.deltaTime) yield return null;
        int beerPaid = game.CurrentCoins - coins, beerTip = service.Tips - tipsBeforeBeer;
        Check(service.Served == 2 && beerTip >= 2 * Mathf.RoundToInt(beer.Price * .1f * .9f) && beerPaid == beer.Price + beerTip - RestaurantEconomy.Cost(true), $"A perfect beer doubles the tip ({beerPaid} for a {beer.Price} beer; tip {beerTip}, tips {service.Tips}, quality {service.LastPayment})");

        interaction.TryInteract(); yield return null;
        hold = true;
        for (float t = 0; t < 5 && service.ActivePour != null; t += Time.deltaTime) yield return null;
        hold = false;
        Check(service.LastPourGrade == PourGrade.TooMuchFoam && service.Carried == beer, "Holding without a break ends as a glass of foam (" + service.LastPourGrade + ")");
        yield return new WaitForSecondsRealtime(1.9f);
        hud.HoldSource = null;
        bool drop = true; hud.DiscardHoldSource = () => drop;
        yield return new WaitForSeconds(.3f);
        Check(service.Carried == beer && hud.DiscardHold01 > 0, $"A short hold of [G] only fills the drop bar ({hud.DiscardHold01:0.00})");
        drop = false; yield return null;
        Check(service.Carried == beer && hud.DiscardHold01 == 0, "Letting go of [G] early keeps the glass");
        drop = true;
        for (float t = 0; t < 2 && service.Carried != null; t += Time.deltaTime) yield return null;
        hud.DiscardHoldSource = null;
        Check(service.Carried == null && service.Discarded == 1 && hud.LastToast.Contains("Đã bỏ") && !hud.CarryPanelShown,
              "Holding [G] throws the carried glass away (" + hud.LastToast + ")");
        drinkShare.SetValue(service, 0f);

        var impatient = service.TrySpawnCustomer();
        for (float t = 0; t < 20 && impatient.Current == RestaurantCustomer.Phase.Entering; t += Time.deltaTime) yield return null;
        var patienceField = typeof(RestaurantCustomer).GetField("patience", BindingFlags.Instance | BindingFlags.NonPublic);
        body.position = impatient.Seat.position + new Vector2(-1.3f, 0); body.linearVelocity = Vector2.zero;
        float fresh = impatient.PatienceFill01; Color freshColor = impatient.PatienceColor;
        patienceField.SetValue(impatient, service.PatienceSeconds * .3f); yield return null; yield return null;
        Check(impatient.PatienceFill01 > .65f && impatient.PatienceFill01 < .75f && impatient.PatienceColor.g < freshColor.g + .001f && impatient.PatienceColor.r > impatient.PatienceColor.g * 2,
              $"At 30 % patience red fills about 70 % of the bubble (fill {fresh:0.00} → {impatient.PatienceFill01:0.00}, colour {impatient.PatienceColor})");
        Check(impatient.EmotionShowing && impatient.EmotionNow == MineDemo.VFX.CustomerEmotionDisplay.Emotion.Impatient && impatient.BubbleVisible,
              "Below 40 % patience an impatient icon shows beside the order bubble (" + impatient.EmotionNow + ")");
        yield return new WaitForSeconds(.3f); Capture("RestaurantImpatient.png"); yield return null;
        patienceField.SetValue(impatient, service.PatienceSeconds * .1f); yield return null; yield return null;
        Check(impatient.EmotionNow == MineDemo.VFX.CustomerEmotionDisplay.Emotion.Angry && impatient.PatienceFill01 > .85f,
              $"Below 15 % the customer turns angry and the bubble is almost all red ({impatient.EmotionNow}, fill {impatient.PatienceFill01:0.00})");
        yield return new WaitForSeconds(.3f); Capture("RestaurantAngry.png"); yield return null;
        patienceField.SetValue(impatient, .05f);
        coins = game.CurrentCoins;
        yield return new WaitForSeconds(.2f);
        Check(impatient.EmotionShowing && impatient.EmotionNow == MineDemo.VFX.CustomerEmotionDisplay.Emotion.Angry && !impatient.BubbleVisible, "Leaving without being served shows the angry icon over the head");
        Check(service.Lost == 1 && impatient.Current == RestaurantCustomer.Phase.Leaving && game.CurrentCoins == coins, $"A customer whose patience runs out leaves without paying (lost {service.Lost}, {impatient.Current}, patience {impatient.Patience01:0.00}, order {impatient.Order?.DisplayName})");

        service.StopService();
        Check(service.State == ServiceState.Closing && service.TrySpawnCustomer() == null, "After the service time no new customer comes in");
        for (float t = 0; t < 30 && service.State != ServiceState.Summary; t += Time.deltaTime) yield return null;
        yield return null;
        Check(service.State == ServiceState.Summary && hud.SummaryOpen && input.GameplayBlocked && service.Customers.Count == 0, $"When the last customer has left the summary opens ({service.State}, {service.Customers.Count} customers: {string.Join(", ", service.Customers.Select(c => c.Current + " at " + (Vector2)c.transform.position))})");
        yield return new WaitForSecondsRealtime(.3f); Capture("RestaurantSummary.png"); yield return null;
        service.CloseSummary(); yield return null;
        Check(service.State == ServiceState.Closed && !hud.SummaryOpen && !input.GameplayBlocked && hud.SignText == "ĐÓNG CỬA", "ĐÓNG closes the summary; the restaurant is closed again");

        var dish = service.Recipes.FirstOrDefault(r => !r.IsDrink && service.Portions(r) >= 2);
        if (dish == null) { foreach (var i in byId["grilled_rabbit"].Ingredients) game.Pantry.Add(i.resource.Id, i.amount * 3); dish = byId["grilled_rabbit"]; }
        game.Restaurant.lastStartedDay = 0;
        hud.OpenMenu(); yield return null;
        Check(hud.UsesLedger && hud.Ledger.gameObject.activeSelf && hud.MenuOpen && input.GameplayBlocked, "The menu is Codex's kitchen ledger (Sổ bếp) and blocks gameplay");
        yield return new WaitForSecondsRealtime(.3f); Capture("RestaurantLedger.png"); yield return null;
        hud.AcceptPlan(new System.Collections.Generic.Dictionary<string, int> { { dish.Id, 1 } }); yield return null;
        Check(service.State == ServiceState.Open && !hud.MenuOpen && !input.GameplayBlocked && service.Planned(dish) == 1 && service.Portions(dish) == 1 &&
              service.Recipes.Where(r => !r.IsDrink && r != dish).All(r => !service.OnMenu(r)), $"Chốt thực đơn opens with the planned portions only ({dish.DisplayName}: {service.Portions(dish)} portion)");
        service.StopService();
        for (float t = 0; t < 30 && service.State != ServiceState.Summary; t += Time.deltaTime) yield return null;
        yield return null;
        Check(hud.UsesCloseReport && hud.CloseReport.gameObject.activeSelf && hud.SummaryOpen && RestaurantService.History.Count >= 2, $"The end of service shows Codex's closing report ({RestaurantService.History.Count} services in its chart)");
        yield return new WaitForSecondsRealtime(.3f); Capture("RestaurantCloseReport.png"); yield return null;
        hud.CloseReport.Close(); yield return new WaitForSecondsRealtime(.5f);
        Check(service.State == ServiceState.Closed && !hud.SummaryOpen && !input.GameplayBlocked && !service.HasPlan, "Xác nhận on the report closes it; the next service needs a new ledger");

        File.WriteAllLines(Path.Combine(output, "Restaurant.txt"), report);
        Application.Quit(failed == 0 ? 0 : 1);
    }
}
