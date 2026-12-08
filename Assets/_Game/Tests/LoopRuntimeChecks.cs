using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using MineDemo.Hunting;
using MineDemo.Interaction;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.Restaurant;
using MineDemo.UI;
using MineDemo.World;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class LoopRuntimeChecks : MonoBehaviour
{
    readonly List<string> report = new List<string>();
    int failed;
    string output;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Environment.GetCommandLineArgs().Contains("--loop-check")) return;
        var g = new GameObject("Loop Runtime Checks"); DontDestroyOnLoad(g); g.AddComponent<LoopRuntimeChecks>();
    }

    void Check(bool success, string label) { report.Add((success ? "PASS: " : "FAIL: ") + label); Debug.Log(report[report.Count - 1]); if (!success) failed++; }
    void Capture(string file) => ScreenCapture.CaptureScreenshot(Path.Combine(output, file));

    PlayerMovement Move => FindAnyObjectByType<PlayerMovement>();
    Rigidbody2D Body => Move.GetComponent<Rigidbody2D>();

    IEnumerator AwaitScene(string name)
    {
        float deadline = Time.realtimeSinceStartup + 12;
        while ((SceneManager.GetActiveScene().name != name || SceneTransition.IsLoading) && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSeconds(.4f);
        Move.GetComponent<PlayerInputController>().enabled = false;
    }

    float exitX = float.NaN;
    float exitViewX = float.NaN;
    IEnumerator WalkOut(Vector2 start, Vector2 dir)
    {
        var move = Move; var body = Body; exitX = float.NaN;
        move.ClearInput(); body.position = start; body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate(); yield return null;
        move.SetMoveInput(dir);
        var book = FindAnyObjectByType<MineDemo.UI.HuntReturnReport>();
        bool Stopped() => SceneTransition.IsLoading || book != null && book.Showing;
        for (float t = 0; t < 12 && !Stopped(); t += Time.deltaTime) yield return null;
        if (Stopped()) { exitX = body.position.x; exitViewX = Camera.main.WorldToViewportPoint(body.position).x; }
        move.ClearInput();
    }

    IEnumerator WalkInto(ScenePortal portal)
    {
        var dir = (Vector2)typeof(ScenePortal).GetField("approachDirection", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(portal);
        if (dir.sqrMagnitude < .01f) dir = Vector2.down;
        dir.Normalize();
        var move = Move; var body = Body;
        move.ClearInput(); body.position = (Vector2)portal.transform.position + dir * 1.1f; body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate(); yield return null;
        move.SetMoveInput(-dir);
        for (float t = 0; t < 2 && !SceneTransition.IsLoading; t += Time.deltaTime) yield return null;
        move.ClearInput();
    }

    ScenePortal Portal(ScenePortal.Destination d) =>
        FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).Where(p => p.Target == d).OrderBy(p => p.InteractionPrompt != null ? 1 : 0).First();

    string PortalState(ScenePortal p)
    {
        string F(string n) { var f = typeof(ScenePortal).GetField(n, BindingFlags.Instance | BindingFlags.NonPublic); return f != null ? n + "=" + f.GetValue(p) : ""; }
        var input = Move.GetComponent<PlayerInputController>();
        return $"{F("requiresExit")} {F("awaitingConfirmation")} {F("loading")} blocked={input.GameplayBlocked} closed={p.IsClosed} loadingScene={SceneTransition.IsLoading} " +
               $"player={Body.position} door={(Vector2)p.transform.position} dist={Vector2.Distance(Body.position, p.transform.position):0.00}";
    }

    IEnumerator Start()
    {
        output = Environment.GetCommandLineArgs().First(a => a.StartsWith("--village-output=")).Substring(17);
        Directory.CreateDirectory(output);
        Application.runInBackground = true;
        MineDemo.Hunting.HuntingBow.UnlimitedArrowsForChecks = true;

        yield return SceneManager.LoadSceneAsync("HubScene"); yield return new WaitForSeconds(.8f);
        Move.GetComponent<PlayerInputController>().enabled = false;
        var game = GameSession.Instance; var c = game.Character;
        var clock = FindAnyObjectByType<HubTimeOfDay>();
        int day = clock.Day;
        Check(SceneManager.GetActiveScene().name == "HubScene" && day == 1 && c.Stamina == c.MaxStamina, $"New game: the village on day {day} with full energy ({c.Stamina:0}/{c.MaxStamina:0})");
        Check(game.Inventory.HeldTool == MineDemo.Mining.HandTool.Bow, "The bow is in hand");
        yield return null; Check(FindAnyObjectByType<HudController>()?.WeaponBanShown == true, "In the village the bow in hand shows Codex's prohibited icon (no weapons outside the Hunting Map)");
        {
            var energy = Move.GetComponent<PlayerStamina>(); float full = c.Stamina;
            bool free = PlayerStamina.TrySpend(PlayerStamina.Action.Dash) && PlayerStamina.TrySpend(PlayerStamina.Action.Shoot) && c.Stamina == full;
            c.SetStamina(0); bool freeWhenEmpty = PlayerStamina.CanAfford(PlayerStamina.Action.Dash) && PlayerStamina.TrySpend(PlayerStamina.Action.Harvest); c.SetStamina(full);
            Check(energy != null && !energy.EnergyCounts && free && freeWhenEmpty && c.Stamina == full, "In the village energy is shown but never spent (dash, shots, harvest are free, even at 0)");
        }
        int coinsStart = game.CurrentCoins;
        Capture("Loop1_Village.png");

        yield return WalkOut(new Vector2(-55f, Portal(ScenePortal.Destination.Hunt).transform.position.y), Vector2.left);
        Check(exitX < -67 && exitViewX > .03f && exitViewX < .97f, $"Walking west from the forest gate, the map changes at the end of the road with the Player still on screen (x {exitX:0.0}, screen {exitViewX:0.00})");
        yield return AwaitScene("HuntScene");
        Check(SceneManager.GetActiveScene().name == "HuntScene", "The forest gate leads to the Hunting Map");
        {
            yield return new WaitForSeconds(.4f);
            float arriveView = Camera.main.WorldToViewportPoint(Body.position).x;
            Check(arriveView > .03f && arriveView < .97f && Body.position.x > 8, $"Arriving in the forest the Player stands on screen at the east road end (x {Body.position.x:0.0}, screen {arriveView:0.00})");
            Capture("Loop2_HuntArrival.png");
        }
        var bow = Move.GetComponent<HuntingBow>(); var butcher = FindAnyObjectByType<ButcherTiming>(); var interaction = Move.GetComponent<PlayerInteraction>();
        var rabbit = FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None).Where(a => a.Meat != null && a.Meat.Id == "rabbit_meat")
            .OrderBy(a => Vector2.Distance(a.transform.position, Body.position)).First();
        float energyBefore = c.Stamina; int shots = 0;
        while (!rabbit.IsDead && shots < 12)
        {
            Body.position = ClearShot(rabbit.transform.position, Move.transform); Body.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
            if (bow.Fire((Vector2)rabbit.transform.position + new Vector2(0, .3f) - ((Vector2)Move.transform.position + new Vector2(0, .55f)))) shots++;
            yield return new WaitForSeconds(bow.CooldownSeconds + .05f);
        }
        yield return new WaitForSeconds(.8f);
        Check(rabbit.IsDead, $"A rabbit is shot with the bow ({shots} arrows)");
        Check(Mathf.Abs(c.Stamina - (energyBefore - 2 * shots)) < .5f, $"Every arrow spends energy ({energyBefore:0} → {c.Stamina:0}) and none comes back by itself");
        Capture("Loop2_Hunt.png");
        foreach (float d in new[] { .75f, .55f, 1f })
        foreach (var dir in new[] { Vector2.up, Vector2.right, Vector2.left, Vector2.down })
        {
            if (ReferenceEquals(interaction.GetCurrentTarget(), rabbit)) break;
            Body.position = (Vector2)rabbit.transform.position - dir * d; Body.linearVelocity = Vector2.zero;
            Move.SetMoveInput(dir); yield return new WaitForFixedUpdate(); Move.ClearInput(); yield return null;
        }
        float beforeCut = c.Stamina;
        game.Inventory.SelectHand(CarriedInventory.WeaponIndex(MineDemo.Mining.HandTool.Knife));
        interaction.TryInteract(); yield return null;
        Check(butcher.State == ButcherTiming.PlayState.Cutting && c.Stamina < beforeCut, $"[F] on the carcass starts butchering (energy {beforeCut:0} → {c.Stamina:0})");
        yield return new WaitForSeconds(butcher.CutDuration + .3f);
        butcher.ConfirmAt(butcher.PointFor(MineDemo.Mining.CutTiming.Grade.Perfect)); yield return null;
        yield return new WaitForSecondsRealtime(1.8f);
        int meat = game.Inventory.GetQuantity("rabbit_meat");
        Check(meat >= 1 && game.Inventory.GetQuantity("rabbit_pelt") >= 1, $"Butchering gives {meat} rabbit meat and a rabbit pelt");
        Capture("Loop3_Butchered.png");

        var forestExit = Portal(ScenePortal.Destination.Hub);
        yield return WalkOut(new Vector2(3f, forestExit.transform.position.y), Vector2.right);
        Check(exitX > 10.5 && exitViewX > .03f && exitViewX < .97f, $"Walking east out of the forest, the map changes at the end of the road with the Player still on screen (x {exitX:0.0}, screen {exitViewX:0.00})");
        {
            var book = FindAnyObjectByType<MineDemo.UI.HuntReturnReport>();
            var trip = book != null ? book.Shown : null;
            Check(book != null && book.Showing && SceneManager.GetActiveScene().name == "HuntScene" && !SceneTransition.IsLoading && trip != null && trip.kills >= 1 && trip.seconds > 1 &&
                  trip.loot.Any(l => l.item.Id == "rabbit_meat") && trip.kg > 0 && book.Report.values[2].text == trip.kills.ToString() && FindAnyObjectByType<PlayerInputController>().GameplayBlocked,
                  $"Leaving the forest the hunt report opens first, still in the forest ({trip?.region}, {trip?.metres} m, {trip?.kills} kills, {trip?.kg:0.#} kg, {trip?.loot.Count} items, best {trip?.trophy})");
            Check(book != null && book.Report.TryGetComponent<MineDemo.VFX.FieldReportReveal>(out _), "The report book plays Codex's opening animation");
            yield return new WaitForSecondsRealtime(1.2f);
            Check(SceneManager.GetActiveScene().name == "HuntScene" && !SceneTransition.IsLoading && book.Showing, "The scene waits while the report is open");
            Capture("Loop3b_HuntReport.png");
            if (book != null && book.Report != null) book.Report.Close();
        }
        string why = PortalState(forestExit);
        yield return AwaitScene("HubScene");
        Check(SceneManager.GetActiveScene().name == "HubScene", "Closing the report carries the Player back to the village" + (SceneManager.GetActiveScene().name == "HubScene" ? "" : " (" + why + ")"));
        yield return WalkInto(Portal(ScenePortal.Destination.Restaurant));
        yield return AwaitScene("RestaurantScene");
        Check(SceneManager.GetActiveScene().name == "RestaurantScene", "The restaurant door leads inside");
        var service = FindAnyObjectByType<RestaurantService>(); var hud = FindAnyObjectByType<RestaurantHUD>(); var chests = FindAnyObjectByType<ChestUI>();
        var pantry = FindObjectsByType<StorageChest>(FindObjectsSortMode.None).First(s => s.Type == StorageChest.Kind.Pantry);
        var rabbitMeat = game.Configuration.FindResource("rabbit_meat");
        pantry.Interact(Move.gameObject); yield return null;
        Check(chests.IsOpen && chests.Deposit(rabbitMeat) && game.Pantry.GetQuantity("rabbit_meat") == meat, $"The meat goes into the restaurant pantry ({meat})");
        Capture("Loop4_Pantry.png");
        chests.Close(); yield return null;
        var grilled = service.Recipes.First(r => r.Id == "grilled_rabbit");
        foreach (var r in service.Recipes) if (r != grilled) service.SetOnMenu(r, false);
        service.RequestMenu(); yield return null;
        Check(hud.MenuOpen && service.Portions(grilled) == meat, $"The menu shows grilled rabbit with {service.Portions(grilled)} portions from the pantry");
        Capture("Loop5_Menu.png");
        service.AutoSpawn = false;
        MineDemo.UI.TimeSkipUI.MoveClockTo(19); yield return null;
        hud.OpenRestaurant(); yield return null;
        Check(service.State == ServiceState.Open, "The restaurant opens");
        var customer = service.TrySpawnCustomer();
        for (float t = 0; t < 20 && customer.Current == RestaurantCustomer.Phase.Entering; t += Time.deltaTime) yield return null;
        Check(customer.Order == grilled && customer.WaitingForFood, "A customer sits down and orders grilled rabbit");
        for (float t = 0; t < grilled.CookSeconds + 3 && service.Ready.Count == 0; t += Time.deltaTime) yield return null;
        Check(service.Ready.Count == 1 && game.Pantry.GetQuantity("rabbit_meat") == meat - 1, "The cook makes it from the pantry meat and puts it on the pass");
        service.TakeFromPass(); yield return null;
        Capture("Loop6_Tray.png");
        int coinsBefore = game.CurrentCoins;
        ((IInteractable)customer).Interact(Move.gameObject); yield return null;
        for (float t = 0; t < service.EatSeconds + 2 && service.Served == 0; t += Time.deltaTime) yield return null;
        Check(service.Served == 1 && game.CurrentCoins >= coinsBefore + grilled.Price - RestaurantEconomy.Cost(false), $"Served: the customer pays {game.CurrentCoins - coinsBefore} coins (price + tip - service cost)");
        Capture("Loop7_Served.png");
        service.StopService();
        for (float t = 0; t < 30 && service.State != ServiceState.Summary; t += Time.deltaTime) yield return null;
        yield return new WaitForSecondsRealtime(.3f);
        Capture("Loop8_Summary.png");
        service.CloseSummary(); yield return null;
        Check(service.State == ServiceState.Closed, "The shift ends with the summary and the restaurant closes");

        yield return WalkInto(Portal(ScenePortal.Destination.Hub));
        yield return AwaitScene("HubScene");
        {
            var hudBinder = FindAnyObjectByType<HudController>(); var dayClock = FindAnyObjectByType<HubTimeOfDay>(); var skip = hudBinder.TimeSkip;
            int today = dayClock.Day;
            dayClock.SetTestTime(today, 9.5f); yield return null;
            hudBinder.HuntingButton(MineDemo.VFX.HuntingHUDDisplay.Action.Clock).onClick.Invoke(); yield return null;
            Check(skip.IsOpen && Mathf.Approximately(skip.TargetHour, 15) && Move.GetComponent<PlayerInputController>().GameplayBlocked, $"Clicking the HUD clock at 09:30 offers a skip to 15:00 ({skip.Message?.Replace('\n', ' ')})");
            yield return new WaitForSecondsRealtime(.2f); Capture("Loop8b_TimeSkip.png"); yield return null;
            skip.Confirm();
            for (float t = 0; t < 3 && skip.Skipping; t += Time.unscaledDeltaTime) yield return null;
            Check(Mathf.Abs(dayClock.Hour - 15) < .05f && dayClock.Day == today && !Move.GetComponent<PlayerInputController>().GameplayBlocked, $"The skip jumps to 15:00 the same day ({dayClock.Hour:0.00}h, day {dayClock.Day})");
            skip.Open(); yield return null; skip.Confirm();
            for (float t = 0; t < 3 && skip.Skipping; t += Time.unscaledDeltaTime) yield return null;
            Check(Mathf.Abs(dayClock.Hour - 19) < .05f && dayClock.Day == today, $"From the afternoon the skip goes to 19:00 ({dayClock.Hour:0.00}h)");
            skip.Open(); yield return null;
            Check(skip.IsOpen && skip.TargetHour < 0 && skip.Message.Contains("ngủ"), "After 19:00 there is nothing to skip: the window says to sleep");
            skip.Cancel(); yield return null;
            dayClock.SetTestTime(today, 23.95f); yield return new WaitForSeconds(2.5f);
            Check(dayClock.Day == today && dayClock.Hour > 23.9f && dayClock.WaitingForSleep, $"The clock stops at 23:59: no new day without sleeping (day {dayClock.Day}, {dayClock.Hour:0.000}h)");
        }
        yield return WalkInto(Portal(ScenePortal.Destination.Home));
        yield return AwaitScene("HomeScene");
        Check(SceneManager.GetActiveScene().name == "HomeScene", "Home for the night");
        float tired = c.Stamina;
        var bed = FindAnyObjectByType<HomeBed>();
        bed.Interact(Move.gameObject); yield return null;
        Check(bed.ConfirmOpen, "The bed asks before sleeping");
        Capture("Loop9_Bed.png");
        bed.ConfirmSleep();
        for (float t = 0; t < 8 && !bed.Sleeping; t += Time.deltaTime) yield return null;
        yield return new WaitForSecondsRealtime(1.2f); Capture("Loop10_Morning.png");
        for (float t = 0; t < 8 && bed.Sleeping; t += Time.deltaTime) yield return null;
        Check(bed.Day == day + 1 && c.Stamina == c.MaxStamina && tired < c.MaxStamina, $"Sleeping ends day {day}: day {bed.Day} starts with full energy ({tired:0} → {c.Stamina:0})");
        yield return WalkInto(Portal(ScenePortal.Destination.Hub));
        yield return AwaitScene("HubScene");
        Check(FindAnyObjectByType<HubTimeOfDay>().Day == day + 1 && game.CurrentCoins > coinsStart, $"Back in the village on day {day + 1}, {game.CurrentCoins - coinsStart} coins richer");
        Capture("Loop11_NewDay.png");

        File.WriteAllLines(Path.Combine(output, "Loop.txt"), report);
        Application.Quit(failed == 0 ? 0 : 1);
    }

    static Vector2 ClearShot(Vector2 target, Transform player)
    {
        var filter = new ContactFilter2D { useTriggers = false }; var hits = new RaycastHit2D[4]; var overlap = new Collider2D[4];
        foreach (float range in new[] { 4.5f, 3.4f, 2.4f })
        foreach (var dir in new[] { Vector2.down, Vector2.left, Vector2.right, Vector2.up, new Vector2(.7f, -.7f), new Vector2(-.7f, -.7f), new Vector2(.7f, .7f), new Vector2(-.7f, .7f) })
        {
            var from = target + dir * range;
            if (WalkableSurface2D.FindAt(from) == null) continue;
            int o = Physics2D.OverlapCircle(from, .35f, filter, overlap);
            if (overlap.Take(o).Any(col => !col.transform.IsChildOf(player))) continue;
            int n = Physics2D.Linecast(from + new Vector2(0, .55f), target + new Vector2(0, .25f), filter, hits);
            if (hits.Take(n).All(h => h.collider.transform.IsChildOf(player))) return from;
        }
        return target + Vector2.down * 4.5f;
    }
}
