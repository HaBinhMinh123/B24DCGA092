using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.UI;
using MineDemo.World;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SaveRuntimeChecks : MonoBehaviour
{
    readonly List<string> report = new List<string>();
    int failed;
    string output;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Environment.GetCommandLineArgs().Contains("--save-check")) return;
        var g = new GameObject("Save Runtime Checks"); DontDestroyOnLoad(g); g.AddComponent<SaveRuntimeChecks>();
    }

    void Check(bool success, string label) { report.Add((success ? "PASS: " : "FAIL: ") + label); Debug.Log(report[report.Count - 1]); if (!success) failed++; }
    void Capture(string file) => ScreenCapture.CaptureScreenshot(Path.Combine(output, file));
    PlayerMovement Move => FindAnyObjectByType<PlayerMovement>();

    IEnumerator Until(Func<bool> done, float seconds) { for (float t = 0; t < seconds && !done(); t += Time.unscaledDeltaTime) yield return null; }

    IEnumerator Start()
    {
        output = Environment.GetCommandLineArgs().First(a => a.StartsWith("--village-output=")).Substring(17);
        Directory.CreateDirectory(output);
        Application.runInBackground = true;
        SaveGame.Delete();
        Check(SaveGame.Enabled && !File.Exists(SaveGame.FilePath), "With --save-path the check writes its own save file (" + SaveGame.FilePath + ")");

        yield return SceneManager.LoadSceneAsync("HubScene");
        yield return new WaitForSecondsRealtime(1f);
        Move.GetComponent<PlayerInputController>().enabled = false;
        var game = GameSession.Instance;
        var config = game.Configuration;
        game.CreditCoins(123);
        game.Storage.Add("rabbit_pelt", 4); game.HomeChest.Add("deer_hide", 2); game.Pantry.Add("rabbit_meat", 3);
        game.Inventory.Add(config.FindResource("wild_strawberry"), 5);
        game.Inventory.SelectHand(1);
        game.Upgrades.RestoreLevel(UpgradeKind.Knife, 3);
        game.Level.AddXp(260); game.Level.Spend(CharacterLevel.Attribute.Strength);
        var bow = config.FindResource("hunting_bow"); game.Wear.Use(bow, 3);
        game.Character.SetHealth(60); game.Character.SetStamina(40);
        game.TutorialStep = GameSession.IslandLesson.Complete;
        game.LearnRecipe("forest_greens_soup");
        foreach (var flag in new[] { ChapterOne.M1FirstShift, ChapterOne.M1Soup, ChapterOne.M1Dinner }) game.SetStoryFlag(flag);
        game.AddStoryCount(ChapterOne.M1Rabbit); game.AddStoryCount(ChapterOne.M1Rabbit);
        game.AddStoryCount(ChapterOne.M1DoneDay, 2); game.AddStoryCount("m02.bring.rabbit_meat", 3);
        game.AddStoryItem(MineDemo.Progression.StoryItems.LetterCopy);
        game.BoarDodgeDone = true;
        game.SetHubTimeForTesting(2 * FindAnyObjectByType<HubTimeOfDay>().DayDurationSeconds + 30);
        yield return null;
        var spot = new Vector2(4.5f, -6.5f);
        Move.transform.position = spot; Move.GetComponent<Rigidbody2D>().position = spot;
        yield return new WaitForFixedUpdate(); yield return null;
        int day = FindAnyObjectByType<HubTimeOfDay>().Day;
        var expect = new
        {
            coins = game.CurrentCoins, hub = game.HubElapsedSeconds, berries = game.Inventory.GetQuantity("wild_strawberry"),
            level = game.Level.Level, xp = game.Level.Xp, str = game.Level.Points(CharacterLevel.Attribute.Strength), unspent = game.Level.UnspentPoints,
            bowWear = game.Wear.Current(bow), health = game.Character.Health, stamina = game.Character.Stamina, held = game.Inventory.HeldSlot,
        };
        Check(SaveGame.Save() && File.Exists(SaveGame.FilePath), "Saving writes the save file");
        Check(SaveGame.TryRead(out var saved) && saved.scene == "HubScene" && saved.day == day && saved.coins == expect.coins && Vector2.Distance(new Vector2(saved.x, saved.y), spot) < .2f,
              $"The save holds the scene, day {day}, coins and the Player's spot");

        game.RestoreProgress(0, false, false, false);
        game.Storage.Clear(); game.HomeChest.Clear(); game.Pantry.Clear();
        game.Inventory.RestoreSlots(new CarriedInventory.SavedSlot[0], -1);
        game.Upgrades.RestoreLevel(UpgradeKind.Knife, 1);
        game.Level.Restore(1, 0, 0, null); game.Wear.RestoreUsed(null);
        game.Character.SetHealth(1); game.Character.SetStamina(1);
        game.TutorialStep = GameSession.IslandLesson.None;
        game.SetHubTimeForTesting(0);

        game.KnownRecipes.Remove("forest_greens_soup"); game.StoryFlags.Clear(); game.StoryCounters.Clear(); game.BoarDodgeDone = false;

        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return new WaitForSecondsRealtime(1.5f);
        var resume = FindAnyObjectByType<MainMenuContinue>();
        var view = FindAnyObjectByType<MineDemo.VFX.HunterMainMenuDisplay>();
        Check(resume != null && resume.Available && view.continueButton.gameObject.activeInHierarchy && resume.ShownSummary.Contains("Ngày " + day) && resume.ShownSummary.Contains("Làng"),
              "With a save the menu shows Tiếp tục with its day and place (" + resume?.ShownSummary + ")");
        Capture("Save_Menu.png");
        view.continueButton.onClick.Invoke();
        yield return Until(() => SceneManager.GetActiveScene().name == "HubScene" && !SceneTransition.IsLoading, 12);
        yield return new WaitForSecondsRealtime(1f);
        Capture("Save_Continued.png");
        Check(SceneManager.GetActiveScene().name == "HubScene" && Vector2.Distance(Move.transform.position, spot) < .5f,
              $"Tiếp tục loads the saved scene with the Player on the saved spot ({(Vector2)Move.transform.position})");
        Check(game.CurrentCoins == expect.coins && game.HubElapsedSeconds >= expect.hub && game.HubElapsedSeconds - expect.hub < 15 && FindAnyObjectByType<HubTimeOfDay>().Day == day,
              $"Coins and the day come back ({game.CurrentCoins} coins, day {FindAnyObjectByType<HubTimeOfDay>().Day})");
        Check(game.Storage.GetQuantity("rabbit_pelt") >= 4 && game.HomeChest.GetQuantity("deer_hide") == 2 && game.Pantry.GetQuantity("rabbit_meat") == 3,
              "Storage, the home chest and the restaurant pantry come back");
        Check(game.Inventory.GetQuantity("wild_strawberry") == expect.berries && game.Inventory.GetWeaponSlot(0)?.Resource == bow && game.Inventory.HeldSlot == expect.held,
              "The bag, the weapon slots and the weapon in hand come back");
        Check(game.ArrowsGiven && game.Inventory.GetQuantity("hunting_arrow") == GameSession.TutorialArrows,
              $"A save from before arrows existed gets {GameSession.TutorialArrows} arrows in the bag once ({game.Inventory.GetQuantity("hunting_arrow")})");
        Check(game.Upgrades.GetLevel(UpgradeKind.Knife) == 3 && game.Level.Level == expect.level && game.Level.Xp == expect.xp &&
              game.Level.Points(CharacterLevel.Attribute.Strength) == expect.str && game.Level.UnspentPoints == expect.unspent,
              $"Upgrades, level, XP and attribute points come back (Lv{game.Level.Level}, STR {game.Level.Points(CharacterLevel.Attribute.Strength)})");
        Check(game.Wear.Current(bow) == expect.bowWear && Mathf.Approximately(game.Character.Health, expect.health) && Mathf.Approximately(game.Character.Stamina, expect.stamina),
              $"Weapon wear, health and energy come back ({game.Character.Health:0}/{game.Character.Stamina:0})");
        Check(game.TutorialStep == GameSession.IslandLesson.Complete && FindAnyObjectByType<HarborArrival>()?.Playing != true,
              "A finished tutorial stays finished: no arrival cutscene on Tiếp tục");
        Check(game.KnowsRecipe("forest_greens_soup") && game.KnownRecipes.Count == GameSession.StarterRecipes.Length + 1 && game.StoryMilestone == 1 &&
              game.HasStoryFlag(ChapterOne.M1Soup) && game.HasStoryFlag(ChapterOne.M1Dinner) && game.StoryCount(ChapterOne.M1Rabbit) == 2 && game.BoarDodgeDone &&
              game.StoryCount(ChapterOne.M1DoneDay) == 2 && game.StoryCount("m02.bring.rabbit_meat") == 3 && game.StoryItems.Contains(MineDemo.Progression.StoryItems.LetterCopy),
              $"The story comes back: recipes taught ({game.KnownRecipes.Count}), checkpoints, counters, milestone {game.StoryMilestone} and the boar dodge");

        SaveGame.Delete();
        IEnumerator Go(string scene) { SceneTransition.TryLoad(scene); yield return Until(() => SceneManager.GetActiveScene().name == scene && !SceneTransition.IsLoading, 15); yield return new WaitForSecondsRealtime(.8f); }
        yield return Go("HomeScene");
        yield return Go("RestaurantScene");
        Check(!File.Exists(SaveGame.FilePath), "Walking into home or the restaurant does not save");
        yield return Go("HuntScene");
        Check(!File.Exists(SaveGame.FilePath), "Entering the forest does not save");
        yield return Go("HubScene");
        Check(SaveGame.TryRead(out var afterHunt) && afterHunt.scene == "HubScene", "Save point 1: back in the village after a hunt (" + afterHunt?.scene + ")");
        SaveGame.Delete();
        yield return Go("RestaurantScene");
        var service = FindAnyObjectByType<MineDemo.Restaurant.RestaurantService>(); var hud = FindAnyObjectByType<MineDemo.Restaurant.RestaurantHUD>();
        service.AutoSpawn = false; MineDemo.UI.TimeSkipUI.MoveClockTo(19); hud.OpenRestaurant(); yield return null;
        yield return Until(() => !hud.OpeningPlaying, 6);
        Check(service.State == MineDemo.Restaurant.ServiceState.Open && !File.Exists(SaveGame.FilePath), "Opening the restaurant does not save");
        service.StopService();
        yield return Until(() => service.State == MineDemo.Restaurant.ServiceState.Summary, 10);
        service.CloseSummary(); yield return null;
        Check(SaveGame.TryRead(out var afterShift) && afterShift.scene == "RestaurantScene", "Save point 2: the restaurant closes (" + afterShift?.scene + ")");
        SaveGame.Delete();
        yield return Go("HomeScene");
        game.TutorialStep = GameSession.IslandLesson.ShootBow;
        var bed = FindAnyObjectByType<HomeBed>(); int dayBefore = bed.Day;
        bed.WakeUp(dayBefore + 1); yield return null;
        Check(SaveGame.TryRead(out var morning) && morning.scene == "HomeScene" && morning.day == dayBefore + 1 && game.TutorialStep == GameSession.IslandLesson.Complete,
              $"Save point 3: after sleeping (day {morning?.day}); the first night also ends the tutorial ({game.TutorialStep})");

        File.WriteAllText(SaveGame.FilePath, "{ not json");
        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return new WaitForSecondsRealtime(1.2f);
        resume = FindAnyObjectByType<MainMenuContinue>(); view = FindAnyObjectByType<MineDemo.VFX.HunterMainMenuDisplay>();
        Check(resume != null && !resume.Available && !view.continueButton.gameObject.activeInHierarchy, "A broken save file hides Tiếp tục");
        SaveGame.Delete();

        yield return Go("HubScene");
        Check(SaveGame.Save() && File.Exists(SaveGame.FilePath), "A save exists before the new-game question");
        GameSession.StartOver();
        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return new WaitForSecondsRealtime(1.2f);
        view = FindAnyObjectByType<MineDemo.VFX.HunterMainMenuDisplay>();
        view.play.onClick.Invoke(); yield return new WaitForSecondsRealtime(.6f);
        var ask = ConfirmWindow.Current;
        Check(ask != null && ConfirmWindow.IsOpen && ask.Title == "CHƠI MỚI" && SceneManager.GetActiveScene().name == "MainMenuScene",
              "Chơi mới with a save opens Codex's confirm window: the old save will be deleted");
        Capture("Save_NewGameConfirm.png");
        ask.Cancel.onClick.Invoke(); yield return new WaitForSecondsRealtime(.6f);
        Check(!ConfirmWindow.IsOpen && File.Exists(SaveGame.FilePath) && SceneManager.GetActiveScene().name == "MainMenuScene", "Quay lại keeps the save and stays on the menu");
        view.play.onClick.Invoke(); yield return new WaitForSecondsRealtime(.6f);
        ConfirmWindow.Current.Confirm.onClick.Invoke();
        for (float w = 0; w < 12 && (SceneManager.GetActiveScene().name != "HubScene" || SceneTransition.IsLoading); w += Time.unscaledDeltaTime) yield return null;
        var fresh = GameSession.EnsureInstance();
        Check(SceneManager.GetActiveScene().name == "HubScene" && !File.Exists(SaveGame.FilePath) && fresh.TutorialStep != GameSession.IslandLesson.None && fresh.TutorialStep != GameSession.IslandLesson.Complete,
              $"Confirming Chơi mới deletes the old save and starts the first day ({fresh.TutorialStep})");
        Check(fresh.KnownRecipes.Count == GameSession.StarterRecipes.Length && GameSession.StarterRecipes.All(fresh.KnowsRecipe) && !fresh.KnowsRecipe("forest_greens_soup") &&
              fresh.StoryFlags.Count == 0 && fresh.StoryMilestone == 1 && !fresh.BoarDodgeDone,
              $"Chơi mới starts the story over: only the {GameSession.StarterRecipes.Length} starter dishes, milestone 1, no dodge learnt");

        File.WriteAllLines(Path.Combine(output, "Save.txt"), report);
        Application.Quit(failed == 0 ? 0 : 1);
    }
}
