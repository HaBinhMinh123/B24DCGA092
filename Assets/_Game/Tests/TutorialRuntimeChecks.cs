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
using Step = MineDemo.Progression.GameSession.IslandLesson;

public sealed class TutorialRuntimeChecks : MonoBehaviour
{
    readonly List<string> report = new List<string>();
    int failed;
    string output;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Environment.GetCommandLineArgs().Contains("--tutorial-check")) return;
        var g = new GameObject("Tutorial Runtime Checks"); DontDestroyOnLoad(g); g.AddComponent<TutorialRuntimeChecks>();
    }

    void Check(bool success, string label) { report.Add((success ? "PASS: " : "FAIL: ") + label); Debug.Log(report[report.Count - 1]); if (!success) failed++; }
    void Capture(string file)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(output, file));
        foreach (var s in MineDemo.UI.PixelFontApplier.Spilling) report.Add("INFO spill @" + file + ": " + s);
    }

    PlayerMovement Move => FindAnyObjectByType<PlayerMovement>();
    Rigidbody2D Body => Move.GetComponent<Rigidbody2D>();
    IslandTutorial Tutorial => FindAnyObjectByType<IslandTutorial>();
    GameSession Game => GameSession.Instance;
    Step Now => Game.TutorialStep;

    IEnumerator AwaitScene(string name)
    {
        float deadline = Time.realtimeSinceStartup + 15;
        while ((SceneManager.GetActiveScene().name != name || SceneTransition.IsLoading) && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSeconds(.6f);
        Move.GetComponent<PlayerInputController>().enabled = false;
    }

    IEnumerator Until(Func<bool> done, float seconds) { for (float t = 0; t < seconds && !done(); t += Time.unscaledDeltaTime) yield return null; }

    readonly List<string> heard = new List<string>();
    IEnumerator Listen(float wait = 8)
    {
        var t = Tutorial;
        yield return Until(() => t.Talking, wait);
        if (!t.Talking) yield break;
        yield return Until(() => t.TalkLine != null || !t.Talking, 3);
        for (int i = 0; i < 8 && t.Talking && t.TalkLine != null; i++)
        {
            string line = t.TalkLine;
            heard.Add(line);
            yield return new WaitForSecondsRealtime(.25f);
            t.ContinueDialogue();
            for (float w = 0; w < 2 && t.Talking && t.TalkLine == line; w += Time.unscaledDeltaTime) yield return null;
        }
        yield return Until(() => !t.Talking, 3);
        yield return null; yield return null;
    }

    IEnumerator FollowElder(float seconds)
    {
        var t = Tutorial;
        for (float s = 0; s < seconds && !t.EscortDone; s += .25f)
        {
            Body.position = (Vector2)t.guide.position + new Vector2(-1f, -.3f); Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(.25f);
        }
        Body.position = (Vector2)t.guide.position + new Vector2(-1f, -.3f); Body.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(.3f);
    }

    float exitX = float.NaN;
    IEnumerator WalkOut(Vector2 start, Vector2 dir)
    {
        var move = Move; var body = Body; exitX = float.NaN;
        move.ClearInput(); body.position = start; body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate(); yield return null;
        move.SetMoveInput(dir);
        var book = FindAnyObjectByType<HuntReturnReport>();
        bool Stopped() => SceneTransition.IsLoading || book != null && book.Showing;
        for (float t = 0; t < 14 && !Stopped(); t += Time.deltaTime) yield return null;
        if (Stopped()) exitX = body.position.x;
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

    IEnumerator IntoForest()
    {
        yield return WalkOut(new Vector2(-55f, Portal(ScenePortal.Destination.Hunt).transform.position.y), Vector2.left);
        yield return AwaitScene("HuntScene");
        yield return new WaitForSecondsRealtime(.4f);
    }
    IEnumerator OutOfForest()
    {
        var book = FindAnyObjectByType<HuntReturnReport>();
        yield return Until(() => SceneTransition.IsLoading || book != null && book.Showing, 4);
        if (book != null && book.Showing) { yield return new WaitForSecondsRealtime(1f); book.Report.Close(); }
        yield return AwaitScene("HubScene");
        var hubBook = FindAnyObjectByType<HuntReturnReport>();
        if (hubBook != null && hubBook.Showing) { yield return new WaitForSecondsRealtime(.5f); hubBook.Report.Close(); yield return new WaitForSecondsRealtime(.3f); }
    }
    IEnumerator ExitForest()
    {
        var exit = Portal(ScenePortal.Destination.Hub);
        yield return WalkOut(new Vector2(3f, exit.transform.position.y), Vector2.right);
        yield return OutOfForest();
    }

    ScenePortal Portal(ScenePortal.Destination d) =>
        FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).Where(p => p.Target == d).OrderBy(p => p.InteractionPrompt != null ? 1 : 0).First();

    IEnumerator Face(object wanted, Vector2 target)
    {
        var interaction = Move.GetComponent<PlayerInteraction>();
        foreach (float d in new[] { .75f, .55f, 1f })
        foreach (var dir in new[] { Vector2.up, Vector2.right, Vector2.left, Vector2.down })
        {
            if (ReferenceEquals(interaction.GetCurrentTarget(), wanted)) yield break;
            Body.position = target - dir * d; Body.linearVelocity = Vector2.zero;
            Move.SetMoveInput(dir); yield return new WaitForFixedUpdate(); Move.ClearInput(); yield return null;
        }
    }

    bool PanelOnScreen()
    {
        var r = Tutorial.Panel; if (r == null || !r.gameObject.activeInHierarchy) return false;
        var c = new Vector3[4]; r.GetWorldCorners(c);
        return c[0].x >= -1 && c[0].y >= -1 && c[2].x <= Screen.width + 1 && c[2].y <= Screen.height + 1;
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

        var game = GameSession.EnsureInstance();
        game.RequestIslandTutorial();
        var inv = game.Inventory;
        Check(Now == Step.Arrival && inv.GetWeaponSlot(0) == null && inv.GetWeaponSlot(1) == null && inv.GetWeaponSlot(2) == null &&
              game.HomeChest.GetQuantity("hunting_bow") == 1 && game.HomeChest.GetQuantity("hunting_knife") == 1 && game.HomeChest.GetQuantity("hunting_sword") == 1 &&
              game.HomeChest.GetQuantity("hunting_arrow") == 10 && inv.GetQuantity("hunting_arrow") == 0,
              "A tutorial game starts with bow, knife, sword and 10 arrows in the home chest and empty weapon slots");

        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return new WaitForSecondsRealtime(1.5f);
        var menuView = FindAnyObjectByType<MineDemo.VFX.HunterMainMenuDisplay>();
        Check(menuView != null && menuView.play.isActiveAndEnabled && !menuView.continueButton.gameObject.activeInHierarchy && menuView.GetComponent<MainMenuUI>() != null &&
              FindObjectsByType<MainMenuUI>(FindObjectsSortMode.None).Length == 1,
              "The game opens on Codex's hunter main menu (Chơi mới, Cài đặt, Thoát; no Tiếp tục without a save)");
        Capture("Tutorial00_Menu.png");
        menuView.play.onClick.Invoke();
        GameObject loadingShown = null;
        for (float w = 0; w < 8 && SceneManager.GetActiveScene().name != "HubScene"; w += Time.unscaledDeltaTime)
        {
            var screen = SceneTransitionCurtain.Instance != null ? SceneTransitionCurtain.Instance.LoadingScreen : null;
            if (screen != null && loadingShown == null && SceneTransitionCurtain.Instance.Opacity > .95f) { loadingShown = screen; Capture("Tutorial00b_Loading.png"); }
            yield return null;
        }
        Check(loadingShown != null && loadingShown.name.Contains("Homecoming") && SceneManager.GetActiveScene().name == "HubScene",
              "Chơi mới goes through Codex's loading screen into the village (" + (loadingShown != null ? loadingShown.name : "none") + ")");
        yield return new WaitForSecondsRealtime(1.5f);
        {
            var film = OpeningFilm.Current;
            Check(film != null && film.Playing && film.ShotName.Contains("RainyNightBaby") && film.ShotCamera != null && film.ShotCamera.enabled &&
                  MineDemo.Audio.GameAudio.Ambience == OpeningFilm.Music && FindAnyObjectByType<HarborArrival>()?.Playing != true,
                  $"A new game opens on the film: the rainy night shot first, with the opening music ({film?.ShotName}, {MineDemo.Audio.GameAudio.Ambience})");
            Capture("Tutorial00c_FilmRain.png");
            for (int guard = 0; guard < 12 && film != null && !film.ShotName.Contains("ChildhoodArchery"); guard++)
            { int was = film.ShotIndex; film.Next(); yield return Until(() => film == null || film.ShotIndex != was, 3); }
            yield return new WaitForSecondsRealtime(1.6f);
            Check(film != null && film.ShotName.Contains("ChildhoodArchery") && film.Caption.Contains("bắn cung") && film.LastVoice == "Npc/ElderTalk",
                  $"Space moves to the next shot: childhood archery with its line and the grandfather's voice ({film?.ShotName}: '{film?.Caption}', {film?.LastVoice})");
            Capture("Tutorial00d_FilmArchery.png");
            for (int guard = 0; guard < 12 && film != null && !film.ShotName.Contains("InvitationLetter"); guard++)
            { int was = film.ShotIndex; film.Next(); yield return Until(() => film == null || film.ShotIndex != was, 3); }
            film.SpeedForChecks = 6; int voices = film.VoicesPlayed;
            yield return Until(() => film == null || film.ShotTime > 13.5f, 6);
            film.SpeedForChecks = 1; yield return new WaitForSecondsRealtime(.3f);
            Check(film != null && film.VoicesPlayed > voices && film.LastVoice == "Npc/ElderTalk",
                  $"In the letter shot the grandfather's speech bubble comes with his voice ({film?.VoicesPlayed - voices} voices, {film?.LastVoice})");
            Capture("Tutorial00e_FilmLetter.png");
            film.Skip();
            yield return Until(() => OpeningFilm.Current == null || !OpeningFilm.Current.Playing, 3);
            Check(film == null || film.Skipped, "Esc skips the rest of the film");
        }
        yield return Until(() => FindAnyObjectByType<HarborArrival>()?.Playing == true, 5);
        yield return new WaitForSecondsRealtime(1.5f);
        var harbor = FindAnyObjectByType<HarborArrival>();
        Check(MineDemo.Audio.GameAudio.Ambience == "Ambience/Hub", "After the film the village sounds come back (" + MineDemo.Audio.GameAudio.Ambience + ")");
        var cam = FindAnyObjectByType<CameraFollow>();
        float wideSize = Camera.main.orthographicSize;
        Check(harbor != null && harbor.Playing && cam.Target != Move.transform && FindAnyObjectByType<MineDemo.VFX.IslandArrivalCinematic>() == null &&
              harbor.bowStand != null && Vector2.Distance(Move.transform.position, harbor.bowStand.position) < .3f && Move.GetComponentInChildren<SpriteRenderer>().enabled && harbor.ship.position.x > harbor.mooredPosition.x + 3,
              $"The arrival plays in the village: the merchant ship, seen side-on, sails in from the open sea in a wide shot with the Player at the bow (camera {wideSize:0.0})");
        Check(harbor.Companion != null && harbor.Companion.name == "Grandmother" && Vector2.Distance(harbor.Companion.position, harbor.bowStand.position) < 1.2f,
              $"The grandmother rides in on the bow beside the Player ({(harbor.Companion != null ? (Vector2)harbor.Companion.position : Vector2.zero)} vs bow {(Vector2)harbor.bowStand.position})");
        Capture("Tutorial01_Arrival.png");
        Time.timeScale = 4;
        yield return Until(() => !harbor.Playing || harbor.Progress > .62f, 20);
        Time.timeScale = 1;
        yield return new WaitForSecondsRealtime(.6f);
        Check(harbor.Playing && Vector2.Distance(harbor.ship.position, harbor.mooredPosition) < .2f && cam.Target == Move.transform && Camera.main.orthographicSize < wideSize / 1.6f,
              $"The ship moors at the pier and the Player walks off it (Player x {Move.transform.position.x:0.0}, pier end {harbor.boarding.position.x:0.0})");
        Check(harbor.Companion != null && Vector2.Distance(harbor.Companion.position, Move.transform.position) < 1.4f,
              $"The grandmother steps off with the Player and walks the pier at their side ({(harbor.Companion != null ? Vector2.Distance(harbor.Companion.position, Move.transform.position) : -1):0.0} m)");
        Capture("Tutorial01b_Pier.png");
        Time.timeScale = 4;
        yield return Until(() => GameObject.Find("Grandparents Reunion") != null || Now == Step.Movement, 20);
        Time.timeScale = 1;
        {
            var hug = GameObject.Find("Grandparents Reunion");
            var tu = Tutorial;
            yield return new WaitForSecondsRealtime(1.8f);
            Capture("Tutorial01c_Reunion.png");
            Check(hug != null && tu.ReunionPlaying && tu.Grandmother != null && tu.Grandmother.GetComponentsInChildren<SpriteRenderer>().All(r => !r.enabled) &&
                  Vector2.Distance(hug.transform.position, Move.transform.position) < 3.5f,
                  "Ashore the grandfather and the grandmother hug (Codex's reunion), near the Player");
        }
        Time.timeScale = 4;
        yield return Until(() => Now == Step.Movement, 20);
        Time.timeScale = 1;
        Check(Vector2.Distance(Move.transform.position, harbor.LandingPoint) < 1.2f, $"The walk ends ashore at the pier foot ({(Vector2)Move.transform.position} vs {(Vector2)harbor.LandingPoint})");
        Check(Tutorial.ReunionPlayed && Tutorial.Grandmother != null && Tutorial.Grandmother.GetComponentsInChildren<SpriteRenderer>().Any(r => r.enabled) &&
              GameObject.Find("Grandparents Reunion") == null && Tutorial.guide.gameObject.activeSelf && Vector2.Distance(Tutorial.Grandmother.transform.position, Tutorial.guide.position) < 2f,
              "After the hug they step apart: the grandmother stands beside the grandfather, who then greets the Player");
        Vector2 grandmaAfterHug = Tutorial.Grandmother != null ? (Vector2)Tutorial.Grandmother.transform.position : Vector2.zero;
        yield return new WaitForSecondsRealtime(.8f);
        Move.GetComponent<PlayerInputController>().enabled = false;
        var t = Tutorial;
        heard.Clear(); yield return Listen();
        Check(heard.Any(l => l.Contains("Đi theo ông")), "Ashore the elder greets the Player and asks to follow him (" + heard.FirstOrDefault() + ")");
        Check(heard.Any(l => l.Contains("NGỌC LỤC")) && GameSession.Instance.StoryItems.Contains(StoryItems.Jade) && heard.FindIndex(l => l.Contains("NGỌC LỤC")) < heard.FindIndex(l => l.Contains("Đi theo ông")),
              "Between his two lines the elder hands over his jade (gift reveal), kept as an event item (" + string.Join(" / ", heard) + ")");
        Check(Now == Step.Movement && t.Objective.StartsWith("Theo ông lão") && t.Objective.Contains("W A S D") && t.guide.gameObject.activeSelf && PanelOnScreen(),
              "Then the guide panel says: follow the elder, W A S D to move (" + t.Objective.Replace('\n', ' ') + ")");
        Capture("Tutorial02_Move.png");
        {
            var atlas = FindAnyObjectByType<MineDemo.UI.WorldAtlasUI>();
            var names = atlas != null ? atlas.Pins.Select(p => p.pin.name).ToArray() : new string[0];
            Check(atlas != null && new[] { "Nhà", "Nhà hàng", "Thợ rèn", "Lái buôn", "Bìa rừng", "Bến cảng" }.All(n => names.Contains("Pin " + n)),
                  "The village atlas names the house, restaurant, blacksmith, merchant, forest gate and harbor (" + string.Join(", ", names) + ")");
            var live = FindAnyObjectByType<HudController>()?.Live;
            Check(live != null && live.Window.Contains(Move.transform.position) && live.PinCount >= 5,
                  "The HUD minimap follows the Player in the village with the landmark pins (" + (live != null ? live.PinCount : 0) + ")");
            if (atlas != null)
            {
                atlas.Open(); yield return new WaitForSecondsRealtime(.6f);
                Capture("Tutorial02b_VillageAtlas.png");
                atlas.Close(); yield return new WaitForSecondsRealtime(.6f);
            }
        }
        {
            Rect R(Transform x) { var c = new Vector3[4]; ((RectTransform)x).GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
            var hudBinder = FindAnyObjectByType<HudController>();
            var journal = FindAnyObjectByType<CharacterHud>()?.transform.Find("Quest Journal");
            var plate = hudBinder != null ? hudBinder.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(x => x.name == "MapAndResources") : null;
            var guideRect = R(t.Panel);
            var above = hudBinder != null ? hudBinder.GetComponentsInChildren<RectTransform>(true)
                .Where(x => x.gameObject.activeInHierarchy && x.GetComponent<UnityEngine.UI.Image>() != null && journal != null && !x.IsChildOf(journal))
                .Select(R).Where(r => r.width < 80 && r.height < 80 && r.xMin < R(journal).xMax && r.yMin > R(journal).yMax - 40 && r.yMin < R(journal).yMax + 30).ToArray() : new Rect[0];
            Check(journal != null && plate != null && !guideRect.Overlaps(R(journal)) && !guideRect.Overlaps(R(plate)) && guideRect.xMax < R(plate).xMin - 8,
                  $"The guide panel sits at the top between the HUD cards without touching them (panel {guideRect}, plate {(plate != null ? R(plate) : Rect.zero)})");
            Check(journal != null && above.All(r => !r.Overlaps(R(journal))), $"The quest journal sits below the icons under the vitals card ({above.Length} icons checked)");
            {
                var huntView = hudBinder.Hunting;
                var crest = huntView.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(x => x.name == "Guide crest");
                var slotO = huntView.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(x => x.name == "Shortcut O");
                var slotF1 = hudBinder.GuideSlot;
                var frame = huntView.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(x => x.name == "Hunter leather frame");
                float px = huntView.transform.lossyScale.y;
                Rect cr = slotF1 != null ? R(slotF1) : default, oRect = slotO != null ? R(slotO) : default, jr = R(journal), fr = frame != null ? R(frame) : default, pr = R(huntView.transform.Find("MapAndResources") ?? plate);
                string f1Key = slotF1 != null ? slotF1.Find("Keycap/Binding")?.GetComponent<TMPro.TMP_Text>()?.text : null;
                Check(slotF1 != null && slotF1.parent.name == "Shortcuts" && Mathf.Abs(cr.xMin - oRect.xMax - 10 * px) < 2 * px && Mathf.Abs(cr.center.y - oRect.center.y) < 1 &&
                      Mathf.Abs(cr.width - oRect.width) < 1 && f1Key == "F1" && slotF1.Find("Icon")?.GetComponent<UnityEngine.UI.Image>()?.sprite != null && (crest == null || !crest.gameObject.activeInHierarchy),
                      $"F1 is a fifth dock cell after I / T / M / O, in the same frame with its key under it ({cr}, O {oRect}, key {f1Key}; old crest hidden)");
                var keys = huntView.GetComponentsInChildren<TMPro.TMP_Text>(true).Where(x => x.name == "Binding" && x.transform.IsChildOf(slotO != null ? slotO.parent : huntView.transform)).ToArray();
                Check(keys.Length == 5 && keys.All(k => Mathf.Abs(k.fontSize - MineDemo.UI.HudController.KeyLetterSize) < .1f && k.textWrappingMode == TMPro.TextWrappingModes.NoWrap) &&
                      new[] { "I", "T", "M", "O", "F1" }.All(l => keys.Any(k => k.text == l)),
                      $"The dock's key letters are drawn large and sharp ({string.Join(" ", keys.Select(k => k.text + "@" + k.fontSize))})");
                Check(hudBinder.JournalPlaced && jr.yMax < fr.yMin && fr.yMin - jr.yMax < 16 * px,
                      $"The quest journal moved up right under the vitals card ({fr.yMin - jr.yMax:0} px gap)");
                Check(Screen.width - pr.xMax < 10 * px && Screen.height - pr.yMax < 8 * px && pr.width < 440 * px * .9f,
                      $"The gold / map plate is a little smaller, close to the top-right corner (plate {pr})");
            }
        }
        Move.SetMoveInput(Vector2.right); yield return Until(() => Now == Step.FollowGuide, 4); Move.ClearInput();
        Check(Now == Step.FollowGuide, "Walking a few steps finishes the W A S D lesson");
        Vector3 startElder = t.guide.position;
        Body.position = (Vector2)t.guide.position + new Vector2(-1, -.3f); yield return new WaitForSeconds(1.2f);
        Check(Vector2.Distance(t.guide.position, startElder) > .5f, "The elder walks on ahead when the Player is near");
        Check(t.ElderLook != null && t.ElderLook.gameObject.activeInHierarchy && t.ElderLook.CurrentPose == MineDemo.VFX.GrandfatherChefVisualDisplay.Pose.Walk && !t.guide.GetComponent<SpriteRenderer>().enabled,
              "The elder is Codex's grandfather, walking with his own walk cycle (" + t.ElderLook?.CurrentPose + " " + t.ElderLook?.Facing + ")");
        Capture("Tutorial02c_ElderWalk.png");
        Check(t.Grandmother != null && (!t.Grandmother.activeSelf || Vector2.Distance(t.Grandmother.transform.position, grandmaAfterHug) < .1f) && Vector2.Distance(t.guide.position, grandmaAfterHug) > 1f,
              $"In the village the grandmother does not follow the grandfather ({(t.Grandmother != null && t.Grandmother.activeSelf ? Vector2.Distance(t.Grandmother.transform.position, grandmaAfterHug).ToString("0.0") + " m from where the hug ended" : "gone from view")})");
        Body.position = (Vector2)t.guide.position + new Vector2(-8, 0); yield return new WaitForSeconds(.3f);
        Vector3 waitAt = t.guide.position; yield return new WaitForSeconds(.8f);
        Check(t.GuideWaiting && Vector2.Distance(t.guide.position, waitAt) < .05f && t.Objective.Contains("chờ"), "Falling behind, the elder stops and waits");
        {
            Vector2 toGoal = ((Vector2)t.EscortTarget - (Body.position + new Vector2(0, .55f))).normalized;
            Check(t.ArrowShown && Vector2.Dot(t.ArrowDirection, toGoal) > .95f, $"An arrow beside the Player points to where the elder is going (dot {Vector2.Dot(t.ArrowDirection, toGoal):0.00})");
            Check(!t.DoorOpen(ScenePortal.Destination.Home) && !t.DoorOpen(ScenePortal.Destination.Restaurant), "Before the elder's story no door opens");
            Capture("Tutorial02d_Arrow.png");
        }
        Body.position = (Vector2)t.EscortTarget + new Vector2(0, -.8f); Body.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(.4f);
        Check(t.ElderCaughtUp && t.EscortDone && Vector2.Distance(t.guide.position, Body.position) < 2f,
              $"The Player gets there first: the elder appears beside them ({Vector2.Distance(t.guide.position, Body.position):0.0} away)");
        Check(t.EscortDone, "The elder reaches the house door");
        yield return Listen();
        Check(game.TutorialIntroDone && heard.Any(l => l.Contains("Đảo Sương")), "At the door the elder tells about the island (" + heard.FirstOrDefault() + ")");
        Check(t.Objective.StartsWith("Vào nhà"), "Then the panel says to go inside");
        yield return Until(() => !t.guide.gameObject.activeSelf, 5);
        Check(!t.guide.gameObject.activeSelf && t.Objective.Contains("đã vào nhà"), "The elder goes into the house first, the Player follows");

        yield return WalkInto(Portal(ScenePortal.Destination.Home));
        yield return AwaitScene("HomeScene");
        t = Tutorial; heard.Clear();
        int elderVoice = MineDemo.Audio.GameAudio.PlayCount("Npc/ElderTalk");
        yield return Until(() => t.Talking, 6);
        yield return new WaitForSecondsRealtime(.3f);
        Capture("Tutorial03_HomeTalk.png");
        Check(MineDemo.Audio.GameAudio.Ambience == "Ambience/Home" && MineDemo.Audio.GameAudio.AmbiencePlaying, "At home a soft, gentle tune plays (" + MineDemo.Audio.GameAudio.Ambience + ")");
        {
            var cookLook = t.Grandmother != null ? t.Grandmother.GetComponentInChildren<MineDemo.VFX.GrandmotherCookVisualDisplay>() : null;
            var stove = FindAnyObjectByType<HomeKitchen>();
            Check(cookLook != null && cookLook.Cooking && stove != null && Vector2.Distance(t.Grandmother.transform.position, stove.transform.position) < 2.5f,
                  "At home the grandmother cooks at the stove while the grandfather shows the room");
        }
        yield return Listen();
        Check(Now == Step.TakeSupplies && heard.Any(l => l.Contains("rương")), "Inside, the elder shows the room and the chest");
        Check(MineDemo.Audio.GameAudio.PlayCount("Npc/ElderTalk") > elderVoice, "The grandfather's lines come with his own low, old voice (Npc/ElderTalk: " + (MineDemo.Audio.GameAudio.PlayCount("Npc/ElderTalk") - elderVoice) + ")");
        Check(t.Objective.StartsWith("Mở rương đồ") && t.Objective.Contains("F"), "The panel says: open the chest with F");
        Check(HomeBed.SleepGate != null && !HomeBed.SleepGate() && !t.DoorOpen(ScenePortal.Destination.Hub), "Mid-lesson the bed and the door wait: the kit first");
        var chest = FindObjectsByType<StorageChest>(FindObjectsSortMode.None).First(s => s.Type == StorageChest.Kind.Home);
        var chestUI = FindAnyObjectByType<ChestUI>();
        chest.Interact(Move.gameObject); yield return null; yield return null;
        Check(chestUI.IsOpen && t.Objective.StartsWith("Lấy đồ trong rương"), "With the chest open the panel says to drag the weapons into the bag");
        yield return new WaitForSecondsRealtime(.6f);
        {
            var c = new Vector3[4]; if (t.HintRect != null) t.HintRect.GetWorldCorners(c);
            Check(t.HintShown && !t.Panel.gameObject.activeSelf && c[0].y >= 0 && c[2].y < Screen.height * .14f && c[0].x >= 0 && c[2].x <= Screen.width,
                  $"With a window open the big panel gives way to Codex's slim hint bar along the bottom edge (y {c[0].y:0}–{c[2].y:0})");
        }
        Capture("Tutorial04_Chest.png");
        var bowItem = game.Configuration.FindResource("hunting_bow"); var knife = game.Configuration.FindResource("hunting_knife"); var sword = game.Configuration.FindResource("hunting_sword");
        chestUI.Withdraw(bowItem); yield return null;
        Check(Now == Step.TakeSupplies, "Only the bow taken: the lesson waits for the knife too");
        chestUI.Withdraw(knife); chestUI.Withdraw(sword); yield return null; yield return null;
        Check(Now == Step.TakeSupplies && t.Objective.Contains("· Tên"), "Bow and knife without the arrows: the lesson waits for the arrows (" + t.Objective.Replace('\n', ' ') + ")");
        chestUI.Withdraw(game.Configuration.FindResource("hunting_arrow")); yield return null; yield return null;
        Check(Now == Step.EquipGear && inv.GetQuantity("hunting_bow") == 1 && inv.GetQuantity("hunting_knife") == 1 && inv.GetQuantity("hunting_arrow") == 10,
              "Bow, knife and the 10 arrows in the bag (one stack): next, equip them");
        chestUI.Close(); yield return null; yield return null;
        Check(t.Objective.StartsWith("Mở hành trang") && t.Objective.Contains("I"), "The panel says: press I to open the equipment window");
        var backpack = FindAnyObjectByType<BackpackUI>(FindObjectsInactive.Include);
        backpack.SetOpen(true); yield return null; yield return null;
        Check(backpack.IsOpen && t.Objective.StartsWith("Trang bị vũ khí"), "With the window open the panel says to drag the bow into its slot");
        Capture("Tutorial05_Equip.png");
        int Slot(MineDemo.Mining.ResourceDefinition r) { for (int i = 0; i < inv.Capacity; i++) if (inv.GetSlot(i)?.Resource == r) return i; return -1; }
        int b = Slot(bowItem); inv.TryMove(SlotArea.Bag, b, SlotArea.Weapon, 0, inv.GetSlot(b), out _); yield return null;
        Check(Now == Step.EquipGear && t.Objective.Contains("Dao"), "Bow equipped: the panel moves on to the knife");
        int k = Slot(knife); inv.TryMove(SlotArea.Bag, k, SlotArea.Weapon, 1, inv.GetSlot(k), out _); yield return null;
        heard.Clear(); yield return Listen();
        Check(Now == Step.GoToHunt && !backpack.IsOpen && heard.Any(l => l.Contains("rừng")), "Bow and knife equipped: the elder says to follow him to the forest");
        Check(t.guide.gameObject.activeSelf && t.Objective.StartsWith("Theo ông lão"), "The elder sets off for the door first (" + t.Objective.Split('\n')[0] + ")");
        yield return Until(() => !t.guide.gameObject.activeSelf, 10);
        Check(!t.guide.gameObject.activeSelf && t.Objective.Contains("đã ra ngoài"), "The elder walks out of the house ahead of the Player");

        yield return WalkInto(Portal(ScenePortal.Destination.Hub));
        yield return AwaitScene("HubScene");
        t = Tutorial;
        Check(t.guide.gameObject.activeSelf && t.Objective.StartsWith("Ra bìa rừng"), "Out of the house the elder waits to lead the way to the forest");
        var gate = Portal(ScenePortal.Destination.Hunt);
        yield return null;
        Check(t.ArrowShown && t.DoorOpen(ScenePortal.Destination.Hunt) && !t.DoorOpen(ScenePortal.Destination.Restaurant) && !t.DoorOpen(ScenePortal.Destination.Home),
              "On the way to the forest the arrow shows the way and only the forest gate opens");
        {
            var route = new List<Vector2> { t.guide.position }; route.AddRange(t.EscortPath.Select(p => (Vector2)p));
            int samples = 0, outside = 0, road = 0; var grass = new List<string>();
            for (int i = 0; i + 1 < route.Count; i++)
                for (float s = 0, len = Vector2.Distance(route[i], route[i + 1]); s < len; s += .5f)
                {
                    var p = Vector2.Lerp(route[i], route[i + 1], s / len); samples++;
                    if (WalkableSurface2D.FindAt(p) == null && Vector2.Distance(p, gate.transform.position) > 2.5f) outside++;
                    if (t.OnRoad(p)) road++; else if (grass.Count == 0 || grass[grass.Count - 1] != $"({p.x:0},{p.y:0})") grass.Add($"({p.x:0},{p.y:0})");
                }
            Check(samples > 20 && outside == 0 && road >= samples * .85f,
                  $"The elder's way to the forest stays where the Player can walk and follows the dirt roads ({road}/{samples} on the road, {outside} outside; grass at {string.Join(" ", grass)})");
        }
        yield return FollowElder(60);
        Check(t.EscortDone && Vector2.Distance(t.guide.position, gate.transform.position) < 3.5f,
              $"The elder walks the village roads to the forest gate ({Vector2.Distance(t.guide.position, gate.transform.position):0.0} from it)");
        Capture("Tutorial06_ForestGate.png");
        yield return Until(() => !t.guide.gameObject.activeSelf, 5);
        Check(!t.guide.gameObject.activeSelf && t.Objective.Contains("đã vào rừng"), "The elder goes into the forest first");
        yield return WalkOut(new Vector2(-55f, gate.transform.position.y), Vector2.left);
        yield return AwaitScene("HuntScene");

        t = Tutorial;
        heard.Clear(); yield return Listen();
        Check(t.guide != null && t.guide.gameObject.activeSelf && Vector2.Distance(t.guide.position, Body.position) < 3f && heard.Any(l => l.Contains("chuột phải")) && heard.Any(l => l.Contains("xẻ thịt")),
              "In the forest the elder is beside the Player and explains shooting and butchering (" + heard.FirstOrDefault() + ")");
        Check(Now == Step.ShootBow && t.Objective.StartsWith("Bắn cung"), "In the forest the first lesson is the bow");
        inv.SelectHand(0); yield return null; yield return null;
        Check(t.Objective.Contains("chuột phải"), "Bow in hand: aim with the mouse, right click to shoot");
        Capture("Tutorial07_Bow.png");
        var bow = Move.GetComponent<HuntingBow>(); var butcher = FindAnyObjectByType<ButcherTiming>(); var interaction = Move.GetComponent<PlayerInteraction>();
        var rabbit = FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None).Where(a => a.Meat != null && a.Meat.Id == "rabbit_meat" && !a.name.Contains("Highland"))
            .OrderBy(a => Vector2.Distance(a.transform.position, Body.position)).First();
        for (int shots = 0; !rabbit.IsDead && shots < 12; shots++)
        {
            Body.position = (Vector2)rabbit.transform.position + Vector2.down * 3f; Body.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
            bow.Fire((Vector2)rabbit.transform.position + new Vector2(0, .3f) - ((Vector2)Move.transform.position + new Vector2(0, .55f)));
            yield return new WaitForSeconds(bow.CooldownSeconds + .05f);
        }
        yield return new WaitForSeconds(.4f);
        Check(Now == Step.Butcher && t.CardShown == "Visual_FirstButcher", "A rabbit down: the butcher lesson with Codex's first-butcher card");
        inv.SelectHand(1); yield return Face(rabbit, rabbit.transform.position);
        Capture("Tutorial08_Butcher.png");
        interaction.TryInteract(); yield return null;
        yield return new WaitForSeconds(butcher.CutDuration + .3f);
        butcher.ConfirmAt(butcher.PointFor(MineDemo.Mining.CutTiming.Grade.Perfect)); yield return null;
        yield return new WaitForSecondsRealtime(1.8f);
        Check(Now == Step.PickBerries, "Meat in the bag: the berry lesson is next");
        {
            heard.Clear(); yield return Listen();
            var statsUI = FindAnyObjectByType<CharacterStatsUI>(FindObjectsInactive.Include);
            yield return new WaitForSecondsRealtime(.6f);
            Check(game.Level.Level == 2 && game.Level.UnspentPoints == 1 && heard.Any(l => l.Contains("lên cấp")) && statsUI != null && statsUI.ShowingStats &&
                  t.LevelLessonRunning && t.Objective.StartsWith("Cộng điểm"),
                  $"First carcass butchered: level {game.Level.Level} at once, the elder explains the points and the stats page opens ({t.Objective.Split('\n')[0]})");
            Capture("Tutorial08b_LevelUp.png");
            Check(!t.DoorOpen(ScenePortal.Destination.Hub), "With the point unspent no door opens");
            statsUI.SetOpen(false); yield return new WaitForSecondsRealtime(1.2f);
            Check(statsUI.ShowingStats && t.LevelLessonRunning && game.Level.UnspentPoints == 1, "Closing the stats page before spending the point opens it again");
            statsUI.Spend(CharacterLevel.Attribute.Strength); yield return null; yield return null;
            yield return new WaitForSecondsRealtime(1f);
            Check(game.LevelLessonDone && !t.LevelLessonRunning && game.Level.UnspentPoints == 0 && !statsUI.ShowingStats && t.Objective.StartsWith("Hái quả") && t.CardShown == "Visual_FirstPickup",
                  "The point spent: the stats page closes and the berry lesson goes on with Codex's pickup card (" + t.Objective.Split('\n')[0] + ")");
        }
        var plant = FindObjectsByType<HarvestablePlant>(FindObjectsSortMode.None).Where(p => p.Ready && !p.name.Contains("Highland")).OrderBy(p => Vector2.Distance(p.transform.position, Body.position)).First();
        yield return Face(plant, plant.transform.position);
        Capture("Tutorial09_Berries.png");
        interaction.TryInteract(); yield return new WaitForSeconds(plant.HarvestSeconds + .5f);
        heard.Clear();
        yield return Until(() => t.Talking, 4);
        Check(Now == Step.WeightAndTime && t.CardShown == "Visual_FirstStamina", "Something picked: the elder's advice with Codex's stamina card");
        Capture("Tutorial10_Weight.png");
        yield return Listen();
        yield return Until(() => t.Talking, 3);
        Capture("Tutorial11_Clock.png");
        yield return Listen();
        Check(heard.Any(l => l.Contains("cân nặng")) && heard.Any(l => l.Contains("15:00")) && Now == Step.ReturnVillage && t.Objective.Contains("kg"),
              "The elder warns about weight, energy and monsters after 15:00; then the way back (heard: " + string.Join(" / ", heard) + ")");
        var forestExit = Portal(ScenePortal.Destination.Hub);
        yield return WalkOut(new Vector2(3f, forestExit.transform.position.y), Vector2.right);
        var book = FindAnyObjectByType<HuntReturnReport>();
        if (book != null && book.Report != null) { yield return new WaitForSecondsRealtime(1f); book.Report.Close(); }
        yield return AwaitScene("HubScene");

        t = Tutorial;
        Check(Now == Step.FollowToRestaurant && t.guide.gameObject.activeSelf && t.Objective.StartsWith("Ghé lò rèn") && t.AtBlacksmith, "Back in the village the elder first leads to the blacksmith (" + t.Objective.Split('\n')[0] + ")");
        var smith = FindAnyObjectByType<BlacksmithCounter>();
        float normalView = Camera.main.orthographicSize;
        yield return FollowElder(60);
        Check(t.EscortDone && Vector2.Distance(t.guide.position, smith.transform.position) < 3.5f, $"The elder stops at the forge ({Vector2.Distance(t.guide.position, smith.transform.position):0.0})");
        Body.position = (Vector2)t.guide.position + new Vector2(-1f, -.3f);
        heard.Clear(); yield return Until(() => t.Talking, 6);
        yield return new WaitForSecondsRealtime(.6f);
        Check(t.Cinematic && Camera.main.orthographicSize < normalView * .8f, $"Every talk is a close-up of the two speakers (camera {normalView:0.0} → {Camera.main.orthographicSize:0.0}, black bars, HUD hidden)");
        Capture("Tutorial11b_ForgeTalk.png");
        yield return Listen();
        yield return new WaitForSecondsRealtime(.6f);
        Check(heard.Any(l => l.Contains("lò rèn")) && !t.Cinematic && Mathf.Abs(Camera.main.orthographicSize - normalView) < .05f && t.Objective.StartsWith("Nói chuyện với thợ rèn"),
              "At the forge the elder explains repairs and upgrades, the camera pulls back, then: talk to the blacksmith");
        smith.Interact(Move.gameObject); yield return null; yield return null;
        var trade = FindAnyObjectByType<TradeUI>();
        Check(trade.ChoiceOpen, "[F] at the counter opens the blacksmith's choices");
        trade.CloseAll(); yield return null;
        heard.Clear(); yield return Listen();
        Check(Game.TutorialBlacksmithDone && t.Objective.StartsWith("Tới nhà hàng"), "After the blacksmith the elder heads for the restaurant");
        var restaurantDoor = Portal(ScenePortal.Destination.Restaurant);
        yield return FollowElder(60);
        Check(t.EscortDone && Vector2.Distance(t.guide.position, restaurantDoor.transform.position) < 3f, $"The elder stops at the restaurant door ({Vector2.Distance(t.guide.position, restaurantDoor.transform.position):0.0})");
        Capture("Tutorial12_RestaurantDoor.png");
        yield return WalkInto(restaurantDoor);
        yield return AwaitScene("RestaurantScene");

        t = Tutorial; heard.Clear();
        var service = FindAnyObjectByType<RestaurantService>(); var hud = FindAnyObjectByType<RestaurantHUD>();
        yield return Until(() => t.Talking, 6);
        Capture("Tutorial13_RestaurantTalk.png");
        Check(service.KitchenCook != null && service.KitchenCook.gameObject.activeInHierarchy && !service.transform.Find("Cook").GetComponentsInChildren<SpriteRenderer>().Any(r => r.enabled && !r.transform.IsChildOf(service.KitchenCook.transform)),
              "The restaurant's cook is the grandmother (Codex's look), the old chef sprite is gone");
        {
            var cookParts = service.KitchenCook != null ? service.KitchenCook.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite != null).ToArray() : new SpriteRenderer[0];
            int depth = service.KitchenCook != null ? 1000 - Mathf.RoundToInt(service.transform.Find("Cook").position.y * 100f) : 0;
            Check(cookParts.Length > 0 && cookParts.All(r => r.sortingOrder >= depth - 5), $"She is drawn in the room's depth order behind the counter, not under the floor (orders {string.Join(", ", cookParts.Select(r => r.sortingOrder))}, depth {depth})");
        }
        yield return Listen();
        Check(Now == Step.AddMenu && heard.Any(l => l.Contains("thực đơn")) && t.Objective.StartsWith("Thêm món"), "Inside, the elder explains the menu");
        var grilled = service.Recipes.First(r => r.Id == "grilled_rabbit");
        foreach (var r in service.Recipes) if (r != grilled && !r.IsDrink) service.SetOnMenu(r, false);
        service.RequestMenu(); yield return null; yield return null;
        Check(hud.MenuOpen && t.Objective.Contains("số phần"), "With the menu open the panel explains the portions");
        Capture("Tutorial14_Menu.png");
        service.AutoSpawn = false;
        MineDemo.UI.TimeSkipUI.MoveClockTo(19); yield return null;
        hud.OpenRestaurant(); yield return null;
        yield return Until(() => !hud.OpeningPlaying, 6);
        Check(service.State == ServiceState.Open && Now == Step.ServeDish, "Opening the restaurant moves on to serving");
        var customer = service.TrySpawnCustomer();
        yield return Until(() => customer.Current != RestaurantCustomer.Phase.Entering, 20);
        bool hold = false; hud.HoldSource = () => hold;
        if (customer.Order.IsDrink)
        {
            service.StartPour(); hold = true; yield return Until(() => service.ActivePour == null, 6); hold = false;
        }
        else
        {
            yield return Until(() => service.Ready.Count > 0, customer.Order.CookSeconds + 4);
            service.TakeFromPass(); yield return null;
        }
        yield return new WaitForSecondsRealtime(2f);
        Capture("Tutorial15_Carry.png");
        {
            Rect R(RectTransform x) { var c = new Vector3[4]; x.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
            var clockCard = hud.Shift != null ? hud.Shift.countdown.transform.parent as RectTransform : null;
            var board = hud.Orders != null ? hud.Orders.board.transform as RectTransform : null;
            var p = t.Panel; Rect pr = p != null ? R(p) : default, cr = clockCard != null ? R(clockCard) : default;
            var status = hud.Shift != null ? hud.Shift.GetComponentsInChildren<RectTransform>().Where(x => x != clockCard && x.parent == clockCard.parent && x.GetComponent<UnityEngine.UI.Image>() != null && R(x).xMin > cr.xMax - 2 && R(x).width > 60).Select(R).ToArray() : new Rect[0];
            Check(p != null && p.gameObject.activeInHierarchy && clockCard != null && Mathf.Abs(pr.xMax - cr.xMax) < 4 && pr.yMax <= cr.yMin + 1 && pr.yMax > cr.yMin - 20 &&
                  board != null && hud.OrdersShown && !pr.Overlaps(R(board)) && pr.width < cr.width * 1.4f && status.All(s => !pr.Overlaps(s)),
                  $"In the restaurant the guide panel sits small under the time card and leaves the order board and the status card clear (panel {pr}, clock {cr}, {status.Length} cards beside)");
            {
                var boardRt = board;
                string Info(RectTransform x)
                {
                    if (x == null) return "none";
                    var cv = x.GetComponentInParent<Canvas>();
                    float alpha = x.GetComponentsInParent<CanvasGroup>().Aggregate(1f, (a, g) => a * g.alpha);
                    var hidden = x.GetComponentsInParent<Transform>(true).Where(y => !y.gameObject.activeSelf).Select(y => y.name);
                    return $"{R(x)} active {x.gameObject.activeInHierarchy} ({string.Join("/", hidden)}) canvas {cv?.name}:{(cv != null && cv.enabled)}/{cv?.sortingOrder} alpha {alpha:0.00} scale {x.lossyScale.x:0.00}";
                }
                var carried = FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.name == "Carried" && x.IsChildOf(hud.transform));
                report.Add($"INFO:Restaurant HUDs {FindObjectsByType<RestaurantHUD>(FindObjectsSortMode.None).Length}; carrying {service.Carried?.Id}; waiting {service.Customers.Count(c => c != null && c.WaitingForFood)}; board {Info(boardRt)}; carry card {Info(carried)}");
                Rect br = boardRt != null ? R(boardRt) : default;
                var mid = br.center; int hudOrder = boardRt != null ? boardRt.GetComponentInParent<Canvas>().rootCanvas.sortingOrder : 0;
                var over = FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsSortMode.None)
                    .Where(gr => gr.isActiveAndEnabled && gr.canvas != null && gr.canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay && gr.canvas.rootCanvas.enabled &&
                                 gr.canvas.rootCanvas.sortingOrder >= hudOrder && !gr.transform.IsChildOf(boardRt) && R(gr.rectTransform).Contains(mid))
                    .Select(gr => $"{gr.canvas.rootCanvas.name}#{gr.canvas.sortingOrder}/{gr.name} a{gr.color.a:0.00}x{gr.canvasRenderer.GetAlpha():0.00} {gr.material?.shader?.name}");
                report.Add("INFO:Over the order slip: " + string.Join("; ", over));
                var slipParts = boardRt != null ? boardRt.GetComponentsInChildren<UnityEngine.UI.Graphic>().Where(gr => gr.isActiveAndEnabled).Take(4).Select(gr => $"{gr.name} a{gr.color.a:0.00}x{gr.canvasRenderer.GetAlpha():0.00} cull {gr.canvasRenderer.cull} z {gr.rectTransform.position.z:0}") : new string[0];
                report.Add("INFO:Order slip parts: " + string.Join("; ", slipParts));
                if (hud.Orders != null)
                {
                    var overlayCanvas = t.Panel != null ? t.Panel.GetComponentInParent<Canvas>().rootCanvas : null;
                    if (overlayCanvas != null) { overlayCanvas.enabled = false; Capture("Tutorial15c_NoTutorialOverlay.png"); yield return null; overlayCanvas.enabled = true; }
                }
                Check(boardRt != null && hud.OrdersShown && br.xMax > Screen.width * .7f && br.yMin > Screen.height * .4f && br.yMax <= Screen.height && br.height > 40 &&
                      boardRt.GetComponentsInParent<CanvasGroup>().All(g => g.alpha > .9f) && boardRt.GetComponentInParent<Canvas>().enabled,
                      $"In the tutorial the order slip shows on the right with the dish on its way ({br})");
            }
            Rect Drawn(TMPro.TMP_Text x) { x.ForceMeshUpdate(); var tb = x.textBounds; Vector3 lo = x.rectTransform.TransformPoint(tb.min), hi = x.rectTransform.TransformPoint(tb.max); float pad = x.fontSize * x.rectTransform.lossyScale.y * .3f; return Rect.MinMaxRect(lo.x, lo.y + pad, hi.x, hi.y - pad); }
            var words = p != null ? p.GetComponentsInChildren<TMPro.TMP_Text>().Where(x => x.isActiveAndEnabled && !string.IsNullOrWhiteSpace(x.text) && x.name != "Key label" && x.name != "Action label").ToArray() : new TMPro.TMP_Text[0];
            var clashes = (from w1 in words from w2 in words where w1.GetInstanceID() < w2.GetInstanceID() && Drawn(w1).Overlaps(Drawn(w2)) select w1.name + " / " + w2.name).ToArray();
            Check(words.Length >= 2 && clashes.Length == 0, $"Its lines do not run into each other ({words.Length} texts{(clashes.Length > 0 ? ", over each other: " + string.Join("; ", clashes) : "")})");
        }
        ((IInteractable)customer).Interact(Move.gameObject); yield return null;
        yield return Until(() => Now != Step.ServeDish, 3);
        Check(Now == Step.DiscardItem && t.Objective.Contains("giữ G"), "A customer served: next, hold G to throw away (" + t.Objective.Replace('\n', ' ') + ")");
        service.StartPour(); yield return null;
        Check(t.CardShown == null || t.CardShown == "Visual_FirstBeerPour", "The tutorial panel steps aside for the pouring glass");
        hold = true; yield return Until(() => service.ActivePour == null, 6); hold = false;
        yield return new WaitForSecondsRealtime(2f);
        Check(service.CarryingDrink && t.Objective.Contains("Giữ phím G"), "A glass in hand: the panel says to hold G");
        Capture("Tutorial16_Discard.png");
        service.Discard(); yield return null; yield return null;
        Check(Now == Step.FinishShift, "Thrown away and a beer poured: the beer and discard lessons are done");
        service.StopService();
        yield return Until(() => service.State == ServiceState.Summary, 30);
        yield return new WaitForSecondsRealtime(.5f);
        Capture("Tutorial17_Summary.png");
        service.CloseSummary(); yield return null; yield return null;
        Check(Now == Step.StorePantry && t.Objective.StartsWith("Cất vào kho"), "After the shift: store the food in the pantry");
        var pantry = FindObjectsByType<StorageChest>(FindObjectsSortMode.None).First(s => s.Type == StorageChest.Kind.Pantry);
        var pantryUI = FindAnyObjectByType<ChestUI>();
        yield return null;
        Check(t.WayGoal.HasValue && Vector2.Distance(t.WayGoal.Value, pantry.transform.position) < .1f, "An arrow points the way to the food store");
        Capture("Tutorial17b_PantryArrow.png");
        pantry.Interact(Move.gameObject); yield return null;
        var food = inv.Items.First(s => s.Item.IsFood).Item;
        Capture("Tutorial18_Pantry.png");
        pantryUI.Deposit(food); yield return null;
        pantryUI.Close(); yield return null;
        heard.Clear(); yield return Listen();
        Check(Now == Step.GoHomeToSleep && heard.Any(l => l.Contains("về nhà")), "Food in the pantry: the elder says it is time to go home");
        yield return Until(() => !t.guide.gameObject.activeSelf, 10);
        Check(!t.guide.gameObject.activeSelf && t.Objective.Contains("đã ra ngoài"), "The elder walks out of the restaurant ahead of the Player");

        yield return WalkInto(Portal(ScenePortal.Destination.Hub));
        yield return AwaitScene("HubScene");
        t = Tutorial;
        var homeDoor = Portal(ScenePortal.Destination.Home);
        yield return FollowElder(60);
        Check(t.EscortDone && Vector2.Distance(t.guide.position, homeDoor.transform.position) < 3f, "The elder walks the Player home");
        yield return WalkInto(homeDoor);
        yield return AwaitScene("HomeScene");
        t = Tutorial; heard.Clear();
        {
            Check(game.HasStoryFlag(ChapterOne.M1FirstShift) && !game.HasStoryFlag(ChapterOne.M1Dinner) && game.StoryMilestone == 1,
                  $"The first shift is written in the story ({game.StoryCount(ChapterOne.M1Rabbit)} grilled rabbit sold)");
            yield return Until(() => t.Talking && t.TalkLine != null, 8);
            yield return new WaitForSecondsRealtime(.4f);
            Capture("Tutorial18b_Dinner.png");
            for (int talk = 0; talk < 3 && !heard.Any(l => l.Contains("tối nào cũng phải về ăn cơm")); talk++) yield return Listen();
            Check(heard.Any(l => l.Contains("Canh còn nóng")) && heard.Any(l => l.Contains("tối nào cũng phải về ăn cơm")) && t.Grandmother != null &&
                  game.HasStoryFlag(ChapterOne.M1Dinner) && Now == Step.Sleep,
                  "At home after the first shift: the family dinner with the grandmother, grandfather and the Player (" + heard.FirstOrDefault() + ")");
            heard.Clear();
        }
        yield return Listen();
        Check(Now == Step.Sleep && heard.Any(l => l.Contains("ngủ")) && t.Objective.StartsWith("Đi ngủ"), "At home the elder explains sleeping to refill energy");
        var bed = FindAnyObjectByType<HomeBed>();
        float tired = game.Character.Stamina;
        bed.Interact(Move.gameObject); yield return null;
        bed.ConfirmSleep();
        yield return Until(() => bed.LastWakeDay > 0 && !bed.Sleeping, 12);
        heard.Clear(); yield return Until(() => t.Talking, 6); Capture("Tutorial19a_Morning.png"); yield return Listen(4);
        Check(heard.Any(l => l.Contains("Chào buổi sáng")) && !game.TutorialMorningGreeting, "The morning after, the elder says good morning (" + heard.FirstOrDefault() + ")");
        yield return new WaitForSecondsRealtime(1f);
        Check(Now == Step.Complete && game.Character.Stamina == game.Character.MaxStamina && game.QuestLessonStep == GameSession.QuestLesson.Lead && heard.Any(l => l.Contains("bảng nhiệm vụ")),
              $"After the first night the tutorial is over, energy is full ({tired:0} → {game.Character.Stamina:0}); the elder will show the quest board");
        yield return Until(() => !t.guide.gameObject.activeSelf, 10);
        Check(!t.guide.gameObject.activeSelf && t.Objective.StartsWith("Theo ông lão"), "The elder walks out of the house first (" + t.Objective.Split('\n')[0] + ")");
        Capture("Tutorial19_Done.png");

        game.Level.AddXp(game.Level.XpToNext);
        yield return new WaitForSecondsRealtime(1f);
        Check(!t.Talking && !t.LevelLessonRunning, "Later level-ups do not repeat the points lesson");
        yield return WalkInto(Portal(ScenePortal.Destination.Hub));
        yield return AwaitScene("HubScene");
        t = Tutorial;
        {
            heard.Clear(); yield return Listen();
            Check(game.QuestLessonStep == GameSession.QuestLesson.Lead && t.guide.gameObject.activeSelf && heard.Any(l => l.Contains("Bảng nhiệm vụ")),
                  "Out of the house on day 2 the elder waits and heads for the quest board (" + heard.FirstOrDefault() + ")");
            var board = MineDemo.Quests.QuestBoard.Current;
            yield return FollowElder(60);
            Check(board != null && t.EscortDone && Vector2.Distance(t.guide.position, board.transform.position) < 3f, "The elder stops at the quest board on the Town Square");
            heard.Clear(); yield return Listen();
            Check(game.QuestLessonStep == GameSession.QuestLesson.OpenBoard && heard.Any(l => l.Contains("tối đa 3 việc")) && t.Objective.StartsWith("Xem bảng nhiệm vụ"),
                  "At the board the elder explains the quests and asks to open it (F)");
            Body.position = (Vector2)board.transform.position + Vector2.down * 1.1f; Body.linearVelocity = Vector2.zero; yield return new WaitForFixedUpdate();
            board.Interact(Move.gameObject); yield return new WaitForSecondsRealtime(.4f);
            var ui = MineDemo.UI.QuestBoardUI.Instance; var paper = ui != null ? ui.View : null;
            yield return new WaitForSecondsRealtime(1.2f);
            var notes = paper != null ? paper.notices.Where(n => n.button.gameObject.activeSelf && n.questId != null).ToArray() : new MineDemo.VFX.QuestBoardDisplay.Notice[0];
            Check(MineDemo.UI.QuestBoardUI.IsOpen && notes.Length >= 2 && notes.All(n => n.button.GetComponentsInChildren<TMPro.TMP_Text>(true).Count(x => x.gameObject.activeInHierarchy) == 1) && !paper.IsDetailOpen && game.QuestLessonStep == GameSession.QuestLesson.Accept,
                  $"Codex's paper quest board pins the requests, each note with only its name ({string.Join(", ", notes.Select(n => n.title.text))})");
            Capture("Tutorial20b_QuestBoard.png");
            var note = notes.FirstOrDefault(n => n.questId == "q_ba_lan_rabbit") ?? notes.First();
            var firstQuest = MineDemo.Quests.QuestBoard.Find(note.questId);
            bool opened = PointerClick(note.button, out string topNote); yield return new WaitForSecondsRealtime(.6f);
            Check(opened && paper.IsDetailOpen && paper.Selected?.id == firstQuest.Id && paper.accept.transform.position.x > paper.back.transform.position.x,
                  $"A click on a note opens its sheet ('{topNote}': {firstQuest.Title}); NHẬN sits right of QUAY LẠI");
            Capture("Tutorial20b2_QuestSheet.png");
            bool clicked = PointerClick(paper.accept, out string topQuest); yield return new WaitForSecondsRealtime(.6f);
            Check(clicked && game.ActiveQuests.Contains(firstQuest.Id) && !paper.IsPending, $"A mouse click on NHẬN NHIỆM VỤ takes the quest ('{topQuest}': {firstQuest.Title})");
            Capture("Tutorial20c_QuestTaken.png");
            MineDemo.UI.QuestBoardUI.Close(); yield return new WaitForSecondsRealtime(.8f);
            heard.Clear(); yield return Listen();
            Check(game.QuestLessonStep == GameSession.QuestLesson.Done && heard.Any(l => l.Contains("sổ nhiệm vụ")) && !t.guide.gameObject.activeSelf,
                  "The elder points to the journal (J, Phụ) and leaves");
            var journalHud = FindAnyObjectByType<CharacterHud>();
            Check(journalHud != null && journalHud.QuestListText.Contains(firstQuest.Title), "The journal's side tab lists the quest taken (" + journalHud?.QuestListText.Split('\n')[0] + ")");
            var givers = FindObjectsByType<MineDemo.Quests.QuestGiver>(FindObjectsSortMode.None);
            var giver = givers.First(g => g.Id == firstQuest.GiverId);
            Check(givers.Length >= 8 && givers.All(g => g.GetComponentInChildren<SpriteRenderer>() != null), $"Villagers stand by the houses for quests ({givers.Length})");
            game.Inventory.Add(firstQuest.Item, firstQuest.Amount); yield return null;
            int coinsBefore = game.CurrentCoins;
            Body.position = (Vector2)giver.transform.position + Vector2.down * 1f; Body.linearVelocity = Vector2.zero; yield return new WaitForFixedUpdate(); yield return null;
            Check(giver.CanHandIn && giver.InteractionPrompt.Contains("Giao đồ"), "With everything in the bag the villager offers [F] Giao đồ (" + giver.InteractionPrompt + ")");
            foreach (var follow in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None)) follow.Snap();
            yield return null; yield return null; Capture("Tutorial20d_Giver.png");
            giver.Interact(Move.gameObject); yield return new WaitForSecondsRealtime(.5f);
            Check(game.CompletedQuests.Contains(firstQuest.Id) && !game.ActiveQuests.Contains(firstQuest.Id) && game.CurrentCoins == coinsBefore + firstQuest.RewardCoins &&
                  game.Inventory.GetQuantity(firstQuest.Item.Id) == 0, $"Handing in pays the reward (+{firstQuest.RewardCoins}) and closes the quest: {giver.LastLine}");
            Capture("Tutorial20e_HandIn.png");
            foreach (var talkUI in FindObjectsByType<DialogueUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (talkUI.IsOpen) talkUI.Close();
            yield return new WaitForSecondsRealtime(.6f);
            for (int gi = 0; gi < givers.Length; gi++)
            {
                Body.position = (Vector2)givers[gi].transform.position + new Vector2(0, -1.6f); Body.linearVelocity = Vector2.zero; yield return new WaitForFixedUpdate();
                foreach (var follow in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None)) follow.Snap();
                yield return null; yield return null; Capture("QuestGiver_" + gi + ".png");
            }
        }
        {
            int today = MineDemo.Quests.QuestBoard.Today, period = MineDemo.Quests.DailyQuests.PeriodOf(today);
            var dailies = MineDemo.Quests.DailyQuests.ForDay(today);
            var later = MineDemo.Quests.DailyQuests.For(period + 1);
            var posted = MineDemo.Quests.QuestBoard.Posted.ToList();
            Check(dailies.Count >= 3 && dailies.Count <= 4 && dailies.All(q => posted.Contains(q) && q.Item != null && q.Amount > 0 && q.RewardCoins > 0) &&
                  dailies.Select(q => q.GiverId).Distinct().Count() == dailies.Count && dailies.All(q => MineDemo.Quests.QuestBoard.GiverOf(q) != null),
                  $"Day {today}: the villagers post {dailies.Count} daily requests on the board ({string.Join(", ", dailies.Select(q => q.Title + " " + q.Amount))})");
            Check(dailies.All(q => q.FromDay == MineDemo.Quests.DailyQuests.FirstDayOf(period) && q.ToDay == q.FromDay + 3) &&
                  later.Count >= 3 && later.All(q => q.FromDay == dailies[0].ToDay + 1) && !later.Any(q => dailies.Any(d => d.Id == q.Id)),
                  $"They stay up 4 days (day {dailies[0].FromDay}-{dailies[0].ToDay}); new ones come on day {later.FirstOrDefault()?.FromDay}");
            Check(MineDemo.Quests.DailyQuests.Find(dailies[0].Id) == dailies[0] && MineDemo.Quests.QuestBoard.Find(dailies[0].Id) == dailies[0], "A daily request is found again from its saved id (" + dailies[0].Id + ")");
            var daily = dailies[0]; var asker = MineDemo.Quests.QuestBoard.GiverOf(daily);
            Check(MineDemo.Quests.QuestBoard.Accept(daily, out _) && MineDemo.Quests.QuestBoard.Accepted.Contains(daily) && !MineDemo.Quests.QuestBoard.Posted.Contains(daily), "A daily request is taken like any other (" + daily.Title + ")");
            var board = MineDemo.Quests.QuestBoard.Current;
            Body.position = (Vector2)board.transform.position + Vector2.down * 1.1f; Body.linearVelocity = Vector2.zero; yield return new WaitForFixedUpdate(); yield return null; yield return null;
            Check(t.HandInGiver == null && !t.ArrowShown, "Short of the things asked: no way arrow yet");
            game.Inventory.Add(daily.Item, daily.Amount);
            foreach (var follow in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None)) follow.Snap();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Until(() => t.HandInToldFor == daily.Id, 6);
            Vector2 toAsker = (Vector2)asker.transform.position - ((Vector2)Move.transform.position + new Vector2(0, .55f));
            Check(t.HandInGiver == asker && t.ArrowShown && Vector2.Angle(t.ArrowDirection, toAsker) < 25 && t.HandInToldFor == daily.Id,
                  $"With everything in the bag, in the village the way arrow points to {asker.DisplayName} and a note says to hand it in ({Vector2.Angle(t.ArrowDirection, toAsker):0}°)");
            Capture("Tutorial20f_DailyArrow.png");
            int coinsBefore = game.CurrentCoins;
            Body.position = (Vector2)asker.transform.position + Vector2.down * 1f; Body.linearVelocity = Vector2.zero; yield return new WaitForFixedUpdate(); yield return null;
            Check(asker.CanHandIn && !t.ArrowShown, "At the villager's door the arrow goes");
            asker.Interact(Move.gameObject); yield return new WaitForSecondsRealtime(.5f);
            Check(game.CompletedQuests.Contains(daily.Id) && game.CurrentCoins == coinsBefore + daily.RewardCoins && t.HandInGiver == null, $"Handing in the daily request pays it (+{daily.RewardCoins}): {asker.LastLine}");
            foreach (var talkUI in FindObjectsByType<DialogueUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (talkUI.IsOpen) talkUI.Close();
            yield return new WaitForSecondsRealtime(.6f);
        }
        FindAnyObjectByType<HubTimeOfDay>().SetTestTime(3, 9.5f); yield return null; yield return null;
        var merchant = FindAnyObjectByType<TravelingMerchant>();
        Check(merchant != null && merchant.IsHere && !game.MerchantGreeted, "Day 3: the travelling merchant is at the market");
        Body.position = (Vector2)merchant.transform.position + Vector2.down * 2.2f; Body.linearVelocity = Vector2.zero;
        heard.Clear(); yield return Until(() => t.Talking, 6);
        yield return new WaitForSecondsRealtime(.6f);
        Capture("Tutorial21_Merchant.png");
        Check(t.Cinematic, "The merchant greeting is a close-up too");
        yield return Listen();
        Check(heard.Any(l => l.Contains("lái buôn")) && game.MerchantGreeted, "Walking by the market on day 3, the merchant says hello (" + heard.FirstOrDefault() + ")");
        Body.position = (Vector2)merchant.transform.position + Vector2.down * 2.4f; yield return new WaitForSecondsRealtime(1.5f);
        Check(!t.Talking, "The greeting happens once");
        {
            var systems = FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None);
            var module = UnityEngine.EventSystems.EventSystem.current != null ? UnityEngine.EventSystems.EventSystem.current.currentInputModule : null;
            Check(systems.Length == 1 && systems[0].isActiveAndEnabled && module != null && module.isActiveAndEnabled,
                  $"One working EventSystem in the village ({systems.Length}, module {module?.GetType().Name})");
            var tradeUI = FindAnyObjectByType<TradeUI>();
            game.CreditCoins(2000); game.Inventory.Add(game.Configuration.FindResource("rabbit_meat"), 3);
            merchant.Interact(Move.gameObject); yield return new WaitForSecondsRealtime(.7f);
            var shop = tradeUI.CodexView; int c0 = game.CurrentCoins;
            int card = shop != null ? Array.FindIndex(shop.items, i => i.available) : -1;
            bool clickA = card >= 0 && PointerClick(shop.itemButtons[card], out string top1); yield return null; yield return null;
            string top2 = ""; bool clickB = shop != null && PointerClick(shop.confirm, out top2); yield return new WaitForSecondsRealtime(.3f);
            Capture("Tutorial22_MerchantBuy.png");
            Check(clickA && clickB && game.CurrentCoins < c0, $"Day 3, a mouse buys from the merchant (card '{(clickA ? "ok" : "missed")}', confirm '{top2}', coins {c0} → {game.CurrentCoins})");
            tradeUI.CloseAll(); yield return null;
            Body.position = (Vector2)FindAnyObjectByType<BlacksmithCounter>().transform.position + Vector2.down; yield return new WaitForFixedUpdate();
            FindAnyObjectByType<BlacksmithCounter>().Interact(Move.gameObject); yield return new WaitForSecondsRealtime(.7f);
            bool s = PointerClick(tradeUI.SmithView.choices[2], out string topSmith);
            for (float w = 0; w < 2 && !tradeUI.ShopOpen; w += Time.unscaledDeltaTime) yield return null;
            Check(s && tradeUI.ShopOpen, $"Day 3, a mouse opens the blacksmith's weapon shop ('{topSmith}')");
            tradeUI.CloseAll(); yield return null;
        }
        {
            var journalPage = FindAnyObjectByType<CharacterHud>();
            Check(journalPage != null && journalPage.MainPageTitle.StartsWith("Mốc 1") && game.KnownRecipes.Count == GameSession.StarterRecipes.Length && !game.KnowsRecipe("forest_greens_soup"),
                  $"After the first day the journal's main page is chapter one's milestone ({journalPage?.MainPageTitle}); only the starter dishes are known ({game.KnownRecipes.Count})");
            while (game.StoryCount(ChapterOne.M1Rabbit) < ChapterOne.M1RabbitGoal) game.AddStoryCount(ChapterOne.M1Rabbit);
            Check(ChapterOne.SoupDue && !t.Talking, "Two grilled rabbits sold: the soup lesson waits for a quiet moment at home or in the closed restaurant");
            yield return WalkInto(Portal(ScenePortal.Destination.Home));
            yield return AwaitScene("HomeScene");
            t = Tutorial; heard.Clear();
            for (int talk = 0; talk < 3 && !heard.Any(l => l.Contains("Có người từng ghé quán")); talk++) yield return Listen();
            yield return Until(() => RecipeUnlockCards.Shown.Contains("forest_greens_soup"), 5);
            yield return new WaitForSecondsRealtime(.5f);
            Capture("Tutorial23_SoupTaught.png");
            Check(heard.Any(l => l.Contains("Hai suất ấy là công của cháu")) && game.KnowsRecipe("forest_greens_soup") && game.HasStoryFlag(ChapterOne.M1Soup) &&
                  game.HasStoryFlag(ChapterOne.M1Done) && game.StoryMilestone == 2 && RecipeUnlockCards.Shown.Contains("forest_greens_soup"),
                  $"At home the grandfather teaches Canh rau rừng: the recipe is learnt once, the card shows it and milestone 1 is done (milestone {game.StoryMilestone}, {heard.FirstOrDefault()})");
            yield return new WaitForSecondsRealtime(1.5f);
            Check(!t.Talking && !ChapterOne.SoupDue && !ChapterOne.DinnerDue, "The chapter one talks happen once");
        }
        {
            Check(!ChapterOne.BringActive(2) && ChapterOne.GuestWanted == null && !ChapterOne.RegularDue,
                  $"M2 waits for a later day than M1 closed (day {ChapterOne.Today}, closed {game.StoryCount(ChapterOne.M1DoneDay)}); nothing counts yet");
            game.StoryCounters[ChapterOne.M1DoneDay] = 0;
            yield return WalkInto(Portal(ScenePortal.Destination.Hub));
            yield return AwaitScene("HubScene");
            yield return WalkInto(Portal(ScenePortal.Destination.Restaurant));
            yield return AwaitScene("RestaurantScene");
            t = Tutorial; heard.Clear();
            yield return Listen();
            yield return Until(() => RecipeUnlockCards.Shown.Contains("sauteed_common_mushroom"), 5);
            Capture("Tutorial24_RegularAsks.png");
            Check(heard.Any(l => l.Contains("Hôm qua món thỏ ngon lắm")) && game.KnowsRecipe("sauteed_common_mushroom") && game.HasStoryFlag(ChapterOne.M2Lesson) && game.StoryMilestone == 2,
                  $"M2: the regular asks for something new; the grandmother teaches Nấm thường xào once ({heard.FirstOrDefault()})");
            var page = ChapterOne.JournalPage;
            Check(page.HasValue && page.Value.title.StartsWith("Mốc 2") && page.Value.goals.Length == 3 && page.Value.goals[2].StartsWith("Tùy chọn") && ChapterOne.GuestWanted == ChapterOne.Regular,
                  $"The journal shows M2's goals, the backpack as an optional one; the regular comes to the next shift ({(page.HasValue ? string.Join(" | ", page.Value.goals) : "none")})");
            foreach (var (id, n) in new[] { ("rabbit_meat", 4), ("common_mushroom", 2), ("fragrant_herb", 1) }) game.Storage.Add(id, n);
            ChapterOne.CountStock();
            ChapterOne.DishSold(ChapterOne.Recipe("rabbit_skewer"));
            Check(ChapterOne.Brought(2) == 7 && ChapterOne.Sold(2) == 1 && !ChapterOne.EggWishDue, $"Ingredients at home count ({ChapterOne.Brought(2)}/7), one dish of two sold");
            ChapterOne.DishSold(ChapterOne.Recipe("sauteed_common_mushroom")); ChapterOne.DishSold(ChapterOne.Recipe("sauteed_common_mushroom"));
            Check(ChapterOne.Sold(2) == 2 && ChapterOne.EggWishDue && ChapterOne.GuestWanted == null, "Both M2 dishes sold (a second sauté does not count twice): the egg wish is due");
            t.ChapterBeatAgain(); heard.Clear(); yield return Listen();
            Check(heard.Any(l => l.Contains("Trứng gà rừng thì bà biết")) && game.HasStoryFlag(ChapterOne.M2Done) && game.StoryMilestone == 3 && !ChapterOne.EggLessonDue,
                  $"M2 done: the regular longs for an egg dish, the grandmother knows the nests (milestone {game.StoryMilestone})");
            game.Storage.Add("wild_egg", 2); ChapterOne.CountStock();
            Check(ChapterOne.EggLessonDue, "Two wild eggs at home: the grandmother's lesson is due");
            t.ChapterBeatAgain(); heard.Clear(); yield return Listen();
            yield return Until(() => RecipeUnlockCards.Shown.Contains("forest_egg_greens"), 5);
            Check(heard.Any(l => l.Contains("Hồi nhỏ cứ nghe tiếng gà")) && game.KnowsRecipe("forest_egg_greens") && game.HasStoryFlag(ChapterOne.M3Lesson),
                  "M3: the grandmother teaches Trứng rau rừng");
            game.Storage.Add("chicken_meat", 2); ChapterOne.CountStock();
            ChapterOne.DishSold(ChapterOne.Recipe("forest_egg_greens")); ChapterOne.DishSold(ChapterOne.Recipe("roast_chicken"));
            Check(ChapterOne.LetterDue, $"M3's ingredients ({ChapterOne.Brought(3)}/5) and dishes ({ChapterOne.Sold(3)}/2) done: the letter is due");
            t.ChapterBeatAgain(); heard.Clear(); yield return Listen();
            Check(heard.Any(l => l.Contains("Cất bản sao lá thư")) && heard.Contains("BẢN SAO LÁ THƯ CŨ") && game.StoryItems.Contains(MineDemo.Progression.StoryItems.LetterCopy) && game.StoryMilestone == 4 &&
                  ChapterOne.GuestWanted == ChapterOne.Sailor, $"M3 done: the grandfather hands over the letter copy (shown like the jade); a seafarer will come in (milestone {game.StoryMilestone})");
            var inn = FindAnyObjectByType<RestaurantService>();
            var sailorLook = inn.StoryLook(ChapterOne.Sailor); var regularLook = inn.StoryLook(ChapterOne.Regular);
            Check(sailorLook != null && regularLook != null && sailorLook != regularLook && sailorLook.idle[0].name.StartsWith("VillagerM4") && regularLook.idle[0].name.StartsWith("VillagerM1"),
                  $"The story guests have their own looks ({regularLook?.idle[0].name}, {sailorLook?.idle[0].name})");
            foreach (var (id, n) in new[] { ("bird_meat", 2), ("raspberry", 2), ("blueberry", 2) }) game.Storage.Add(id, n);
            ChapterOne.CountStock();
            Check(ChapterOne.SparrowLessonDue, $"Sparrow and berries at home ({ChapterOne.Brought(4)}/6): the lesson is due");
            t.ChapterBeatAgain(); heard.Clear(); yield return Listen();
            yield return Until(() => RecipeUnlockCards.Shown.Contains("mixed_forest_berries"), 5);
            Check(game.KnowsRecipe("roasted_sparrow") && game.KnowsRecipe("mixed_forest_berries") && game.HasStoryFlag(ChapterOne.M4Lesson) && game.StoryMilestone == 4,
                  "M4: Chim sẻ nướng cỏ thơm and Quả rừng trộn are taught");
            ChapterOne.GuestPaid(ChapterOne.Sailor);
            Check(ChapterOne.SailorTalkDue && ChapterOne.GuestWanted == null, "The seafarer ate: his talk is due after the shift and he does not come again");
            t.ChapterBeatAgain(); heard.Clear(); yield return Listen();
            yield return new WaitForSecondsRealtime(.3f);
            Capture("Tutorial25_SeafarerClue.png");
            var toast = GameObject.Find("Tutorial Toast"); var toastText = toast != null ? toast.GetComponentInChildren<TMPro.TMP_Text>() : null;
            var guidePanel = FindAnyObjectByType<MineDemo.VFX.TutorialGuideDisplay>();
            Check(toast != null && toast.activeInHierarchy && toastText != null && toastText.text.Contains("Ghi chép tuyến suối") && (guidePanel == null || !guidePanel.gameObject.activeInHierarchy),
                  $"The keepsake's toast shows on its own, under the recipe card ('{toastText?.text}')");
            Check(heard.Any(l => l.Contains("tuyến suối")) && heard.Contains("GHI CHÉP TUYẾN SUỐI") && game.StoryItems.Contains(MineDemo.Progression.StoryItems.StreamNotes) && game.HasStoryFlag(ChapterOne.M4Clue) && game.StoryMilestone == 4,
                  $"The seafarer recognises the mark: the stream route notes (shown like the jade); the dishes are still to sell ({heard.FirstOrDefault()})");
            ChapterOne.DishSold(ChapterOne.Recipe("roasted_sparrow")); ChapterOne.DishSold(ChapterOne.Recipe("mixed_forest_berries"));
            Check(game.StoryMilestone == 5 && game.HasStoryFlag(ChapterOne.M4Done) && ChapterOne.JournalPage?.title.StartsWith("Mốc 5") == true && game.KnownRecipes.Count == GameSession.StarterRecipes.Length + 5,
                  $"M4 done: milestone 5 in the journal, five story dishes known ({game.KnownRecipes.Count})");
        }
        {
            t = Tutorial;
            Check(!ChapterOne.VenisonLessonDue && !game.KnowsRecipe("venison_pan_seared"), "M5 opens: nothing is taught before the venison comes home");
            game.Storage.Add("venison", 1); ChapterOne.CountStock();
            Check(ChapterOne.VenisonLessonDue, "The first venison at home: the grandfather's lesson is due");
            t.ChapterBeatAgain(); heard.Clear(); yield return Listen();
            yield return Until(() => RecipeUnlockCards.Shown.Contains("venison_pan_seared"), 5);
            Check(heard.Any(l => l.Contains("Thịt hươu nặng hơn")) && heard.Any(l => l.Contains("chỗ trở về")) && game.KnowsRecipe("venison_pan_seared") && game.HasStoryFlag(ChapterOne.M5Lesson),
                  "M5: the grandfather teaches Hươu áp chảo thảo mộc and speaks of the return point ahead");
            foreach (var (id, n) in new[] { ("venison", 2), ("white_mushroom", 2), ("woodland_herb", 1) }) game.Storage.Add(id, n);
            ChapterOne.CountStock();
            ChapterOne.DishSold(ChapterOne.Recipe("venison_pan_seared")); ChapterOne.DishSold(ChapterOne.Recipe("rabbit_mushroom_stew"));
            Check(game.StoryMilestone == 6 && game.HasStoryFlag(ChapterOne.M5Done), $"M5 done: 3 venison, 2 white mushrooms, 1 herb home and both dishes sold (milestone {game.StoryMilestone})");
            game.BoarDodgeDone = true; game.Storage.Add("boar_meat", 2); ChapterOne.CountStock();
            Check(ChapterOne.BoarLessonDue, "A boar's charge dodged and 2 boar meat home: the boar lesson is due");
            t.ChapterBeatAgain(); heard.Clear(); yield return Listen();
            yield return Until(() => RecipeUnlockCards.Shown.Contains("herb_roasted_boar"), 5);
            Check(heard.Any(l => l.Contains("né được cú lao")) && game.KnowsRecipe("herb_roasted_boar") && game.HasStoryFlag(ChapterOne.M6Lesson), "M6: Lợn nướng cỏ thơm after the dodge and the hunt");
            ChapterOne.DishSold(ChapterOne.Recipe("boar_steak"));
            Check(ChapterOne.BroughtAll(6) && ChapterOne.SoldAll(6) && !ChapterOne.ReturnTalkDue && game.StoryMilestone == 6, "Boar meat, herb and a steak sold: M6 waits for the return point");

            yield return WalkInto(Portal(ScenePortal.Destination.Hub));
            yield return AwaitScene("HubScene");
            yield return IntoForest();
            var forest = ChapterOneForest.Instance;
            Check(forest != null && forest.RouteMark != null && forest.Cookbook != null && !forest.RouteMark.GlintShown && !forest.Cookbook.GlintShown && forest.Guard != null,
                  $"The forest knows chapter one's spots; the finds stay closed before their milestone (guard {forest?.Guard?.name}, {(forest != null && forest.Guard != null ? Vector2.Distance(forest.Guard.transform.position, forest.Yard) : -1):0.0} from the yard)");

            var dog = forest.Dog; var wolves = forest.DogWolves;
            Check(ChapterOne.DogOpen && dog != null && dog.Current == WhiteDog.Mode.Wounded && dog.Look != null && wolves.Length == 2 &&
                  wolves.All(w => w != null && w.gameObject.activeInHierarchy && Vector2.Distance(w.transform.position, ChapterOneForest.DogSpot) < 4),
                  $"M6, the dodge learnt: the wounded white dog lies at ~640 m with the two wolves of 700-800 m round it, out by day ({string.Join(", ", wolves.Select(w => w != null ? w.name : "-"))})");
            Body.position = ChapterOneForest.DogSpot + new Vector2(4.5f, 1.5f); Body.linearVelocity = Vector2.zero;
            yield return Until(() => game.HasStoryFlag(ChapterOne.DogFound), 3);
            Check(game.HasStoryFlag(ChapterOne.DogFound) && dog.InteractionPrompt != null && !dog.CanHeal, $"Coming near: the Player hears it; the paw waits for the wolves ({dog.InteractionPrompt})");
            foreach (var w in wolves) w.ReceiveHit(10000, Vector2.right);
            yield return Until(() => game.HasStoryFlag(ChapterOne.DogWolves), 3);
            Check(game.HasStoryFlag(ChapterOne.DogWolves) && dog.CanHeal, "Both wolves down: the dog can be bandaged");
            yield return Face(dog, dog.transform.position);
            bool reachedDog = ReferenceEquals(Move.GetComponent<PlayerInteraction>().GetCurrentTarget(), dog);
            Move.GetComponent<PlayerInteraction>().TryInteract();
            yield return new WaitForSecondsRealtime(1.2f);
            Capture("Tutorial29_DogHeal.png");
            bool pairShown = GameObject.Find("Heal White Dog") != null && dog.Healing;
            yield return Until(() => dog.Current == WhiteDog.Mode.Following, 8);
            Check(reachedDog && pairShown && game.HasStoryFlag(ChapterOne.DogHealed) && dog.Current == WhiteDog.Mode.Following && !Move.GetComponent<PlayerInputController>().GameplayBlocked &&
                  Move.GetComponentsInChildren<Renderer>().All(r => !r.forceRenderingOff),
                  "[F] bandages its paw (Codex's heal pair), it gets up and follows; the Player is back");
            Body.position = (Vector2)Body.position + new Vector2(-3f, 0); Body.linearVelocity = Vector2.zero;
            yield return new WaitForSecondsRealtime(1.5f);
            Check(dog.Gap < 2.2f, $"The dog keeps up with the Player ({dog.Gap:0.0})");
            Body.position = forest.ReturnPoint + new Vector2(0, -1.4f); Body.linearVelocity = Vector2.zero;
            yield return Until(() => game.HasStoryFlag(ChapterOne.M6Return), 3);
            yield return new WaitForSecondsRealtime(.4f);
            Capture("Tutorial26_ReturnPoint.png");
            Check(game.HasStoryFlag(ChapterOne.M6Return) && ChapterOne.ReturnTalkDue, "Walking up to the 600 m return point records it");
            var back = FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).OrderBy(p => Vector2.Distance(p.transform.position, forest.ReturnPoint)).First();
            yield return Face(back, back.transform.position);
            Move.GetComponent<PlayerInteraction>().TryInteract();
            yield return OutOfForest();
            Check(SceneManager.GetActiveScene().name == "HubScene", "The 600 m return point takes the Player back to the village");
            yield return new WaitForSecondsRealtime(.5f);
            Check(WhiteDog.Instance != null && WhiteDog.Instance.gameObject.scene.name == "HubScene" && WhiteDog.Instance.Current == WhiteDog.Mode.Following && WhiteDog.Instance.Gap < 3f,
                  $"The dog follows into the village ({WhiteDog.Instance?.Gap:0.0})");
            yield return WalkInto(Portal(ScenePortal.Destination.Home));
            yield return AwaitScene("HomeScene");
            t = Tutorial; heard.Clear(); yield return Listen();
            Check(heard.Any(l => l.Contains("tự tìm đường lui")) && game.HasStoryFlag(ChapterOne.M6Done) && game.StoryMilestone == 7, $"M6 done at home: the grandfather's talk about the way back (milestone {game.StoryMilestone})");
            Check(game.HasStoryFlag(ChapterOne.DogHome) && WhiteDog.Instance != null && WhiteDog.Instance.Current == WhiteDog.Mode.Resting && ChapterOne.DogWelcomeDue,
                  "Home: the dog lies by the stove, the grandparents' welcome is due");
            t.ChapterBeatAgain(); heard.Clear(); yield return Listen();
            yield return new WaitForSecondsRealtime(.3f);
            Capture("Tutorial30_DogHome.png");
            Check(heard.Any(l => l.Contains("Trải tấm này cạnh bếp")) && heard.Any(l => l.Contains("thêm một người bạn")) && game.HasStoryFlag(ChapterOne.DogWelcomed) && !ChapterOne.DogMorningDue,
                  "The grandmother lays a blanket by the stove, the grandfather welcomes the dog; its morning waits for a night");

            yield return WalkInto(Portal(ScenePortal.Destination.Hub));
            yield return AwaitScene("HubScene");
            yield return IntoForest();
            forest = ChapterOneForest.Instance; t = Tutorial;
            interaction = Move.GetComponent<PlayerInteraction>();
            Check(forest.RouteMark.GlintShown && forest.RouteMark.InteractionPrompt != null && !forest.Cookbook.GlintShown, $"M7: the tree's mark shows ({forest.RouteMark.InteractionPrompt})");
            yield return Face(forest.RouteMark, forest.RouteMark.transform.position);
            bool reached = ReferenceEquals(interaction.GetCurrentTarget(), forest.RouteMark);
            interaction.TryInteract();
            heard.Clear(); yield return Listen();
            yield return new WaitForSecondsRealtime(.3f);
            Capture("Tutorial27_RouteMark.png");
            Check(reached && game.HasStoryFlag(ChapterOne.M7Mark) && game.HasStoryFlag(ChapterOne.M7MarkTold) && heard.Any(l => l.Contains("đoàn đã đi qua đây")) && heard.Any(l => l.Contains("căn nhà cũ")) && !forest.RouteMark.GlintShown && WhiteDog.Instance == null,
                  $"[F] at the ancient tree records the mark; the Player recognises it (the dog, rescued, stays home) ({heard.FirstOrDefault()})");
            yield return ExitForest();
            foreach (var (id, n) in new[] { ("forest_mushroom", 2), ("rosemary", 1) }) game.Storage.Add(id, n);
            yield return WalkInto(Portal(ScenePortal.Destination.Home));
            yield return AwaitScene("HomeScene");
            t = Tutorial; heard.Clear(); yield return Listen();
            yield return Until(() => RecipeUnlockCards.Shown.Contains("seared_white_mushroom"), 5);
            Check(heard.Any(l => l.Contains("căn nhà cũ")) && game.KnowsRecipe("venison_forest_mushroom") && game.KnowsRecipe("seared_white_mushroom") && game.HasStoryFlag(ChapterOne.M7Lesson),
                  "M7: mark + ingredients home → Hươu om nấm rừng and Nấm trắng áp chảo");
            ChapterOne.DishSold(ChapterOne.Recipe("venison_forest_mushroom"));
            Check(game.StoryMilestone == 8 && game.HasStoryFlag(ChapterOne.M7Done) && game.KnownRecipes.Count == GameSession.StarterRecipes.Length + 9,
                  $"M7 done: nine story dishes known ({game.KnownRecipes.Count})");

            yield return WalkInto(Portal(ScenePortal.Destination.Hub));
            yield return AwaitScene("HubScene");
            yield return IntoForest();
            forest = ChapterOneForest.Instance; t = Tutorial; interaction = Move.GetComponent<PlayerInteraction>();
            var guard = forest.Guard;
            Check(guard != null && guard.gameObject.activeInHierarchy && !guard.IsDead && forest.Cookbook.GlintShown && forest.Cookbook.InteractionPrompt.Contains("đứng gác"),
                  $"M8: the door's skeleton stands guard by day; the cookbook waits ({forest.Cookbook.InteractionPrompt})");
            forest.Cookbook.Interact(Move.gameObject);
            Check(!game.HasStoryFlag(ChapterOne.M8Cookbook), "The cookbook cannot be taken while the guard stands");
            guard.ReceiveHit(10000, Vector2.right);
            yield return Until(() => game.HasStoryFlag(ChapterOne.M8Guard), 3);
            Check(game.HasStoryFlag(ChapterOne.M8Guard) && forest.Cookbook.InteractionPrompt.StartsWith("[F]"), "The guard down: the cookbook can be taken");
            yield return Face(forest.Cookbook, forest.Cookbook.transform.position);
            reached = ReferenceEquals(interaction.GetCurrentTarget(), forest.Cookbook);
            interaction.TryInteract();
            heard.Clear(); yield return Listen();
            yield return Until(() => RecipeUnlockCards.Shown.Contains("berry_glazed_blue_jay"), 5);
            yield return new WaitForSecondsRealtime(.3f);
            Capture("Tutorial28_OldCookbook.png");
            Check(reached && game.HasStoryFlag(ChapterOne.M8Cookbook) && game.StoryItems.Contains(MineDemo.Progression.StoryItems.OldCookbook) &&
                  game.KnowsRecipe("mint_chicken") && game.KnowsRecipe("berry_glazed_blue_jay") && heard.Any(l => l.Contains("Trang này vẫn đọc được")) && heard.Contains("SỔ CÔNG THỨC CŨ"),
                  "[F] in the yard: the old cookbook (keepsake, shown like the jade) teaches Gà bạc hà rừng and Chim giẻ cùi sốt mâm xôi");
            yield return ExitForest();
            ChapterOne.DishSold(ChapterOne.Recipe("mint_chicken"));
            yield return WalkInto(Portal(ScenePortal.Destination.Home));
            yield return AwaitScene("HomeScene");
            t = Tutorial; heard.Clear(); yield return Listen();
            Check(heard.Any(l => l.Contains("chưa biết ai đã viết")) && game.HasStoryFlag(ChapterOne.M8Done) && game.StoryMilestone == 9 && ChapterOne.JournalPage?.title.StartsWith("Mốc 9") == true &&
                  game.KnownRecipes.Count == GameSession.StarterRecipes.Length + 11,
                  $"M8 done at home: the diary page points to the ruins; milestone 9, eleven story dishes ({game.KnownRecipes.Count})");
        }
        {
            t = Tutorial;
            Check(!ChapterOne.MenuLessonDue && !game.KnowsRecipe("premium_greens_salad"), "M9 opens: the menu waits for the ingredients");
            foreach (var (id, n) in new[] { ("venison", 3), ("premium_greens", 2), ("rosemary", 1), ("redcurrant", 1) }) game.Storage.Add(id, n);
            ChapterOne.CountStock();
            Check(ChapterOne.MenuLessonDue, $"M9's ingredients at home ({ChapterOne.Brought(9)}/7): the menu lesson is due");
            t.ChapterBeatAgain(); heard.Clear(); yield return Listen();
            yield return Until(() => RecipeUnlockCards.Shown.Contains("rosemary_venison"), 5);
            Check(heard.Any(l => l.Contains("đặt một bữa tiệc")) && game.KnowsRecipe("premium_greens_salad") && game.KnowsRecipe("rosemary_venison") && game.HasStoryFlag(ChapterOne.M9Lesson),
                  "M9: Salad rau quý lý chua and Hươu nướng hương thảo for the feast's menu");
            ChapterOne.DishSold(ChapterOne.Recipe("premium_greens_salad")); ChapterOne.DishSold(ChapterOne.Recipe("rosemary_venison"));
            Check(ChapterOne.CompareTalkDue, "Both sold: the diary beside the letter is due");
            t.ChapterBeatAgain(); heard.Clear(); yield return Listen();
            Check(heard.Any(l => l.Contains("đoạn cuối đã bị mất")) && game.HasStoryFlag(ChapterOne.M9Done) && game.StoryMilestone == 10 && game.KnownRecipes.Count == GameSession.StarterRecipes.Length + 13,
                  $"M9 done: one stretch of the route is missing; milestone 10, thirteen story dishes ({game.KnownRecipes.Count})");
            game.StoryCounters[ChapterOne.DogHomeDay] = ChapterOne.Today - 1;
            Check(ChapterOne.DogMorningDue, "A night after it came home: the dog's morning is due");
            t.ChapterBeatAgain(); heard.Clear(); yield return Listen();
            Check(heard.Any(l => l.Contains("Chân còn đau")) && game.HasStoryFlag(ChapterOne.DogRested), "The next morning the Player tells the dog to rest until it is well");

            yield return WalkInto(Portal(ScenePortal.Destination.Hub));
            yield return AwaitScene("HubScene");
            yield return IntoForest();
            var forest = ChapterOneForest.Instance; t = Tutorial; interaction = Move.GetComponent<PlayerInteraction>();
            Check(forest.Rubbing != null && forest.Rubbing.GlintShown && forest.Rubbing.InteractionPrompt != null && forest.Dog == null && WhiteDog.Instance == null,
                  $"M10: the ruin wall at the final return point shows ({forest.Rubbing?.InteractionPrompt}); the dog stays home");
            yield return Face(forest.Rubbing, forest.Rubbing.transform.position);
            bool reached = ReferenceEquals(interaction.GetCurrentTarget(), forest.Rubbing);
            interaction.TryInteract();
            heard.Clear(); var listening = StartCoroutine(Listen());
            yield return Until(() => t.GiftShown, 10);
            bool revealed = t.GiftShown;
            yield return new WaitForSecondsRealtime(1.5f);
            Capture("Tutorial31_RubbingReveal.png");
            yield return listening;
            yield return Until(() => RecipeUnlockCards.Shown.Contains("hunters_feast"), 5);
            Check(reached && revealed && heard.Contains("BẢN CHÀ DẤU PHẾ TÍCH") && game.HasStoryFlag(ChapterOne.M10Rubbing) && game.StoryItems.Contains(MineDemo.Progression.StoryItems.RuinRubbing) && game.KnowsRecipe("hunters_feast") &&
                  heard.Any(l => l.Contains("trùng với dấu trong nhật ký")),
                  "[F] at the ruins: the rubbing (shown like the jade) and Đại tiệc thợ săn");
            var end = FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).OrderBy(p => Vector2.Distance(p.transform.position, forest.Rubbing.transform.position)).First();
            yield return Face(end, end.transform.position);
            Move.GetComponent<PlayerInteraction>().TryInteract();
            yield return OutOfForest();
            Check(SceneManager.GetActiveScene().name == "HubScene", "The 1000 m return point takes the Player back to the village");

            ChapterOne.DishSold(ChapterOne.Recipe("hunters_feast")); ChapterOne.DishSold(ChapterOne.Recipe("forest_greens_soup"));
            Check(!game.HasStoryFlag(ChapterOne.M10Feast) && ChapterOne.FeastSold(ChapterOne.M10ShiftFeast) == 1, "One feast and a soup: the feast shift is not done");
            game.StoryCounters[ChapterOne.M10ShiftDay] = ChapterOne.Today - 1;
            Check(ChapterOne.FeastSold(ChapterOne.M10ShiftFeast) == 0, "Another day starts the count again");
            ChapterOne.DishSold(ChapterOne.Recipe("hunters_feast")); ChapterOne.DishSold(ChapterOne.Recipe("hunters_feast"));
            ChapterOne.DishSold(ChapterOne.Recipe("premium_greens_salad")); ChapterOne.DishSold(ChapterOne.Recipe("mixed_forest_berries"));
            Check(game.HasStoryFlag(ChapterOne.M10Feast) && ChapterOne.FeastTalkDue, "2 feasts, a greens dish and a fruit dish in one shift: the celebration is due");
            yield return WalkInto(Portal(ScenePortal.Destination.Home));
            yield return AwaitScene("HomeScene");
            t = Tutorial; heard.Clear(); yield return Listen();
            Check(heard.Any(l => l.Contains("cùng nói về một đoàn")) && heard.Any(l => l.Contains("ở cảng")) && heard.Any(l => l.Contains("Chó trắng")) &&
                  game.HasStoryFlag(ChapterOne.M10Done) && game.StoryMilestone == ChapterOne.ChapterDone && ChapterOne.JournalPage?.title.StartsWith("Chương 1") == true &&
                  game.KnownRecipes.Count == GameSession.StarterRecipes.Length + 14,
                  $"M10 done: the letter, the diary and the rubbing speak of one expedition; the port is next; chapter one complete with {game.KnownRecipes.Count} dishes (the bear stew stays a side branch)");
        }

        File.WriteAllLines(Path.Combine(output, "Tutorial.txt"), report);
        Application.Quit(failed == 0 ? 0 : 1);
    }
}
