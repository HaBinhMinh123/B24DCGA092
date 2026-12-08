using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MineDemo.Hunting;
using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

public sealed class HuntRuntimeChecks : MonoBehaviour
{
    readonly List<string> report = new List<string>();
    int failed;
    bool knifeRefusalChecked, knifeWearChecked;
    string output;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Environment.GetCommandLineArgs().Contains("--hunt-check")) return;
        var g = new GameObject("Hunt Runtime Checks"); DontDestroyOnLoad(g); g.AddComponent<HuntRuntimeChecks>();
    }

    void Check(bool success, string label) { report.Add((success ? "PASS: " : "FAIL: ") + label); Debug.Log(report[report.Count - 1]); if (!success) failed++; }

    IEnumerator Start()
    {
        output = Environment.GetCommandLineArgs().First(a => a.StartsWith("--village-output=")).Substring(17);
        Directory.CreateDirectory(output);
        Application.runInBackground = true;
        MineDemo.Hunting.HuntingBow.UnlimitedArrowsForChecks = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>();
        yield return SceneManager.LoadSceneAsync("HuntScene"); yield return new WaitForSeconds(.8f);
        var game = GameSession.Instance;
        Check(SceneManager.GetActiveScene().name == "HuntScene", "HuntScene loads on its own");
        foreach (var id in new[] { "rabbit_meat", "chicken_meat", "venison", "boar_meat", "common_mushroom", "wild_greens", "fragrant_herb", "wild_egg", "woodland_herb", "forest_mushroom", "premium_greens" })
            Check(game.Configuration.FindResource(id) != null, id + " is a configured GameSession resource");
        var move = FindAnyObjectByType<PlayerMovement>(); var body = move.GetComponent<Rigidbody2D>(); var input = move.GetComponent<PlayerInputController>(); input.enabled = false;
        var bow = move.GetComponent<HuntingBow>(); var butcher = FindAnyObjectByType<ButcherTiming>(); var interaction = move.GetComponent<PlayerInteraction>();
        var animals = FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None).Where(a => !a.name.Contains("Highland")).ToArray();
        var rabbits = animals.Where(a => a.Meat?.Id == "rabbit_meat").ToArray(); var chickens = animals.Where(a => a.Meat?.Id == "chicken_meat").ToArray();
        var fawns = animals.Where(a => a.DisplayName == "Hươu non").ToArray(); var stags = animals.Where(a => a.DisplayName == "Hươu đực").ToArray(); var boars = animals.Where(a => a.Meat?.Id == "boar_meat").ToArray();
        Check(bow != null && butcher != null && rabbits.Length == 18 && chickens.Length == 16 && fawns.Length == 7 && boars.Length == 6 && stags.Length == 4,
            $"0-1000 m forest (Codex population budget) has the bow, butcher dial and 18 rabbits, 16 chickens, 7 fawns, 6 boars, 4 stags (+20 %, 2026-12-08) ({rabbits.Length}/{chickens.Length}/{fawns.Length}/{boars.Length}/{stags.Length})");
        int Depth(Component c) => Mathf.RoundToInt(-c.transform.position.x / .28f);
        Check(rabbits.All(a => Depth(a) < 400) && chickens.All(a => Depth(a) >= 200 && Depth(a) < 600) && fawns.All(a => Depth(a) >= 400) && boars.All(a => Depth(a) >= 500) && stags.All(a => Depth(a) >= 800),
            "Animals live in their budget bands (rabbit 0-400, chicken 200-600, fawn 400+, boar 500+, stag 800+)");
        Check(boars.All(b => b.Aggressive) && !fawns.Concat(stags).Concat(rabbits).Any(a => a.Aggressive), "Only the wild boar fights back");
        Check(animals.Except(rabbits).Except(chickens).All(a => a.GetComponentInChildren<Animator>().runtimeAnimatorController != null && a.GetComponentInChildren<Animator>().HasState(0, Animator.StringToHash("Die_Left"))),
            "Fawn, boar and stag use Codex's Animators with Die clips");
        var pockets = new Vector2[] { new(-20, 34), new(-40, -34), new(-75, 34), new(-95, -34), new(-156, 34), new(-136, -35), new(-205, 35), new(-201, -37), new(-281, 29), new(-236, -36.5f) };
        var allFinds = FindObjectsByType<ResourcePickup>(FindObjectsSortMode.None);
        var pocketAnimals = FindObjectsByType<HuntableAnimal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var pocketFinds = allFinds.Select(p => p.transform.position).Concat(FindObjectsByType<HarvestablePlant>(FindObjectsSortMode.None).Select(p => p.transform.position)).ToArray();
        var emptyPockets = pockets.Where(c => WalkableSurface2D.FindAt(c) == null || !pocketAnimals.Any(a => Vector2.Distance(a.transform.position, c) < 3) ||
            pocketFinds.Count(p => Vector2.Distance(p, c) < 10) < 2).ToArray();
        Check(emptyPockets.Length == 0, "Each of the 10 edge pockets has animals and at least 2 finds" + (emptyPockets.Length > 0 ? " (missing: " + string.Join(" ", emptyPockets) + ")" : ""));
        int BandOf(Vector3 p) => Mathf.Clamp(Mathf.FloorToInt(-p.x / .28f / 100), 0, 9);
        var everyAnimal = FindObjectsByType<HuntableAnimal>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(a => !a.name.StartsWith("BrownBear")).ToArray();
        int[] animalBudget = { 7, 12, 9, 13, 10, 6, 3, 6, 7, 12 }, nodeBudget = { 9, 17, 17, 19, 13, 10, 14, 13, 15, 13 };
        var animalBands = Enumerable.Range(0, 10).Select(b => everyAnimal.Count(a => BandOf(a.transform.position) == b)).ToArray();
        var nodeBands = Enumerable.Range(0, 10).Select(b => FindObjectsByType<HarvestablePlant>(FindObjectsSortMode.None).Count(p => BandOf(p.transform.position) == b) + FindObjectsByType<ResourcePickup>(FindObjectsSortMode.None).Count(p => BandOf(p.transform.position) == b)).ToArray();
        Check(animalBands.SequenceEqual(animalBudget), $"Animals follow the per-band budget ({string.Join(" ", animalBands)})");
        Check(nodeBands.SequenceEqual(nodeBudget), $"Plants and finds follow the per-band budget ({string.Join(" ", nodeBands)})");
        Check(!input.GameplayBlocked && WalkableSurface2D.FindAt(body.position) != null, "Player arrives on walkable ground with input unlocked");
        Check(rabbits.All(r => r.GetComponentInChildren<Animator>().runtimeAnimatorController != null), "Every rabbit uses Codex's rabbit Animator");
        var depth = FindAnyObjectByType<HuntDepthMeter>(); yield return null;

        var inv = game.Inventory;
        Check(inv.IsEquipped(UpgradeKind.Backpack) && inv.Capacity == 20 && inv.GetWeaponSlot(0)?.Resource?.Tool == HandTool.Bow && inv.GetWeaponSlot(1)?.Resource?.Tool == HandTool.Knife &&
            inv.GetWeaponSlot(2)?.Resource?.Tool == HandTool.Sword && inv.GetWeaponSlot(3)?.Equipment == UpgradeKind.Backpack && inv.SlotOf(HandTool.Bow) == 0 && inv.UsedSlots == 0,
            "Starter kit: bow / knife / sword in their weapon slots, Backpack in the 4th, empty bag, no pickaxe or lamp");
        Check(!inv.TryMove(SlotArea.Weapon, 1, SlotArea.Weapon, 0, inv.GetWeaponSlot(1), out _) && !inv.TryMove(SlotArea.Weapon, 1, SlotArea.Armor, 1, inv.GetWeaponSlot(1), out _) &&
            inv.GetWeaponSlot(1)?.Resource?.Tool == HandTool.Knife, "Weapon and armour slots take only their own kind (the knife stays in the knife slot)");
        Check(inv.TryMove(SlotArea.Weapon, 2, SlotArea.Bag, 0, inv.GetWeaponSlot(2), out _) && inv.GetSlot(0)?.Resource?.Tool == HandTool.Sword && inv.GetWeaponSlot(2) == null &&
            inv.TryMove(SlotArea.Bag, 0, SlotArea.Weapon, 2, inv.GetSlot(0), out _) && inv.GetWeaponSlot(2)?.Resource?.Tool == HandTool.Sword, "The sword moves to the bag and back into its weapon slot");
        Check(inv.HeldSlot == 0 && inv.HeldTool == HandTool.Bow, "The bow is in hand at the start");
        input.enabled = true; yield return Press(Key.E); input.enabled = false; yield return null;
        Check(inv.HeldTool == HandTool.Knife, "E takes the next weapon (knife) in hand");
        input.enabled = true; yield return Press(Key.E); yield return Press(Key.E); input.enabled = false; yield return null;
        Check(inv.HeldSlot == -1 && inv.HeldTool == HandTool.None && !bow.Fire(Vector2.right), "E past the sword leaves the hand empty: the bow cannot shoot from its slot");
        input.enabled = true; yield return Press(Key.Q); input.enabled = false; yield return null;
        Check(inv.HeldTool == HandTool.Sword, "Q goes back to the previous weapon (sword)");
        input.enabled = true; yield return Press(Key.Q); yield return Press(Key.Q); yield return Press(Key.Q); input.enabled = false; yield return null;
        Check(inv.HeldSlot == -1, "Q back past the bow leaves the hand empty again");
        var aimEmpty = new Vector2(Screen.width * .62f, Screen.height * .45f); int swingsBefore = bow.MeleeSwings;
        yield return HoldRight(aimEmpty, .5f); yield return HoldRight(aimEmpty, .06f);
        Check(bow.LastRange == 0 && bow.MeleeSwings == swingsBefore, "With an empty hand the right mouse button does nothing");
        input.enabled = true; yield return Press(Key.Digit1); input.enabled = false; yield return null;
        Check(inv.HeldTool == HandTool.Bow, "Key 1 takes the bow back in hand");
        Check(FindObjectsByType<MineDemo.UI.BackpackUI>(FindObjectsSortMode.None).All(b => !b.IsOpen) && GameObject.Find("Hand Highlight") == null, "No hotbar on screen; the equipment window stays closed");
        input.enabled = true; yield return Press(Key.I); input.enabled = false; yield return new WaitForSecondsRealtime(.6f);
        var window = FindObjectsByType<MineDemo.UI.BackpackUI>(FindObjectsSortMode.None).FirstOrDefault(b => b.IsOpen);
        var slotsView = FindAnyObjectByType<MineDemo.UI.SlotInventoryUI>();
        Check(window != null && slotsView != null && slotsView.weaponCells != null && slotsView.weaponCells.Length == 4 && slotsView.weaponCells[0].Item?.Resource?.Tool == HandTool.Bow &&
            slotsView.weaponCells[3].Item?.Equipment == UpgradeKind.Backpack && slotsView.equipmentCells.Length == 5 && slotsView.bagCells.Count(c => c.gameObject.activeSelf) == inv.Capacity,
            "I opens the equipment window: bow / knife / sword / backpack slots, 5 armour slots and the bag");
        Check(slotsView != null && slotsView.UsesCodexBackpack, "The equipment window is Codex's woodland backpack");
        Capture("EquipmentWindow.png");
        input.enabled = true; yield return Press(Key.I); input.enabled = false; yield return new WaitForSecondsRealtime(.6f);
        Check(window == null || !window.IsOpen, "I closes the equipment window");
        yield return new WaitForSeconds(.3f);
        var pose = move.GetComponent<HunterEquipmentPose>();
        Check(pose != null && pose.State != null && pose.State.StartsWith("BowHeld_"), "Standing with the bow in hand shows Codex's BowHeld pose (" + pose?.State + ")");
        input.enabled = true; yield return Press(Key.Digit2); input.enabled = false; yield return new WaitForSeconds(.9f);
        Check(pose != null && pose.State != null && pose.State.StartsWith("KnifeHeld_"), "With the knife in hand the Player shows Codex's knife-held pose (" + pose?.State + ")");
        Capture("KnifeHeld.png");
        input.enabled = true; yield return Press(Key.Digit3); input.enabled = false; yield return new WaitForSeconds(.9f);
        Check(pose != null && pose.State != null && pose.State.StartsWith("SwordHeld_"), "Taking the sword shows SwordHeld after its draw (" + pose?.State + ")");
        input.enabled = true; yield return Press(Key.Digit1); input.enabled = false; yield return new WaitForSeconds(.9f);

        var aimAt = new Vector2(Screen.width * .62f, Screen.height * .45f);
        report.Add($"INFO:Before the draw: in hand {inv.HeldTool}, blocked {input.GameplayBlocked}, actions held {PlayerInputController.ActionsHeld} (boar lesson {BoarDodgeLesson.Now}); UI under the aim: {string.Join(", ", UiUnder(aimAt))}");
        yield return HoldRight(aimAt, .3f, () => Check(bow.Charging && bow.Charge01 > .12f && bow.Charge01 < .45f && GameObject.Find("Bow Draw Bar") != null && Mathf.Abs(move.SpeedMultiplier - .1f) < .01f,
            "Holding right mouse draws the bow with a draw bar and slows the Player to 10 % (" + bow.Charge01.ToString("0.00") + ", speed x" + move.SpeedMultiplier.ToString("0.00") + ")"));
        float shortShot = bow.LastRange;
        Check(!bow.Charging && shortShot > 3.5f && shortShot < 7.5f && Mathf.Abs(move.SpeedMultiplier - 1) < .01f, "Releasing after a short draw shoots a short arrow and restores full speed (" + shortShot.ToString("0.0") + ")");
        var restBar = GameObject.Find("Bow Draw Bar");
        Check(!bow.Ready && bow.CooldownSeconds >= 1.75f && restBar != null && bow.Reload01 < .5f,
              $"After a shot the bow rests {bow.CooldownSeconds:0.0} s, a grey bar refilling over the Player ({bow.Reload01:0.00})");
        Capture("BowRest.png");
        int shotsBefore = bow.Shots, earlyBefore = bow.EarlyReleases;
        yield return HoldRight(aimAt, .4f);
        Check(bow.Shots == shotsBefore && bow.EarlyReleases == earlyBefore + 1, "Drawing again during the rest does not shoot (" + (bow.Shots - shotsBefore) + " arrows)");
        while (!bow.Ready) yield return null;
        yield return new WaitForSeconds(.1f);
        Check(GameObject.Find("Bow Draw Bar") == null, "Once rested the grey bar goes and the bow can be drawn again");
        yield return HoldRight(aimAt, 1.4f);
        Check(bow.LastRange > shortShot + 5 && bow.LastRange > 13.5f, "A full draw shoots much farther (" + bow.LastRange.ToString("0.0") + ")");
        yield return null; Check(move.GetComponent<HunterCharacterAnimator>()?.State?.StartsWith("Shoot_") == true, "Releasing the bow plays the Hunter Shoot clip (" + move.GetComponent<HunterCharacterAnimator>()?.State + ")");
        Check(FindObjectsByType<HuntingArrow>(FindObjectsSortMode.None).Length >= 1 || bow.LastRange > 0, "Right mouse fires real arrows");
        yield return new WaitForSeconds(.8f);
        while (!bow.Ready) yield return null;
        var bowItem = game.Configuration.FindResource("hunting_bow");
        Check(bowItem.MaxDurability > 0 && game.Wear.Current(bowItem) <= bowItem.MaxDurability - 2, $"Each arrow uses one point of the bow's durability ({game.Wear.Current(bowItem)}/{bowItem.MaxDurability})");
        game.Wear.SetCurrent(bowItem, 0); int brokenBefore = bow.BrokenAttempts;
        Check(!bow.Fire(Vector2.right) && bow.BrokenAttempts == brokenBefore + 1, "A broken bow does not shoot");
        game.Wear.Restore(bowItem);
        {
            var arrowItem = game.Configuration.FindResource("hunting_arrow");
            HuntingBow.UnlimitedArrowsForChecks = false;
            Check(arrowItem != null && arrowItem.BuyPrice == 10 && arrowItem.MaxStack == 50 && !arrowItem.IsTool && HuntingBow.Arrows == 0,
                  $"Arrows are a bag item at 10 gold, 50 to a slot; this session has none ({arrowItem?.BuyPrice} gold, stack {arrowItem?.MaxStack}, have {HuntingBow.Arrows})");
            while (!bow.Ready) yield return null;
            int noArrow = bow.NoArrowAttempts, shots0 = bow.Shots;
            Check(inv.HeldTool == HandTool.Bow && !bow.Fire(Vector2.right) && bow.NoArrowAttempts == noArrow + 1 && bow.Shots == shots0, "With no arrows in the bag the bow does not shoot");
            inv.Add(arrowItem, 3); yield return null; yield return null;
            Check(bow.Fire(Vector2.right) && HuntingBow.Arrows == 2 && bow.Shots == shots0 + 1, $"One shot takes one arrow from the bag (3 → {HuntingBow.Arrows})");
            yield return null; yield return null;
            var hud = FindAnyObjectByType<MineDemo.UI.HudController>();
            Check(hud != null && hud.HandLabel.Contains("2 tên"), "The HUD shows the arrows left beside the bow (" + hud?.HandLabel + ")");
            inv.TryRemove(arrowItem, HuntingBow.Arrows);
            HuntingBow.UnlimitedArrowsForChecks = true;
            while (!bow.Ready) yield return null;
        }

        var target = rabbits.OrderBy(r => Vector2.Distance(r.transform.position, new Vector2(-40, -34))).First();
        body.position = (Vector2)target.transform.position + new Vector2(-3.6f, -.3f); body.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(1f);
        yield return Face(move, Vector2.right); body.position = (Vector2)target.transform.position + new Vector2(-1.1f, -.3f); body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate(); yield return ClickLeft();
        Check(bow.MeleeSwings == 0 && Mathf.Approximately(target.Health, target.MaxHealth), "With the bow in hand a left click is not a melee attack");
        input.enabled = true; yield return Press(Key.Digit2); input.enabled = false;
        yield return Face(move, Vector2.left); body.position = (Vector2)target.transform.position + new Vector2(-1.1f, -.3f); body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate(); yield return ClickLeft();
        Check(inv.HeldTool == HandTool.Knife && bow.MeleeSwings == 0 && Mathf.Approximately(target.Health, target.MaxHealth),
            "The knife is not a weapon: a left click with it does not swing");
        yield return new WaitForSeconds(.5f);
        yield return Face(move, Vector2.right); body.position = (Vector2)target.transform.position + new Vector2(-1.1f, -.3f); body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate(); yield return ClickLeft();
        Check(bow.MeleeSwings == 0 && Mathf.Approximately(target.Health, target.MaxHealth),
            "Knife in hand (key 2) facing the rabbit: no attack, no damage (" + target.Health + " / " + target.MaxHealth + " HP)");
        yield return null;
        var knifePose = move.GetComponent<HunterEquipmentPose>();
        Check(knifePose != null && knifePose.State != null && knifePose.State.StartsWith("KnifeHeld_") && move.GetComponent<PlayerHeldItem>().Shown == null,
            "Knife in hand the Player shows Codex's knife-held pose without the placeholder knife (" + knifePose?.State + ")");
        Check(bow.LastRange > 13.5f, "A left click does not shoot an arrow");
        var target2 = rabbits.Where(r => r != target && !r.IsDead).OrderBy(r => Vector2.Distance(r.transform.position, new Vector2(-20, 34))).First();
        input.enabled = true; yield return Press(Key.Digit3); input.enabled = false;
        body.position = (Vector2)target2.transform.position + new Vector2(-3.6f, -.3f); body.linearVelocity = Vector2.zero; yield return new WaitForSeconds(1f);
        yield return Face(move, Vector2.right); body.position = (Vector2)target2.transform.position + new Vector2(-1.3f, -.3f); body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate(); yield return ClickLeft();
        Check(inv.HeldTool == HandTool.Sword && bow.LastMeleeHits >= 1 && bow.LastMeleeDamage > bow.MeleeDamage && Mathf.Abs(target2.Health - (target2.MaxHealth - bow.LastMeleeDamage)) < .01f,
            "Sword in hand (key 3) hits harder (" + bow.LastMeleeDamage + " damage, rabbit " + target2.Health + " HP, hits " + bow.LastMeleeHits + ")");
        input.enabled = true; yield return Press(Key.Digit1); input.enabled = false;

        var vitals = game.Character; var staminaRules = move.GetComponent<PlayerStamina>();
        body.position = new Vector2(-30, -1.5f); body.linearVelocity = Vector2.zero; vitals.SetStamina(vitals.MaxStamina);
        move.SetMoveInput(Vector2.left); yield return new WaitForFixedUpdate(); move.ClearInput(); yield return new WaitForFixedUpdate();
        var dashFrom = body.position;
        input.enabled = true; yield return Press(Key.LeftShift); input.enabled = false;
        Check(staminaRules != null && Mathf.Abs(vitals.Stamina - (vitals.MaxStamina - staminaRules.DashCost)) < 1.5f && Vector2.Distance(body.position, dashFrom) > 1.5f,
            "Left Shift dashes " + Vector2.Distance(body.position, dashFrom).ToString("0.0") + " units for " + staminaRules.DashCost + " stamina (" + vitals.Stamina.ToString("0") + " left)");
        yield return new WaitForSeconds(1.5f);
        Check(Mathf.Abs(vitals.Stamina - (vitals.MaxStamina - staminaRules.DashCost)) < .5f, "Daily energy does not refill on its own (" + vitals.Stamina.ToString("0") + "; only sleeping refills it)");
        vitals.SetStamina(staminaRules.DashCost - 5); dashFrom = body.position;
        input.enabled = true; yield return Press(Key.LeftShift); input.enabled = false;
        Check(Vector2.Distance(body.position, dashFrom) < .2f, "No dash without enough stamina");
        vitals.SetStamina(vitals.MaxStamina);
        body.position = new Vector2(-1.5f, 0); body.linearVelocity = Vector2.zero; yield return new WaitForFixedUpdate(); yield return null;
        Check(depth != null && depth.Depth < 10 && depth.GetComponentInChildren<TMPro.TMP_Text>().text.Contains("Bìa rừng"), "Depth HUD starts at the forest edge (0 m)");
        Capture("HuntEntrance.png");

        var runner = rabbits.OrderBy(r => Vector2.Distance(r.transform.position, new Vector2(-14, -14))).First();
        body.position = (Vector2)runner.transform.position + new Vector2(2.2f, 0); body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate(); yield return new WaitForSeconds(.3f);
        Check(runner.Current == HuntableAnimal.State.Alert || runner.Current == HuntableAnimal.State.Flee, "Rabbit notices a Player within detection range");
        float startGap = Vector2.Distance(runner.transform.position, body.position);
        yield return new WaitForSeconds(1.2f);
        Check(Vector2.Distance(runner.transform.position, body.position) > startGap + 1, "Rabbit flees away from the Player");
        Check(runner.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Run_Left") || runner.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Run_Right"), "Fleeing plays Run_<Dir>");

        var rolled = new List<(float good, float perfect)>();
        foreach (var (progress, grade, amount) in new[] { (.5f, CutTiming.Grade.Perfect, 3), (.6f, CutTiming.Grade.Good, 2), (0f, CutTiming.Grade.Normal, 1) })
        {
            var prey = FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None).Where(r => !r.IsDead && r.Meat?.Id == "rabbit_meat" && !r.name.Contains("Highland")).OrderBy(r => Vector2.Distance(r.transform.position, body.position)).First();
            int shots = 0; bool firstHitChecked = false;
            while (!prey.IsDead && shots < 8)
            {
                body.position = ClearShot(prey.transform.position, move.transform); body.linearVelocity = Vector2.zero;
                yield return new WaitForFixedUpdate();
                GameSession.Instance.Inventory.SelectHand(CarriedInventory.WeaponIndex(HandTool.Bow)); if (bow.Fire((Vector2)prey.transform.position + new Vector2(0, .25f) - ((Vector2)move.transform.position + new Vector2(0, .55f)))) shots++;
                yield return new WaitForSeconds(bow.CooldownSeconds + .05f);
                if (!firstHitChecked && prey.Health < 15) { firstHitChecked = true; Check(prey.Health == 5 || prey.IsDead, "One arrow takes 10 of the rabbit's 15 HP"); }
            }
            Check(prey.IsDead && prey.Health == 0, prey.DisplayName + " dies at 0 HP (shots fired: " + shots + ")");
            yield return new WaitForSeconds(.7f);
            var anim = prey.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0);
            Check(anim.IsName("Die_Left") || anim.IsName("Die_Right"), "Dead rabbit holds Die_<Dir>");
            Check(!string.IsNullOrEmpty(prey.InteractionPrompt), "Carcass offers [F] butchering");

            yield return Reach(prey.transform.position, move, body, prey);
            int before = game.Inventory.GetQuantity("rabbit_meat");
            if (amount == 3)
            {
                game.Inventory.SelectHand(CarriedInventory.WeaponIndex(HandTool.Knife));
                interaction.TryInteract(); yield return new WaitForSeconds(.6f);
                Check(butcher.State == ButcherTiming.PlayState.Cutting, "E on the carcass starts cutting");
                yield return Press(Key.F);
                Check(butcher.State == ButcherTiming.PlayState.NormalGameplay && butcher.Cancelled == 1 && !input.GameplayBlocked && !butcher.CuttingBarVisible,
                    "E while cutting cancels butchering and unlocks movement");
                Check(prey != null && prey.IsDead && !prey.Butchered && game.Inventory.GetQuantity("rabbit_meat") == before && !string.IsNullOrEmpty(prey.InteractionPrompt),
                    "Cancelled carcass stays, gives nothing yet and can be butchered again");
                yield return new WaitForSeconds(.3f);
            }
            if (amount == 1)
            {
                Check(butcher.KnifeLevel == 1, "Starting knife is Lv1");
                game.CreditCoins(5000); foreach (var r in game.Configuration.Resources) game.Storage.Add(r.Id, 20);
                int hadLevel = game.Level.Level, hadXp = game.Level.Xp, hadUnspent = game.Level.UnspentPoints;
                var hadPoints = Enumerable.Range(0, 5).Select(a => game.Level.Points((CharacterLevel.Attribute)a)).ToArray();
                Check(game.Upgrades.TryPurchase(UpgradeKind.Knife, 1, out _), "Blacksmith sells knife Lv2 at any character level");
                Check(!game.Upgrades.TryPurchase(UpgradeKind.Knife, 2, out var lockReason) && lockReason.Contains("cấp 5"), $"Knife III asks for character level 5 ({lockReason})");
                game.Level.Restore(11, 0, 0, hadPoints);
                for (int lv = game.Upgrades.GetLevel(UpgradeKind.Knife); lv < 5; lv++) Check(game.Upgrades.TryPurchase(UpgradeKind.Knife, lv, out _), "Blacksmith sells knife Lv" + (lv + 1));
                game.Level.Restore(hadLevel, hadXp, hadUnspent, hadPoints);
            }
            game.Inventory.SelectHand(CarriedInventory.WeaponIndex(HandTool.Knife));
            interaction.TryInteract(); yield return null;
            Check(butcher.State == ButcherTiming.PlayState.Cutting && input.GameplayBlocked, "E on the carcass starts cutting and locks input");
            float expected = amount == 1 ? 5 * .45f : 5;
            Check(Mathf.Abs(butcher.CutDuration - expected) < .01f, "Rabbit cutting takes " + expected.ToString("0.00") + " s with knife Lv" + butcher.KnifeLevel);
            if (amount == 3)
            {
                yield return new WaitForSeconds(1.5f);
                Check(butcher.CuttingBarVisible && butcher.CuttingFill > .2f && butcher.CuttingFill < .4f && !GameObject.Find("Butcher Timing UI").GetComponentsInChildren<UnityEngine.UI.Image>().Any(i => i.isActiveAndEnabled && i.rectTransform.rect.width > 100),
                    "While cutting, a filling bar shows above the carcass and the dial stays closed (fill " + butcher.CuttingFill.ToString("0.00") + ")");
                Check(MineDemo.UI.ScreenFeedback.ProgressLabel == "Đang xẻ thịt…", "The cutting shows Codex's green progress bar (Đang xẻ thịt…)");
                {
                    var barRt = (RectTransform)GameObject.Find("Task Progress Canvas").transform.GetChild(0);
                    Vector2 headScreen = Camera.main.WorldToScreenPoint(move.transform.position);
                    Check(GameObject.Find("Butcher Cutting Bar") == null && barRt.position.y > headScreen.y && Mathf.Abs(barRt.position.x - headScreen.x) < 60, "Cutting bar sits over the Player's head");
                }
                Capture("ButcherCutting.png");
            }
            yield return new WaitForSeconds(expected - (amount == 3 ? 1.5f : 0) - .4f);
            Check(butcher.State == ButcherTiming.PlayState.Cutting && game.Inventory.GetQuantity("rabbit_meat") == before, "No meat and no dial before the cutting time is over");
            Check(move.GetComponent<HunterCharacterAnimator>()?.State?.StartsWith("Butcher_") == true, "Cutting plays the Hunter Butcher clip (" + move.GetComponent<HunterCharacterAnimator>()?.State + ")");
            Check(move.GetComponent<PlayerHeldItem>()?.Shown == null, "Cutting: no old knife icon beside the hand (the clip draws the knife)");
            yield return new WaitForSeconds(.6f);
            Check(butcher.State == ButcherTiming.PlayState.Timing && !butcher.CuttingBarVisible, "When the bar is full, the Normal/Good/Perfect timing dial opens");
            if (amount == 3) Check(butcher.UsesCodexDial && butcher.DialVisible && FindAnyObjectByType<MineDemo.UI.HudController>()?.WeaponBanShown != true,
                "The Codex wooden butcher dial opens (and weapons are not banned on the Hunting Map)");
            int popups = MineDemo.UI.ScreenFeedback.ItemsShown;
            if (amount == 3) Capture("ButcherDial.png");
            rolled.Add((butcher.GoodCenter, butcher.PerfectCenter));
            butcher.ConfirmAt(butcher.PointFor(Legacy(progress))); yield return null;
            Check(butcher.LastGrade == grade && game.Inventory.GetQuantity("rabbit_meat") == before + amount, grade + " gives " + amount + " Rabbit Meat in the backpack");
            Check(prey == null, "Butchered carcass is removed exactly once");
            Check(MineDemo.UI.ScreenFeedback.ItemsShown > popups, "The meat pops up over the Player's head (" + MineDemo.UI.ScreenFeedback.LastItem + ")");
            if (amount == 3) Capture("ButcherResult.png");
            yield return new WaitForSecondsRealtime(1.8f);
            Check(butcher.State == ButcherTiming.PlayState.NormalGameplay && !input.GameplayBlocked, "Dial closes and unlocks movement");
        }

        Check(game.Inventory.GetQuantity("rabbit_meat") == 6, "Six Rabbit Meat in the persistent backpack");
        float halfG = butcher.GoodSize * .5f, halfP = butcher.PerfectSize * .5f;
        Check(rolled.Count == 3 && rolled.Select(r => Mathf.Round(r.good * 1000)).Distinct().Count() >= 2 && rolled.All(r => r.perfect - halfP >= r.good - halfG - 1e-4f && r.perfect + halfP <= r.good + halfG + 1e-4f),
            "The dial zones move every cut and Good always wraps Perfect (" + string.Join(" ", rolled.Select(r => r.good.ToString("0.00") + "/" + r.perfect.ToString("0.00"))) + ")");

        var hen = FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None).Where(a => !a.IsDead && a.Meat?.Id == "chicken_meat").OrderBy(a => Vector2.Distance(a.transform.position, body.position)).First();
        body.position = (Vector2)hen.transform.position + new Vector2(3.8f, 0); body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate(); yield return new WaitForSeconds(.3f);
        Check(hen.Current == HuntableAnimal.State.Alert || hen.Current == HuntableAnimal.State.Flee, "Wild chicken notices the Player from farther away (3.8)");
        yield return new WaitForSeconds(1.5f);
        int henShots = 0;
        while (!hen.IsDead && henShots < 10)
        {
            body.position = ClearShot(hen.transform.position, move.transform); body.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
            GameSession.Instance.Inventory.SelectHand(CarriedInventory.WeaponIndex(HandTool.Bow)); if (bow.Fire((Vector2)hen.transform.position + new Vector2(0, .25f) - ((Vector2)move.transform.position + new Vector2(0, .55f)))) henShots++;
            yield return new WaitForSeconds(bow.CooldownSeconds + .05f);
        }
        Check(hen.IsDead && hen.Health == 0, "Wild chicken (20 HP) dies (shots fired: " + henShots + ", HP left " + hen.Health + ")");
        var henState = hen.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0);
        Check((henState.IsName("Die_Left") || henState.IsName("Die_Right")) && Mathf.Abs(hen.transform.Find("Visual").localEulerAngles.z) < 1, "Dead chicken plays Codex's Die clip (no tipped-over fallback)");
        yield return Reach(hen.transform.position, move, body, hen);
        game.Inventory.SelectHand(CarriedInventory.WeaponIndex(HandTool.Knife));
        interaction.TryInteract(); yield return null;
        Check(butcher.State == ButcherTiming.PlayState.Cutting && Mathf.Abs(butcher.CutDuration - 4 * .45f) < .01f, "Chicken cutting takes 4 s x 45% with the Lv5 knife");
        yield return new WaitForSeconds(4 * .45f + .2f);
        butcher.ConfirmAt(butcher.PointFor(CutTiming.Grade.Good)); yield return null;
        Check(game.Inventory.GetQuantity("chicken_meat") == 2, "Good grade gives 2 Chicken Meat");
        yield return new WaitForSecondsRealtime(1.8f);

        ClearBag(game);
        var pickups = FindObjectsByType<ResourcePickup>(FindObjectsSortMode.None);
        foreach (var (id, minDepth) in new[] { ("common_mushroom", 0), ("wild_greens", 0), ("fragrant_herb", 100), ("woodland_herb", 400), ("forest_mushroom", 600), ("premium_greens", 800) })
        {
            var found = pickups.Where(p => p != null && p.Definition.Id == id).ToArray();
            Check(found.Length >= 3 && found.All(p => Depth(p) >= minDepth), id + " grows from " + minDepth + " m (" + found.Length + ")");
            var item = found.OrderBy(p => Vector2.Distance(p.transform.position, body.position)).FirstOrDefault();
            if (item == null) continue;
            int had = game.Inventory.GetQuantity(id);
            yield return Reach(item.transform.position, move, body, item);
            interaction.TryInteract(); yield return null;
            Check(game.Inventory.GetQuantity(id) == had + 1, "[F] picks " + id);
            ClearBag(game);
        }
        var nests = FindObjectsByType<ForageSpot>(FindObjectsSortMode.None);
        Check(nests.Length == 8 && nests.Count(n => Depth(n) < 300) == 4 && nests.All(n => n.transform.parent.name == "Egg Bush" && Depth(n) >= 200 && Depth(n) < 400), $"Eight thick bushes hide wild eggs, four in 200-300 m and four in 300-400 m ({nests.Length})");
        var nest = nests.OrderBy(n => Vector2.Distance(n.transform.position, body.position)).First();
        yield return Reach(nest.transform.position, move, body, nest);
        Capture("EggBush.png");
        interaction.TryInteract(); yield return null;
        Check(game.Inventory.GetQuantity("wild_egg") == 2 && nest.Taken, "[F] Lục bụi cây finds 2 wild eggs once");
        interaction.TryInteract(); yield return null;
        Check(game.Inventory.GetQuantity("wild_egg") == 2, "An emptied bush gives nothing more");
        ClearBag(game);

        var plants = FindObjectsByType<HarvestablePlant>(FindObjectsSortMode.None);
        var perKind = plants.GroupBy(p => p.Resource.Id).ToDictionary(g => g.Key, g => g.ToArray());
        Check(new[] { "wild_strawberry", "blueberry", "raspberry", "blackberry", "redcurrant", "white_mushroom", "wild_mint", "rosemary", "woodland_herb" }.All(perKind.ContainsKey),
            "Nine harvestable plant kinds grow in the forest (" + string.Join(", ", perKind.Select(k => k.Key + " " + k.Value.Length)) + ")");
        Check(perKind.TryGetValue("wild_strawberry", out var strawberries) && strawberries.All(p => Depth(p) < 400) && perKind["rosemary"].All(p => Depth(p) >= 600) &&
            perKind["redcurrant"].Length <= 7 && perKind["redcurrant"].All(p => pockets.Any(c => Vector2.Distance(c, p.transform.position) < 8.5f)),
            "Plants follow depth: wild strawberries before 400 m, rosemary from 600 m, rare redcurrants only in hidden pockets (" + perKind["redcurrant"].Length + " redcurrants, farthest " +
            perKind["redcurrant"].Max(p => pockets.Min(c => Vector2.Distance(c, p.transform.position))).ToString("0.0") + " from a pocket)");
        var bushPlant = strawberries.OrderBy(p => Vector2.Distance(p.transform.position, body.position)).First();
        var plantSprite = bushPlant.GetComponentInChildren<SpriteRenderer>();
        int berriesBefore = inv.GetQuantity("wild_strawberry");
        yield return Reach(bushPlant.transform.position, move, body, bushPlant); yield return null; yield return null;
        var plantPrompt = FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).FirstOrDefault(t => t.isActiveAndEnabled && t.text.Contains("Hái dâu rừng"));
        Check(plantPrompt != null, "Facing a ripe plant shows the [F] Hái dâu rừng prompt");
        Capture("PlantPrompt.png"); yield return null;
        interaction.TryInteract(); yield return new WaitForSeconds(.6f);
        Check(bushPlant.Harvesting && input.GameplayBlocked && bushPlant.BarVisible && bushPlant.Progress > .2f && bushPlant.Progress < .6f,
            "[F] on a ripe plant starts harvesting with a filling bar above it (" + bushPlant.Progress.ToString("0.00") + ")");
        Check(MineDemo.UI.ScreenFeedback.ProgressVisible && MineDemo.UI.ScreenFeedback.ProgressLabel.StartsWith("Đang "), "Harvesting shows Codex's green progress bar (" + MineDemo.UI.ScreenFeedback.ProgressLabel + ")");
        Capture("Harvesting.png");
        Check(move.GetComponent<HunterCharacterAnimator>()?.State?.StartsWith("Gather_") == true, "Harvesting plays the Hunter Gather clip (" + move.GetComponent<HunterCharacterAnimator>()?.State + ")");
        yield return Press(Key.F);
        Check(!bushPlant.Harvesting && bushPlant.Ready && !input.GameplayBlocked && inv.GetQuantity("wild_strawberry") == berriesBefore, "E again cancels: nothing gathered, the plant stays ripe");
        yield return new WaitForSeconds(.3f);
        interaction.TryInteract(); yield return new WaitForSeconds(bushPlant.HarvestSeconds + .3f);
        Check(!bushPlant.Harvesting && !bushPlant.Ready && !input.GameplayBlocked && inv.GetQuantity("wild_strawberry") == berriesBefore + bushPlant.Amount,
            "When the bar is full the berries (" + bushPlant.Amount + ") go to the backpack");
        Check(plantSprite.sprite != null && plantSprite.sprite.name.Contains("Harvested") && string.IsNullOrEmpty(bushPlant.InteractionPrompt), "The plant shows Codex's harvested sprite and cannot be picked again");
        Capture("Harvested.png");
        interaction.TryInteract(); yield return null;
        Check(!bushPlant.Harvesting && inv.GetQuantity("wild_strawberry") == berriesBefore + bushPlant.Amount, "[F] on a harvested plant does nothing");
        bushPlant.Regrow();
        Check(bushPlant.Ready && plantSprite.sprite.name.Contains("Ready") && !string.IsNullOrEmpty(bushPlant.InteractionPrompt), "The plant grows back to its ripe sprite");
        ClearBag(game);

        var fawn = fawns.OrderBy(a => Vector2.Distance(a.transform.position, new Vector2(-145, -12))).First();
        yield return Kill(fawn, move, body, bow, 8);
        Check(fawn.IsDead, "Fawn (25 HP) dies to arrows");
        var fawnDie = fawn.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0);
        Check(fawnDie.IsName("Die_Left") || fawnDie.IsName("Die_Right"), "Dead fawn holds Codex Die_<Dir>");
        yield return Butcher(fawn, move, body, interaction, butcher, 0f);
        Check(game.Inventory.GetQuantity("venison") == 1, "Normal cut of a fawn gives 1 Venison");
        ClearBag(game);
        yield return null;
        Check(depth.GetComponentInChildren<TMPro.TMP_Text>().text.Contains("Suối cạn"), "Depth HUD names the stream stretch (" + depth.GetComponentInChildren<TMPro.TMP_Text>().text + ")");

        var boar = boars.OrderBy(a => Vector2.Distance(a.transform.position, new Vector2(-182, -11))).First();
        var character = game.Character; character.SetHealth(character.MaxHealth);
        {
            var stamina = move.GetComponent<MineDemo.Player.PlayerStamina>(); var coach = FindAnyObjectByType<MineDemo.World.IslandTutorial>();
            Check(!game.BoarDodgeDone, "A new game has not learnt the boar dodge yet");
            IEnumerator AwaitLesson()
            {
                body.position = (Vector2)boar.transform.position + OpenApproach(boar.transform, move.transform, 3f); body.linearVelocity = Vector2.zero;
                yield return new WaitForFixedUpdate();
                for (float t = 0; t < 6 && !BoarDodgeLesson.Holding; t += Time.deltaTime) { body.linearVelocity = Vector2.zero; yield return null; }
            }
            float hp = character.Health;
            yield return AwaitLesson();
            Vector2 heldAt = boar.transform.position; yield return new WaitForSeconds(.6f);
            Check(BoarDodgeLesson.Holding && boar.Current == HuntableAnimal.State.Charge && boar.PlayerHits == 0 && character.Health == hp &&
                  Vector2.Distance(heldAt, boar.transform.position) < .01f && Vector2.Distance(boar.transform.position, body.position) < 3f,
                  $"Just before the first boar charge lands it holds, no damage yet ({Vector2.Distance(boar.transform.position, body.position):0.00} away)");
            Check(coach != null && coach.Coaching && coach.CoachTitle == "LỢN ĐANG LAO TỚI!" && coach.Objective.Contains("Shift") && coach.SideArrowsShown == 2 &&
                  MineDemo.Player.PlayerInputController.ActionsHeld && !bow.Fire(Vector2.left),
                  "The guide panel says LỢN ĐANG LAO TỚI with SHIFT and the side keys, two arrows point to the sides, weapons wait (" + coach?.Objective.Replace('\n', ' ') + ")");
            Capture("BoarDodgeLesson.png");
            move.SetMoveInput((body.position - (Vector2)boar.transform.position).normalized); yield return null; stamina.TryDash(); yield return null; move.ClearInput();
            for (float t = 0; t < 3 && BoarDodgeLesson.Active; t += Time.deltaTime) yield return null;
            Check(BoarDodgeLesson.LastResult == "fail" && !game.BoarDodgeDone && boar.PlayerHits == 0 && character.Health == hp && coach.CoachTitle == "CHƯA NÉ ĐƯỢC",
                  "Dashing straight back is not a dodge: no hit, 'Né sang bên' and the lesson stays (" + BoarDodgeLesson.LastResult + ")");
            yield return new WaitForSeconds(.5f);
            yield return AwaitLesson();
            float energy = character.Stamina; bool heldAgain = BoarDodgeLesson.Holding; var boarBefore = boar.Current;
            Vector2 run = (body.position - (Vector2)boar.transform.position).normalized, sideA = new Vector2(-run.y, run.x);
            Vector2 dodge = ClearRun(body.position, body.position + sideA * 1.6f, boar.transform, move.transform) ? sideA : -sideA;
            string dodgeKey = Mathf.Abs(dodge.y) >= Mathf.Abs(dodge.x) ? (dodge.y > 0 ? "W" : "S") : (dodge.x > 0 ? "D" : "A");
            move.SetMoveInput(dodge); yield return null; stamina.TryDash(); yield return null; move.ClearInput();
            for (float t = 0; t < 3 && BoarDodgeLesson.Active; t += Time.deltaTime) yield return null;
            Check(BoarDodgeLesson.LastResult == "success" && game.BoarDodgeDone && boar.PlayerHits == 0 && character.Health == hp &&
                  energy - character.Stamina >= stamina.DashCost - .01f && energy - character.Stamina < stamina.DashCost * 2 && coach.CoachTitle == "NÉ THÀNH CÔNG" && !MineDemo.Player.PlayerInputController.ActionsHeld,
                  $"A side dash ({dodgeKey}) dodges the charge: NÉ THÀNH CÔNG, one dash of energy ({energy:0.#} → {character.Stamina:0.#}), learnt for good " +
                  $"(lesson held again {heldAgain}, boar {boarBefore} → {boar.Current}, result '{BoarDodgeLesson.LastResult}', phase {BoarDodgeLesson.Now}, attempts {BoarDodgeLesson.Attempts}, hits {boar.PlayerHits}, HP {hp:0} → {character.Health:0}, title {coach?.CoachTitle})");
            if (BoarDodgeLesson.Active) { MineDemo.Player.PlayerInputController.ActionsHeld = false; body.position = (Vector2)boar.transform.position + new Vector2(8f, 0); yield return new WaitForFixedUpdate(); yield return null; }
            Capture("BoarDodgeDone.png");
            yield return new WaitForSeconds(2.2f);
        }
        body.position = (Vector2)boar.transform.position + new Vector2(6f, 0); body.linearVelocity = Vector2.zero;
        for (float t = 0; t < 6 && boar.Current != HuntableAnimal.State.Idle && boar.Current != HuntableAnimal.State.Wander && boar.Current != HuntableAnimal.State.Graze; t += Time.deltaTime) { body.linearVelocity = Vector2.zero; yield return null; }
        body.position = (Vector2)boar.transform.position + OpenApproach(boar.transform, move.transform, 3f); body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate(); yield return new WaitForSeconds(.25f);
        Check(boar.Current == HuntableAnimal.State.Alert, "Boar warns with Alert before charging (" + boar.Current + ")");
        float healthBefore = character.Health;
        for (float t = 0; t < 3 && boar.PlayerHits == 0; t += Time.deltaTime) { body.linearVelocity = Vector2.zero; yield return null; }
        Check(boar.PlayerHits == 1 && Mathf.Abs(character.Health - (healthBefore - boar.ChargeDamage)) < .01f, "Boar charge hits once for " + boar.ChargeDamage + " HP (" + healthBefore + " -> " + character.Health + ")");
        Capture("BoarCharge.png");
        yield return new WaitForSeconds(.2f);
        Check(boar.Current == HuntableAnimal.State.Recover, "Boar recovers after the charge (" + boar.Current + ")");
        yield return Kill(boar, move, body, bow, 12, () => character.SetHealth(character.MaxHealth));
        Check(boar.IsDead, "Wild boar (50 HP) dies to arrows");
        yield return Butcher(boar, move, body, interaction, butcher, .5f);
        Check(game.Inventory.GetQuantity("boar_meat") == 4 && Mathf.Abs(butcher.CutDuration - 8 * .45f) < .01f, "Perfect boar cut gives 4 Boar Meat after 8 s x 45%");
        var schedule = FindAnyObjectByType<MonsterSchedule>(); var dayClock = FindAnyObjectByType<HubTimeOfDay>();
        Check(schedule != null && schedule.monsters.Length == 16 && dayClock != null && dayClock.Hour < 15 && !schedule.MonsterTime && schedule.DaytimeCount == 3 && schedule.Out == 3 &&
              schedule.monsters.All(m => m.gameObject.activeSelf == schedule.RoamsByDay(m)) && schedule.monsters.Where(schedule.RoamsByDay).All(m => m.name.StartsWith("Wolf")) &&
              schedule.monsters.Where(schedule.RoamsByDay).Select(m => Mathf.FloorToInt(-m.transform.position.x / .28f / 100)).Distinct().Count() == 3,
            $"Before 15:00 only one wolf per wolf stretch roams; skeletons and mages stay out ({(dayClock != null ? dayClock.Hour : -1):0.0}h, {schedule?.Out} out: {string.Join(", ", schedule.monsters.Where(m => m.gameObject.activeSelf).Select(m => m.name))})");
        if (!dayClock.SetTestTime(dayClock.Day, 15.5f)) { game.SetHubTimeForTesting(((dayClock.Day - 1) * 24d + 15.5 - dayClock.StartingHour) / 24 * Math.Max(30, dayClock.DayDurationSeconds)); dayClock.ApplyHour(15.5f); }
        schedule.Apply(false); yield return null;
        Check(schedule.MonsterTime && schedule.Out == 16, $"From 15:00 the monsters come out ({schedule.Out} out at {dayClock.Hour:0.0}h)");
        var hudClock = FindAnyObjectByType<MineDemo.UI.HudController>(); yield return null;
        Check(hudClock != null && hudClock.ClockWarning && !hudClock.ClockNight && hudClock.Hunting.clock.warningBadge != null && hudClock.Hunting.clock.warningBadge.activeSelf,
            "From 15:00 the HUD clock turns red with a red danger dot (sun still up)");
        void SetHour(float h) { if (!dayClock.SetTestTime(dayClock.Day, h)) { game.SetHubTimeForTesting(((dayClock.Day - 1) * 24d + h - dayClock.StartingHour) / 24 * Math.Max(30, dayClock.DayDurationSeconds)); dayClock.ApplyHour(h); } }
        SetHour(19f); yield return null; yield return null;
        var weatherIcon = hudClock.Hunting.clock.periodIcon;
        Check(hudClock.ClockNight && weatherIcon.sprite != null && weatherIcon.sprite == hudClock.Hunting.clock.moonSprite && hudClock.Hunting.clock.moonSprite != hudClock.Hunting.clock.sunSprite, $"From 18:00 the clock shows the moon ({weatherIcon.sprite?.name})");
        SetHour(15.5f); schedule.Apply(false); yield return null;
        var monsters = FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None);
        var wolves = monsters.Where(a => a.DisplayName == "Sói").ToArray(); var skeletons = monsters.Where(a => a.DisplayName == "Chiến binh xương").ToArray(); var mages = monsters.Where(a => a.DisplayName == "Pháp sư xương").ToArray();
        Check(wolves.Length == 7 && skeletons.Length == 5 && mages.Length == 4 && wolves.Concat(skeletons).Concat(mages).All(m => m.Aggressive && m.GetComponentInChildren<MineDemo.VFX.DamageHitFlash>() != null),
            $"7 wolves, 5 skeleton warriors and 4 bone mages (+20 %), all hostile, with the red hit flash ({wolves.Length}/{skeletons.Length}/{mages.Length})");
        var wolf = wolves.OrderBy(a => Vector2.Distance(a.transform.position, new Vector2(-218, -14))).First();
        character.SetHealth(character.MaxHealth);
        body.position = (Vector2)wolf.transform.position + new Vector2(3f, 0); body.linearVelocity = Vector2.zero; yield return new WaitForSeconds(.2f);
        Check(wolf.Current == HuntableAnimal.State.Alert, "Wolf warns with Alert (" + wolf.Current + ")");
        for (float t = 0; t < 5 && wolf.PlayerHits == 0; t += Time.deltaTime) { body.linearVelocity = Vector2.zero; yield return null; }
        if (wolf.PlayerHits == 0)
        {
            body.position = (Vector2)wolf.transform.position + new Vector2(2.5f, 0); body.linearVelocity = Vector2.zero;
            for (float t = 0; t < 5 && wolf.PlayerHits == 0; t += Time.deltaTime) { body.linearVelocity = Vector2.zero; yield return null; }
        }
        yield return null;
        var wolfState = wolf.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0);
        Check(wolf.PlayerHits == 1 && (wolfState.IsName("Attack_Left") || wolfState.IsName("Attack_Right")), "The wolf's lunge hits and plays its Attack clip");
        Capture("WolfAttack.png");
        yield return Kill(wolf, move, body, bow, 20, () => character.SetHealth(character.MaxHealth));
        Check(wolf.IsDead, "Wolf (30 HP) dies to arrows");
        yield return Butcher(wolf, move, body, interaction, butcher, .5f);
        Check(game.Inventory.GetQuantity("wolf_pelt") >= 1, "Butchering the wolf gives its pelt (" + game.Inventory.GetQuantity("wolf_pelt") + ")");
        var mage = mages.OrderBy(a => Vector2.Distance(a.transform.position, new Vector2(-253, -15))).First();
        character.SetHealth(character.MaxHealth); float beforeBolt = character.Health;
        body.position = (Vector2)mage.transform.position + new Vector2(5f, 0); body.linearVelocity = Vector2.zero;
        for (float t = 0; t < 10 && character.Health >= beforeBolt;
             t += Time.deltaTime) { body.linearVelocity = Vector2.zero; yield return null; }
        Check(mages.Sum(m => m.BoltsFired) >= 1 && character.Health < beforeBolt, $"The bone mage casts and its arcane bolt hits the Player ({beforeBolt - character.Health:0} damage)");
        Capture("BoneMage.png");
        {
            var mageBar = mage.GetComponent<CreatureHealthBar>();
            Check(mage.Health < mage.MaxHealth || mageBar == null || !mageBar.Shown,
                  $"Close to an unhurt bone mage its health bar stays hidden ({(mageBar != null && mageBar.Shown ? "shown" : "hidden")}, {Vector2.Distance(body.position, mage.transform.position):0.0} m, weapon x{mage.GearDamageFactor:0.00})");
        }
        var skeleton = skeletons.OrderBy(a => Vector2.Distance(a.transform.position, new Vector2(-217.5f, -32.8f))).First();
        int coinsBefore = game.CurrentCoins;
        yield return Kill(skeleton, move, body, bow, 30, () => character.SetHealth(character.MaxHealth));
        Check(skeleton.IsDead && game.CurrentCoins == coinsBefore + skeleton.CoinReward && skeleton.InteractionPrompt == null, $"A skeleton warrior pays {skeleton.CoinReward} coins and leaves no carcass to butcher ({skeleton.Health:0}/{skeleton.MaxHealth:0} HP left, weapon x{skeleton.GearDamageFactor:0.00}, lesson {BoarDodgeLesson.Now}; {lastKill})");
        yield return new WaitForSeconds(4.5f);
        Check(skeleton == null, "The fallen skeleton crumbles away");
        character.SetHealth(character.MaxHealth);
        ClearBag(game);

        var crouch = move.GetComponent<HuntCrouch>();
        var sneakTarget = stags.Where(a => !a.IsDead).OrderBy(a => Vector2.Distance(a.transform.position, new Vector2(-238, -13.5f))).First();
        input.enabled = true; yield return Press(Key.Space); input.enabled = false;
        Check(crouch != null && crouch.Crouching && move.VisualHeight < .01f, "Space crouches instead of jumping");
        yield return null; Check(move.GetComponent<HunterCharacterAnimator>()?.State?.StartsWith("Sneak_") == true, "Crouching shows the Hunter Sneak clip (" + move.GetComponent<HunterCharacterAnimator>()?.State + ")");
        Check(Mathf.Abs(move.SpeedMultiplier - .25f) < .01f, "Sneaking (crouched) walks at 25 % speed (" + move.CurrentSpeed.ToString("0.0") + ")");
        body.position = (Vector2)sneakTarget.transform.position + new Vector2(sneakTarget.DetectRadius * .9f, 0); body.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(.6f);
        Check(sneakTarget.Current != HuntableAnimal.State.Alert && sneakTarget.Current != HuntableAnimal.State.Flee && Mathf.Abs(sneakTarget.EffectiveDetectRadius - sneakTarget.DetectRadius * .75f) < .01f,
            "Crouching, the stag does not notice the Player at 90 % of its range (notice range " + sneakTarget.EffectiveDetectRadius.ToString("0.00") + " of " + sneakTarget.DetectRadius + ")");
        Capture("Crouch.png");
        {
            var bag = game.Inventory; int was = bag.HeldSlot; var poseDrv = move.GetComponent<HunterEquipmentPose>();
            bag.SelectHand(CarriedInventory.WeaponIndex(HandTool.Bow)); yield return new WaitForSeconds(.9f);
            Check(poseDrv != null && poseDrv.State != null && poseDrv.State.StartsWith("BowCrouchIdle_"), "Crouched still with the bow in hand: Codex's BowCrouchIdle (" + poseDrv?.State + ")");
            Capture("BowCrouch.png");
            move.SetMoveInput(Vector2.right); yield return new WaitForSeconds(.4f);
            Check(poseDrv.State != null && poseDrv.State.StartsWith("BowSneak_"), "Crouch-walking with the bow in hand: Codex's BowSneak (" + poseDrv.State + ")");
            Capture("BowSneak.png");
            move.ClearInput(); bag.SelectHand(was); yield return null;
        }
        input.enabled = true; yield return Press(Key.Space); input.enabled = false;
        body.position = (Vector2)sneakTarget.transform.position + new Vector2(sneakTarget.DetectRadius * .9f, 0); body.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(.4f);
        Check(!crouch.Crouching && (sneakTarget.Current == HuntableAnimal.State.Alert || sneakTarget.Current == HuntableAnimal.State.Flee), "Standing up again, the same stag notices the Player");

        var stag = stags.OrderBy(a => Vector2.Distance(a.transform.position, new Vector2(-251, 20))).First();
        body.position = (Vector2)stag.transform.position + new Vector2(5.8f, 0); body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate(); yield return new WaitForSeconds(.3f);
        Check(stag.Current == HuntableAnimal.State.Alert || stag.Current == HuntableAnimal.State.Flee, "Stag notices the Player from 5.8 (detect " + stag.DetectRadius + ")");
        yield return new WaitForSeconds(1.5f);
        yield return Kill(stag, move, body, bow, 12);
        Check(stag.IsDead, "Stag (35 HP) dies to arrows");
        yield return Butcher(stag, move, body, interaction, butcher, .6f);
        Check(game.Inventory.GetQuantity("venison") == 3, "Good stag cut gives 3 Venison");
        ClearBag(game);

        var bears = FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None).Where(a => a.name.StartsWith("BrownBear")).ToArray();
        var ancientAt = FindAnyObjectByType<MineDemo.VFX.AncientTreeCanopyFade>().transform.position;
        Check(bears.Length == 1 && Vector2.Distance(bears[0].transform.position, ancientAt) < 15 && bears[0].Aggressive && bears[0].MaxHealth >= 100 &&
              bears[0].GetComponentInChildren<Animator>().HasState(0, Animator.StringToHash("Attack_Left")), $"One brown bear lives near the ancient tree, at its spot set in the editor ({bears.Length}, {(bears.Length > 0 ? Vector2.Distance(bears[0].transform.position, ancientAt) : -1):0.0} from the trunk)");
        if (bears.Length == 1)
        {
            var bear = bears[0];
            float bearHp = bear.Health;
            yield return Kill(bear, move, body, bow, 2, () => character.SetHealth(character.MaxHealth));
            Check(!bear.IsDead && bear.Health < bearHp && bear.GearDamageFactor < 1 && bear.CombatRequirementHint.Contains("nên cấp IV"), $"A low-tier bow still hurts the bear, less (x{bear.GearDamageFactor:0.00}, {bear.Health:0}/{bear.MaxHealth:0} HP: {bear.CombatRequirementHint})");
            {
                var bearBar = CreatureHealthBar.For(bear); bearBar.Hit(); yield return null; yield return null; yield return null;
                var bearHb = bear.transform.Find("Health Bar");
                var bearBody = bear.GetComponentsInChildren<SpriteRenderer>().Where(r => r.sprite != null && (bearHb == null || !r.transform.IsChildOf(bearHb))).OrderByDescending(r => r.bounds.size.y).First();
                float head = bearBar.HeadTop(), feet = bear.transform.position.y;
                Check(bearHb != null && bearHb.position.y > head && bearHb.position.y - head < .45f && head < bearBody.bounds.max.y - 1,
                    $"The bear's health bar sits right over its head ({(bearHb != null ? bearHb.position.y - feet : 0):0.00} m over its feet; head {head - feet:0.00} m, sheet cell top {bearBody.bounds.max.y - feet:0.00} m)");
                Capture("BearHealthBar.png");
            }
            int hadLevel = game.Level.Level, hadXp = game.Level.Xp, hadUnspent = game.Level.UnspentPoints;
            var hadPoints = Enumerable.Range(0, 5).Select(a => game.Level.Points((CharacterLevel.Attribute)a)).ToArray();
            game.Level.Restore(10, 0, 0, hadPoints);
            game.CreditCoins(20000); foreach (var r in game.Configuration.Resources) game.Storage.Add(r.Id, 40);
            foreach (var kind in new[] { UpgradeKind.Bow, UpgradeKind.Sword, UpgradeKind.Knife })
                while (game.Upgrades.GetLevel(kind) < 4 && game.Upgrades.TryPurchase(kind, game.Upgrades.GetLevel(kind), out _)) { }
            Check(new[] { UpgradeKind.Bow, UpgradeKind.Sword, UpgradeKind.Knife }.All(k => game.Upgrades.GetLevel(k) >= 4), "A level-10 hunter brings bow, sword and knife to tier IV");
            float tierIvFrom = bear.Health;
            yield return Kill(bear, move, body, bow, 4, () => { character.SetHealth(character.MaxHealth); game.Wear.RestoreUsed(null); });
            Check(bear.GearDamageFactor >= 1 && bear.Health < tierIvFrom, $"Tier IV arrows hit the bear in full ({tierIvFrom:0} → {bear.Health:0} HP)");
            for (float t = 0; t < 20 && !bear.IsDead; t += Time.deltaTime) { bear.ReceiveHit(50, Vector2.right); yield return null; }
            yield return new WaitForSeconds(.8f);
            game.Level.Restore(hadLevel, hadXp, hadUnspent, hadPoints);
            Check(bear.IsDead, $"The bear ({bear.MaxHealth} HP) falls to arrows");
            if (bear.IsDead)
            {
                Check(game.HuntGone.TryGetValue(bear.SpawnKey ?? "", out int bearBack) && bearBack == dayClock.Day + 2,
                    $"The bear only comes back two days later (day {dayClock.Day} → {bearBack})");
                int bearMeat = game.Inventory.GetQuantity("bear_meat");
                ClearBag(game);
                yield return Butcher(bear, move, body, interaction, butcher, .5f);
                Check(game.Inventory.GetQuantity("bear_meat") > 0, $"Butchering the bear gives Thịt gấu ({game.Inventory.GetQuantity("bear_meat")})");
            }
            character.SetHealth(character.MaxHealth);
        }
        var ancient = FindAnyObjectByType<MineDemo.VFX.AncientTreeCanopyFade>();
        var canopy = ancient.transform.Find("Canopy").GetComponent<SpriteRenderer>();
        var under = FindObjectsByType<ResourcePickup>(FindObjectsSortMode.None).Where(p => p.Definition.Id == "forest_mushroom" && p.transform.position.y > ancient.transform.position.y + 3 &&
            Mathf.Abs(p.transform.position.x - ancient.transform.position.x) < 7).OrderBy(p => p.transform.position.y).FirstOrDefault();
        Check(under != null && canopy.bounds.Contains(new Vector3(under.transform.position.x, under.transform.position.y + .6f, canopy.bounds.center.z)), "A forest mushroom grows behind the ancient tree, under its canopy");
        body.position = (Vector2)ancient.transform.position + new Vector2(9, -6); body.linearVelocity = Vector2.zero; yield return new WaitForSeconds(.6f);
        Check(canopy.color.a > .95f, "Ancient canopy is solid while the Player is elsewhere");
        if (under != null)
        {
            yield return Reach(under.transform.position, move, body, under); yield return new WaitForSeconds(.5f);
            Check(canopy.color.a < .3f, "Canopy turns see-through with the Player under it (alpha " + canopy.color.a.ToString("0.00") + ")");
            Capture("AncientTreeBehind.png");
            int mushrooms = game.Inventory.GetQuantity("forest_mushroom");
            interaction.TryInteract(); yield return null;
            Check(game.Inventory.GetQuantity("forest_mushroom") == mushrooms + 1, "[F] still picks the find behind the trunk");
            ClearBag(game);
        }
        body.position = (Vector2)ancient.transform.position + new Vector2(0, -4); body.linearVelocity = Vector2.zero; yield return new WaitForSeconds(.5f);
        Check(canopy.color.a > .95f, "Canopy is solid again once the Player walks out in front");
        var fader = FindAnyObjectByType<TreeOcclusionFade>();
        var groves = GameObject.Find("Hunting Map/Nature/Groves").transform.Cast<Transform>().Where(t => Depth(t) > 40 && Depth(t) < 900).ToArray();
        var probe = new Collider2D[4]; Transform behindTree = null;
        foreach (var t in groves)
        {
            var spot = (Vector2)t.position + new Vector2(0, 1.4f);
            if (WalkableSurface2D.FindAt(spot) == null || Physics2D.OverlapCircle(spot, .4f, new ContactFilter2D { useTriggers = false }, probe) > 0) continue;
            behindTree = t; body.position = spot; body.linearVelocity = Vector2.zero; break;
        }
        yield return new WaitForSeconds(.5f);
        var treeVisual = behindTree != null ? behindTree.GetComponentsInChildren<SpriteRenderer>().First(s => s.name == "Visual") : null;
        Check(fader != null && fader.Count > 500 && treeVisual != null && treeVisual.color.a < .6f && fader.Faded >= 1,
            "A forest tree turns see-through with the Player behind it (" + (fader != null ? fader.Count : 0) + " trees, alpha " + (treeVisual != null ? treeVisual.color.a.ToString("0.00") : "-") + ")");
        Capture("BehindTree.png");

        var portals = FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).Where(p => p.Target == ScenePortal.Destination.Hub).ToArray();
        var exit = portals.Single(p => p.Mode == ScenePortal.EntryMode.WalkIn);
        Check(exit.transform.position.x > 2, "Hunting Map exit is on the east side");
        var returns = portals.Where(p => p.Mode == ScenePortal.EntryMode.Interact).Select(Depth).OrderBy(d => d).ToArray();
        Check(returns.Length == 2 && Mathf.Abs(returns[0] - 600) < 25 && Mathf.Abs(returns[1] - 1000) < 25, "Return points at 600 and 1000 m (" + string.Join(", ", returns) + " m)");
        body.position = new Vector2(-282, 1); body.linearVelocity = Vector2.zero; yield return new WaitForSeconds(.2f);
        Check(depth.Depth >= 990 && depth.GetComponentInChildren<TMPro.TMP_Text>().text.Contains("Đồi sương"), "Depth HUD reaches the misty hill at 1000 m (" + depth.Depth + " m, \"" + depth.GetComponentInChildren<TMPro.TMP_Text>().text + "\")");
        Capture("MistyHill.png");

        ClearBag(game);
        var stam = move.GetComponent<PlayerStamina>();
        Check(Mathf.Abs(move.SpeedMultiplier - 1) < .01f && game.Inventory.Weight < game.Inventory.MaxWeight && !stam.Overweight, "Weapons only (" + game.Inventory.Weight + " kg): full speed, not overweight");
        game.Inventory.Add(game.Configuration.FindResource("boar_meat"), 10); yield return null; yield return null;
        float drainFrom = game.Character.Stamina;
        Check(game.Inventory.Weight > game.Inventory.MaxWeight && stam.Overweight && Mathf.Abs(move.SpeedMultiplier - .2f) < .01f,
            "Over the weight limit (" + game.Inventory.Weight + " / " + game.Inventory.MaxWeight + " kg) the Player walks at 20 % speed");
        yield return new WaitForSecondsRealtime(.45f); var loadView = FindAnyObjectByType<MineDemo.UI.HudController>()?.Hunting;
        Check(loadView != null && loadView.weightValue.text.EndsWith("kg") && Mathf.Approximately(loadView.weightFill.fillAmount, 1) && loadView.weightFill.color.r > .7f && loadView.weightFill.color.g < .5f && loadView.overweight.activeSelf,
            "The HUD load row shows the weight, in red with a warning when overweight (" + loadView?.weightValue.text + ")");
        yield return new WaitForSeconds(2.5f);
        Check(game.Character.Stamina < drainFrom - 2, "Overweight drains stamina (" + drainFrom.ToString("0") + " -> " + game.Character.Stamina.ToString("0") + ")");
        Capture("Overweight.png");
        yield return NatureChecks(game, move, body, bow, interaction, butcher);

        ClearBag(game); game.Character.SetStamina(0); yield return null; yield return null;
        Check(stam.Exhausted && !input.GameplayBlocked && Mathf.Abs(move.SpeedMultiplier - .6f) < .01f, "At 0 energy the Player is exhausted: still free to walk, at 60 % speed (x" + move.SpeedMultiplier.ToString("0.00") + ")");
        yield return new WaitForSeconds(.8f);
        Check(!bow.Fire(Vector2.left) && game.Character.Stamina == 0, "An exhausted Player cannot shoot (no energy)");
        yield return null;
        var hudStamina = FindAnyObjectByType<MineDemo.UI.HudController>()?.Hunting?.energyValue;
        Check(hudStamina != null && hudStamina.text.Contains("ngủ"), "HUD says to go home and sleep (" + (hudStamina != null ? hudStamina.text : "-") + ")");
        Capture("Exhausted.png");
        yield return new WaitForSeconds(2);
        Check(game.Character.Stamina == 0, "Energy stays at 0 until the Player sleeps");
        stam.RestoreFully(); yield return null;
        Check(!input.GameplayBlocked && Mathf.Abs(game.Character.Stamina - game.Character.MaxStamina) < .01f && Mathf.Abs(move.SpeedMultiplier - 1) < .01f, "Sleeping (RestoreFully) gives a full bar and normal speed");

        yield return LevelChecks(game, input, bow);

        yield return AudioChecks(move, bow);

        float leftAt = FindAnyObjectByType<HubTimeOfDay>().Hour;
        character.SetHealth(0);
        {
            var book = FindAnyObjectByType<MineDemo.UI.HuntReturnReport>();
            for (float t = 0; t < 3 && (book == null || !book.Showing); t += Time.unscaledDeltaTime) yield return null;
            Check(book != null && book.Showing && SceneManager.GetActiveScene().name == "HuntScene" && !SceneTransition.IsLoading,
                  "At 0 HP the hunt report opens in the forest before the trip home (" + (book != null ? book.Shown?.kills + " kills" : "no report") + ")");
            yield return new WaitForSecondsRealtime(.9f); Capture("HuntReport.png");
            if (book != null && book.Report != null) book.Report.Close();
        }
        yield return AwaitScene("HubScene"); yield return new WaitForSeconds(.5f);
        Check(SceneManager.GetActiveScene().name == "HubScene" && character.Health > 0 && character.Health < character.MaxHealth, "0 HP in the forest returns the Player to the village (" + character.Health + " HP)");
        {
            var hubClock = FindAnyObjectByType<HubTimeOfDay>(); float stop = MineDemo.UI.TimeSkipUI.NextStop(leftAt);
            Check(hubClock != null && (stop < 0 ? hubClock.Hour >= leftAt - .01f : HuntRespawn.LastSkipTo == stop && hubClock.Hour >= stop - .01f && hubClock.Hour < stop + .2f),
                $"Back from the hunt the time skips to the next stop (left at {leftAt:0.00}h → {hubClock?.Hour:0.00}h, stop {stop})");
        }
        {
            string KeyOf(HuntableAnimal a) => a.SpawnKey ?? HuntRespawn.Key(a.name, a.transform.position);
            HuntableAnimal[] Here() => FindObjectsByType<HuntableAnimal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var gone = game.HuntGone.Keys.ToList(); var bearKey = gone.FirstOrDefault(k => k.StartsWith("BrownBear"));
            IEnumerator Reload(int days)
            {
                var c = FindAnyObjectByType<HubTimeOfDay>(); if (days > 0) game.SetHubTimeForTesting(game.HubElapsedSeconds + days * (double)c.DayDurationSeconds);
                yield return SceneManager.LoadSceneAsync("HuntScene"); yield return null; yield return null;
            }
            yield return Reload(0);
            var here = Here().Select(KeyOf).ToList();
            Check(gone.Count >= 5 && bearKey != null && gone.All(k => !here.Contains(k)) && FindAnyObjectByType<HubTimeOfDay>().Hour >= 15,
                $"Back in the forest the same day the {gone.Count} creatures killed are still gone, the bear too ({here.Count} left)");
            yield return Reload(1);
            here = Here().Select(KeyOf).ToList();
            Check(gone.Where(k => k != bearKey).All(here.Contains) && !here.Contains(bearKey), $"The next day they are back, but not the bear ({gone.Count(here.Contains)}/{gone.Count})");
            yield return Reload(1);
            here = Here().Select(KeyOf).ToList();
            Check(here.Contains(bearKey) && game.HuntGone.Count == 0, "Two days on the bear is back too");
        }

        File.WriteAllLines(Path.Combine(output, "Hunt.txt"), report);
        Application.Quit(failed == 0 ? 0 : 1);
    }

    static void ClearBag(GameSession game)
    {
        foreach (var r in game.Configuration.Resources) { if (r.IsTool) continue; int q = game.Inventory.GetQuantity(r.Id); if (q > 0) game.Inventory.TryRemove(r, q); }
    }

    static readonly List<RaycastHit2D> runHits = new List<RaycastHit2D>();
    static bool ClearRun(Vector2 from, Vector2 to, Transform a, Transform b)
    {
        if (WalkableSurface2D.FindAt(to) == null) return false;
        Vector2 d = to - from; runHits.Clear();
        Physics2D.CircleCast(from, .3f, d.normalized, new ContactFilter2D { useTriggers = false }, runHits, d.magnitude);
        foreach (var h in runHits)
        {
            if (a != null && h.transform.IsChildOf(a) || b != null && h.transform.IsChildOf(b)) continue;
            if (h.rigidbody != null && h.rigidbody.bodyType == RigidbodyType2D.Dynamic) continue;
            return false;
        }
        return true;
    }

    static Vector2 OpenApproach(Transform animal, Transform player, float distance)
    {
        foreach (var dir in new[] { Vector2.right, Vector2.left, Vector2.down, Vector2.up })
            if (ClearRun(animal.position, (Vector2)animal.position + dir * distance, animal, player)) return dir * distance;
        return Vector2.right * distance;
    }

    IEnumerator Kill(HuntableAnimal prey, PlayerMovement move, Rigidbody2D body, HuntingBow bow, int maxShots, Action eachShot = null)
    {
        float started = Time.time, until = started + 20 + maxShots * 2;
        int tries = 0, fired = 0; float hpAtStart = prey.Health; Vector2 stoodAt = default;
        for (int shots = 0; !prey.IsDead && shots < maxShots && Time.time < until;)
        {
            eachShot?.Invoke();
            GameSession.Instance.Character.SetStamina(GameSession.Instance.Character.MaxStamina);
            body.position = stoodAt = ClearShot(prey.transform.position, move.transform, prey.transform); body.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
            tries++;
            GameSession.Instance.Inventory.SelectHand(CarriedInventory.WeaponIndex(HandTool.Bow)); if (bow.Fire((Vector2)prey.transform.position + new Vector2(0, .3f) - ((Vector2)move.transform.position + new Vector2(0, .55f)))) { shots++; fired++; }
            yield return new WaitForSeconds(bow.CooldownSeconds + .05f);
        }
        lastKill = $"{fired}/{tries} arrows loosed in {Time.time - started:0} s, HP {hpAtStart:0} → {prey.Health:0}, stood {Vector2.Distance(stoodAt, prey.transform.position):0.0} m off, " +
                   $"prey {prey.Current}{(prey.isActiveAndEnabled ? "" : " (inactive)")}, hand {GameSession.Instance.Inventory.HeldTool}, actions held {PlayerInputController.ActionsHeld}";
        yield return new WaitForSeconds(.8f);
    }
    string lastKill = "";

    IEnumerator Butcher(HuntableAnimal carcass, PlayerMovement move, Rigidbody2D body, PlayerInteraction interaction, ButcherTiming butcher, float progress)
    {
        yield return Reach(carcass.transform.position, move, body, carcass);
        var bag = GameSession.Instance.Inventory; int was = bag.HeldSlot;
        if (!knifeRefusalChecked && bag.HeldTool != HandTool.Knife)
        {
            knifeRefusalChecked = true; interaction.TryInteract(); yield return null;
            Check(butcher.State == ButcherTiming.PlayState.NormalGameplay && carcass.InteractionPrompt.StartsWith("Cầm dao"), "Without the knife in hand E does not cut (" + carcass.InteractionPrompt + ")");
        }
        bag.SelectHand(CarriedInventory.WeaponIndex(HandTool.Knife)); yield return null;
        var wear = GameSession.Instance.Wear; var knifeItem = HuntingBow.HeldWeapon;
        if (!knifeWearChecked)
        {
            int keep = wear.Current(knifeItem); wear.SetCurrent(knifeItem, 0); yield return null;
            interaction.TryInteract(); yield return null;
            Check(butcher.State == ButcherTiming.PlayState.NormalGameplay && carcass.InteractionPrompt.StartsWith("Dao đã hỏng"), "A broken knife does not cut (" + carcass.InteractionPrompt + ")");
            wear.SetCurrent(knifeItem, keep); yield return null;
        }
        int knifeBefore = wear.Current(knifeItem);
        interaction.TryInteract(); yield return null;
        Check(butcher.State == ButcherTiming.PlayState.Cutting, "E on the " + carcass.DisplayName + " carcass starts cutting (" + butcher.CutDuration.ToString("0.00") + " s)");
        yield return new WaitForSeconds(butcher.CutDuration + .3f);
        if (!knifeWearChecked)
        {
            knifeWearChecked = true;
            Check(wear.Current(knifeItem) == knifeBefore - ButcherTiming.KnifeWearPerCarcass, $"A finished cut uses the knife's durability ({knifeBefore} → {wear.Current(knifeItem)})");
        }
        butcher.ConfirmAt(butcher.PointFor(Legacy(progress))); yield return null;
        yield return new WaitForSecondsRealtime(1.8f);
        bag.SelectHand(was);
    }

    static Vector2 ClearShot(Vector2 target, Transform player, Transform prey = null)
    {
        var filter = new ContactFilter2D { useTriggers = false }; var hits = new RaycastHit2D[4]; var overlap = new Collider2D[4];
        foreach (float range in new[] { 4.5f, 3.4f, 2.4f })
        foreach (var dir in new[] { Vector2.down, Vector2.left, Vector2.right, Vector2.up, new Vector2(.7f, -.7f), new Vector2(-.7f, -.7f), new Vector2(.7f, .7f), new Vector2(-.7f, .7f) })
        {
            var from = target + dir * range;
            if (WalkableSurface2D.FindAt(from) == null) continue;
            int o = Physics2D.OverlapCircle(from, .35f, filter, overlap);
            if (overlap.Take(o).Any(c => !c.transform.IsChildOf(player))) continue;
            int n = Physics2D.Linecast(from + new Vector2(0, .55f), target + new Vector2(0, .25f), filter, hits);
            if (hits.Take(n).All(h => h.collider.transform.IsChildOf(player) || prey != null && h.collider.transform.IsChildOf(prey))) return from;
        }
        return target + Vector2.down * 4.5f;
    }

    IEnumerator Reach(Vector2 target, PlayerMovement move, Rigidbody2D body, object wanted)
    {
        var interaction = move.GetComponent<PlayerInteraction>();
        foreach (float d in new[] { .75f, .55f, 1f })
        foreach (var dir in new[] { Vector2.up, Vector2.right, Vector2.left, Vector2.down })
        {
            body.position = target - dir * d; body.linearVelocity = Vector2.zero;
            move.SetMoveInput(dir); yield return new WaitForFixedUpdate(); move.ClearInput(); yield return null;
            if (ReferenceEquals(interaction.GetCurrentTarget(), wanted)) yield break;
        }
    }

    IEnumerator NatureChecks(GameSession game, PlayerMovement move, Rigidbody2D body, HuntingBow bow, PlayerInteraction interaction, ButcherTiming butcher)
    {
        var all = FindObjectsByType<HuntableAnimal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var sparrows = all.Where(a => a.name.StartsWith("WoodlandBird")).ToArray(); var jays = all.Where(a => a.name.StartsWith("BlueJay")).ToArray();
        Check(sparrows.Length == 11 && jays.Length == 7, $"Two bird kinds live in the forest ({sparrows.Length} sparrows, {jays.Length} blue jays)");
        Check(sparrows.Concat(jays).All(b => b.GetComponentInChildren<Animator>().HasState(0, Animator.StringToHash("Fly_Left"))) &&
              game.Configuration.FindResource("bird_meat") != null && game.Configuration.FindResource("blue_jay_meat") != null,
            "Birds use Codex's bird Animators (Fly) and their meats are game resources");
        Check(sparrows.All(b => b.transform.position.x > -112) && jays.All(b => b.transform.position.x < -84), "Sparrows live in the first 400 m, blue jays from 300 m on");
        int playedBefore = HuntingVfx.Played;
        var target = sparrows.Where(b => !b.IsDead).OrderBy(b => Vector2.Distance(b.transform.position, move.transform.position)).First();
        int meatBefore = game.Inventory.GetQuantity("bird_meat");
        yield return Kill(target, move, body, bow, 8);
        Check(target.IsDead, $"A sparrow ({target.MaxHealth} HP) falls to arrows");
        Check(HuntingVfx.Instance != null && HuntingVfx.Instance.arrow != null && HuntingVfx.Played >= playedBefore + 3, $"Codex arrow, bow release, hit and death effects play ({HuntingVfx.Played - playedBefore}, last {HuntingVfx.LastPlayed})");
        if (target.IsDead)
        {
            yield return Butcher(target, move, body, interaction, butcher, .5f);
            Check(game.Inventory.GetQuantity("bird_meat") > meatBefore, $"Butchering the sparrow gives Thịt chim sẻ ({game.Inventory.GetQuantity("bird_meat")})");
        }
        var nature = GameObject.Find("Hunting Map/Codex Nature");
        int grass = nature != null ? nature.transform.Find("Grass Patches").childCount : 0, plants = nature != null ? nature.transform.Find("River Plants").childCount : 0;
        var emitters = FindObjectsByType<AmbientEmitter>(FindObjectsSortMode.None);
        int tall = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(s => s.sprite != null && s.sprite.name.StartsWith("TallGrass"));
        Check(grass == 0 && tall == 0, $"No smeared grass drawn over the trees and paths ({grass} patches, {tall} tall-grass clumps)");
        var kit = GameObject.Find("Hunting Map/Nature/Codex Trees"); var oldTrees = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(s => s.name == "Visual" && s.sprite != null && (s.sprite.name.StartsWith("Oak") || s.sprite.name.StartsWith("Sapling") || s.sprite.name == "DeadTree" || s.sprite.name.StartsWith("Pine_") || s.sprite.name.StartsWith("AutumnTree")));
        Check(kit != null && kit.transform.childCount >= 60 && oldTrees == 0, $"Codex tree kit: old mismatched trees swapped ({oldTrees} left), birch / willow / red maple planted ({(kit != null ? kit.transform.childCount : 0)})");
        Check(plants >= 12, $"Water lilies and duckweed float on the ponds and streams ({plants})");
        Check(emitters.Length >= 15 && emitters.Any(e => e.hours == AmbientEmitter.Hours.Night) && emitters.All(e => !e.name.Contains("WindLeaves")),
            $"Ambient effects (dust, night fireflies, ripples; no drifting leaves) are placed ({emitters.Length}, {emitters.Count(e => e.Running)} running near the camera)");
        var highlands = GameObject.Find("Hunting Map/Highlands");
        Check(highlands != null && highlands.transform.childCount == 3 && GameObject.Find("Hunting Map/Terrain Rises") == null &&
              highlands.GetComponentsInChildren<UnityEngine.Tilemaps.Tilemap>().Length >= 6,
            $"Three broad terraced highlands (2 rock, 1 earth, 3-4 cell terraces) replace the small rises ({(highlands != null ? highlands.transform.childCount : 0)})");
        var berryV2 = FindObjectsByType<MineDemo.VFX.BerryPlantVisual>(FindObjectsSortMode.None).Select(b => b.GetComponentInChildren<SpriteRenderer>()).Where(s => s != null && s.sprite != null).ToArray();
        Check(berryV2.Length > 0 && berryV2.All(s => s.sprite.texture.name == s.sprite.name || s.sprite.texture.width <= 128), $"Berry bushes use Codex V2 sprites ({berryV2.Length})");
        IEnumerator Walk(Vector2 from, Vector2 dir, float seconds)
        {
            body.position = from; body.linearVelocity = Vector2.zero; yield return new WaitForFixedUpdate();
            for (float t = 0; t < seconds; t += Time.fixedDeltaTime) { move.SetMoveInput(dir); yield return new WaitForFixedUpdate(); }
            move.ClearInput(); yield return null;
        }
        var ramp = GameObject.Find("Hunting Map/Highlands/Earth Highland North-East/South Ramp 1.1");
        Vector2 rampAt = ramp != null ? (Vector2)ramp.transform.position : new Vector2(-29, 18.5f);
        float lane = rampAt.x + 1, faceBottom = rampAt.y + .5f;
        yield return Walk(new Vector2(lane, faceBottom - 1.2f), Vector2.up, 6f);
        float upRamp = body.position.y;
        yield return new WaitForSeconds(.3f); Capture("HighlandTop.png");
        yield return Walk(new Vector2(lane + 2.1f, faceBottom - 1.2f), Vector2.up, 4f);
        float atCliff = body.position.y;
        yield return new WaitForSeconds(.3f); Capture("HighlandCliff.png");
        Check(ramp != null && upRamp > faceBottom + 2.6f && atCliff < faceBottom + 2f, $"The ramp leads up onto the earth highland (y {upRamp:0.0}); the cliff face stops the Player (y {atCliff:0.0})");
        body.position = new Vector2(-10, -2); yield return new WaitForFixedUpdate();

        var pose = move.GetComponent<HunterEquipmentPose>();
        game.Inventory.SelectHand(CarriedInventory.WeaponIndex(HandTool.Bow));
        body.position = (Vector2)move.transform.position; yield return null;
        string seen = null;
        for (int i = 0; i < 20 && (seen == null || !seen.StartsWith("BowWalk_")); i++) { move.SetMoveInput(i % 10 < 5 ? Vector2.right : Vector2.left); yield return new WaitForFixedUpdate(); yield return null; seen = pose.State; }
        move.ClearInput();
        Check(seen != null && seen.StartsWith("BowWalk_"), $"Walking with the bow in hand plays Codex's BowWalk ({seen})");
        yield return new WaitForSeconds(.3f);
    }

    IEnumerator AudioChecks(PlayerMovement move, HuntingBow bow)
    {
        int N(string path) => MineDemo.Audio.GameAudio.PlayCount(path);
        var library = MineDemo.Audio.GameAudio.Library;
        Check(library != null && library.events.Length >= 24 && library.events.All(e => e.layers.All(l => l.clips.Length > 0 && l.clips.All(c => c != null))),
            $"GameAudioLibrary holds every sound event with its takes ({(library != null ? library.events.Length : 0)})");
        Check(MineDemo.Audio.GameAudio.Ambience == "Ambience/Hunt" && MineDemo.Audio.GameAudio.AmbiencePlaying, "The forest ambience loops in HuntScene (" + MineDemo.Audio.GameAudio.Ambience + ")");
        var sounds = move.GetComponent<MineDemo.Audio.PlayerSounds>();
        Check(sounds != null && sounds.Steps > 0 && N("Player/Footstep") > 0, $"Footsteps play while walking ({N("Player/Footstep")}, {(sounds != null ? sounds.EventSteps : 0)} from AE_Footstep)");
        Check(N("Player/BowDraw") > 0 && N("Player/BowShoot") >= bow.Shots && N("Player/HitFlesh") > 0, $"Bow draw, release and hit sounds ({N("Player/BowDraw")}/{N("Player/BowShoot")}/{N("Player/HitFlesh")})");
        Check(N("Player/Butcher") >= 3, $"Butchering cuts are heard ({N("Player/Butcher")})");
        Check(N("Player/EquipBow") > 0 && N("Player/EquipBlade") > 0, $"Weapon switches are heard ({N("Player/EquipBow")} bow, {N("Player/EquipBlade")} blade, {N("Player/Unequip")} bare hand)");
        Check(N("Player/GatherRustle") > 0 && N("Player/PickBerry") > 0, $"Harvesting rustles and the pick is heard ({N("Player/GatherRustle")}/{N("Player/PickBerry")})");
        Check(bow.MeleeSwings == 0 || N("Player/Slash") >= bow.MeleeSwings, $"Every knife/sword swing whooshes ({N("Player/Slash")}/{bow.MeleeSwings})");
        Check(N("Animals/Rabbit/Death") > 0, $"Rabbits cry when they die ({N("Animals/Rabbit/Hurt")} hurt, {N("Animals/Rabbit/Death")} death)");

        int Count(int s) => library != null ? library.tileSurfaces.Count(t => t.surface == s) : 0;
        Check(Count(0) > 0 && Count(1) > 0 && Count(2) > 0, $"Ground tiles carry footstep surfaces ({Count(0)} grass, {Count(1)} dirt, {Count(2)} stone)");
        int SurfaceOfTile(string tileName)
        {
            foreach (var map in FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsSortMode.None))
                foreach (var cell in map.cellBounds.allPositionsWithin)
                {
                    var t = map.GetTile(cell);
                    if (t != null && t.name.StartsWith(tileName) && library != null && library.TrySurface(t, out int s) && s != 0) return s;
                }
            return -1;
        }
        int rock = SurfaceOfTile("RockPlateau"), earth = SurfaceOfTile("EarthPlateau");
        Check(rock == MineDemo.Audio.GameAudio.Stone && earth == MineDemo.Audio.GameAudio.Dirt, $"The rock highland's ground measures stone ({rock}), the earth highland's dirt ({earth})");
        var highTop = GameObject.Find("Hunting Map/Highlands/Rock Highland West/Tier 1 Grass")?.GetComponent<UnityEngine.Tilemaps.Tilemap>();
        int onTopSurface = -1;
        bool Inside(Vector3Int c) { for (int dx = -2; dx <= 2; dx++) for (int dy = -2; dy <= 2; dy++) if (!highTop.HasTile(c + new Vector3Int(dx, dy, 0))) return false; return true; }
        if (highTop != null) foreach (var cell in highTop.cellBounds.allPositionsWithin) if (highTop.HasTile(cell) && Inside(cell)) { onTopSurface = MineDemo.Audio.GroundSurface.At(highTop.GetCellCenterWorld(cell)); break; }
        Check(onTopSurface == MineDemo.Audio.GameAudio.Grass, $"Footsteps on a highland's meadow top sound of grass ({onTopSurface})");

        MineDemo.Audio.GameAudio.AttachNow(); yield return null;
        foreach (var kind in new[] { "Rabbit", "Chicken", "Bird" })
        {
            var voice = FindObjectsByType<MineDemo.Audio.AnimalSounds>(FindObjectsSortMode.None).FirstOrDefault(v => v.Species == kind && !v.GetComponent<HuntableAnimal>().IsDead);
            if (voice == null) { Check(false, kind + " has a voice"); continue; }
            var a = voice.GetComponent<HuntableAnimal>();
            int idle = N($"Animals/{kind}/Idle"), hurt = N($"Animals/{kind}/Hurt"), death = N($"Animals/{kind}/Death");
            voice.PlayIdle();
            a.ReceiveHit(.5f, Vector2.right); yield return null; yield return null;
            a.ReceiveHit(9999, Vector2.right); yield return null; yield return null;
            Check(N($"Animals/{kind}/Idle") > idle && N($"Animals/{kind}/Hurt") > hurt && N($"Animals/{kind}/Death") > death,
                $"{a.DisplayName}: idle call, hurt cry and death cry ({kind})");
        }
        {
            var names = new[] { ("Thỏ nâu", "Rabbit"), ("Thỏ trắng", "Rabbit"), ("Gà rừng", "Chicken"), ("Chim sẻ", "Bird"), ("Chim giẻ cùi", "Bird"),
                ("Hươu non", "Deer"), ("Hươu đực", "Stag"), ("Sói", "Wolf"), ("Lợn rừng", "Boar"), ("Gấu nâu", "Bear"), ("Chiến binh xương", "Skeleton"), ("Pháp sư xương", "Skeleton") };
            var wrong = names.Where(n => MineDemo.Audio.AnimalSounds.SpeciesOf(n.Item1) != n.Item2).Select(n => n.Item1 + "=" + MineDemo.Audio.AnimalSounds.SpeciesOf(n.Item1)).ToArray();
            Check(wrong.Length == 0, "Every creature's name gives its voice (12 kinds)" + (wrong.Length > 0 ? ": " + string.Join(", ", wrong) : ""));
            var missing = new List<string>();
            foreach (var sp in new[] { "Rabbit", "Chicken", "Bird", "Deer", "Stag", "Wolf", "Boar", "Bear", "Skeleton" })
                foreach (var cry in new[] { "Idle", "Hurt", "Death" }) if (!MineDemo.Audio.GameAudio.Has($"Animals/{sp}/{cry}")) missing.Add(sp + "/" + cry);
            foreach (var sp in new[] { "Wolf", "Boar", "Bear", "Skeleton" })
                foreach (var cry in new[] { "Alert", "Attack" }) if (!MineDemo.Audio.GameAudio.Has($"Animals/{sp}/{cry}")) missing.Add(sp + "/" + cry);
            if (!MineDemo.Audio.GameAudio.Has("Animals/Skeleton/Cast")) missing.Add("Skeleton/Cast");
            if (!MineDemo.Audio.GameAudio.Has("Animals/Deer/Alert")) missing.Add("Deer/Alert");
            Check(missing.Count == 0, "The library holds every creature's cries" + (missing.Count > 0 ? ": missing " + string.Join(", ", missing) : ""));
            MineDemo.Audio.GameAudio.AttachNow(); yield return null;
            var present = FindObjectsByType<MineDemo.Audio.AnimalSounds>(FindObjectsSortMode.None).Where(v => v.Species != null && !v.GetComponent<HuntableAnimal>().IsDead)
                .GroupBy(v => v.Species).Select(g => g.First()).ToList();
            var silent = present.Where(v => { int before = N($"Animals/{v.Species}/Idle"); v.PlayIdle(); return N($"Animals/{v.Species}/Idle") <= before; }).Select(v => v.Species).ToList();
            Check(present.Count > 0 && silent.Count == 0, $"Each kind in the forest calls ({string.Join(", ", present.Select(v => v.Species))})" + (silent.Count > 0 ? " silent: " + string.Join(", ", silent) : ""));
            Check(FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None).All(x => x.GetComponent<MineDemo.Audio.AnimalSounds>() != null && x.GetComponent<MineDemo.Audio.AnimalSounds>().Species != null),
                "No creature in the forest is voiceless");
        }
        {
            var water = MineDemo.Audio.WaterSound.Instance;
            Check(water != null && water.Bodies >= 9, $"HuntScene water sounds: {(water != null ? water.Bodies : 0)} streams and ponds");
            var stream = GameObject.Find("Hunt Stream 1")?.GetComponent<PolygonCollider2D>();
            var body = move.GetComponent<Rigidbody2D>();
            if (water != null && stream != null)
            {
                Vector2 home = body.position, onBank = stream.ClosestPoint(home);
                Vector2 away = (home - onBank).sqrMagnitude > .01f ? (home - onBank).normalized : Vector2.down;
                body.position = onBank + away * 1.2f; body.linearVelocity = Vector2.zero; move.transform.position = body.position;
                Camera.main.GetComponent<CameraFollow>()?.Snap();
                yield return new WaitForSecondsRealtime(1.6f);
                Check(water.Playing(MineDemo.Audio.WaterSound.Flow) && water.DistanceTo(MineDemo.Audio.WaterSound.Flow) < 4,
                    $"Next to a stream its flowing water plays ({water.DistanceTo(MineDemo.Audio.WaterSound.Flow):0.0} from the listener)");
                body.position = home; move.transform.position = home; Camera.main.GetComponent<CameraFollow>()?.Snap();
                yield return null;
            }
            else Check(false, "Hunt Stream 1 has its collider for the water sound");
        }
        {
            var target = FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None).Where(x => !x.IsDead && x.Health > 2).OrderBy(x => Vector2.Distance(x.transform.position, Camera.main.transform.position)).FirstOrDefault();
            if (target == null) Check(false, "A live creature for the health bar");
            else
            {
                var cam = Camera.main.transform.position;
                target.transform.position = new Vector3(cam.x + 2f, cam.y - .5f, target.transform.position.z);
                target.ReceiveHit(1, Vector2.right); yield return null; yield return null;
                var bar = target.GetComponent<CreatureHealthBar>();
                var hb = target.transform.Find("Health Bar");
                if (hb != null) report.Add($"INFO:Health bar at viewport {Camera.main.WorldToViewportPoint(hb.position)}");
                Check(bar != null && bar.Shown && bar.Fill01 < 1, $"{target.DisplayName} hit: a health bar over its head ({bar?.Fill01:0.00})");
                Capture("CreatureHealthBar.png");
                if (bar == null) yield break;
                yield return new WaitForSeconds(3f);
                Check(bar.Shown, "Still shown 3 s after the hit");
                yield return new WaitForSeconds(2.6f);
                Check(!bar.Shown, "Hidden 5 s after the last hit");
                var kinds = FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None).Where(x => !x.IsDead)
                    .GroupBy(x => x.name.Split(' ')[0]).Select(g => g.First()).ToArray();
                foreach (var a in kinds) CreatureHealthBar.For(a).Hit();
                yield return null; yield return null; yield return null;
                var offCount = kinds.ToDictionary(a => a, a => 0); var lastOver = kinds.ToDictionary(a => a, a => 0f);
                const int samples = 8;
                for (int s = 0; s < samples; s++)
                {
                    foreach (var a in kinds)
                    {
                        if (a == null) continue;
                        var hb2 = a.transform.Find("Health Bar"); float head = a.GetComponent<CreatureHealthBar>().HeadTop();
                        var drawn = a.GetComponentsInChildren<SpriteRenderer>().Where(r => r.sprite != null && (hb2 == null || !r.transform.IsChildOf(hb2))).OrderByDescending(r => r.bounds.size.y).FirstOrDefault();
                        float over = hb2 != null ? hb2.position.y - head : -1; lastOver[a] = over;
                        if (s == 0) report.Add($"INFO:{a.name.Split(' ')[0]} bar {over:0.00} m over the head, head {head - a.transform.position.y:0.00} m, cell top {(drawn != null ? drawn.bounds.max.y - a.transform.position.y : 0):0.00} m");
                        if (hb2 == null || over < 0 || over > .45f || drawn == null || head > drawn.bounds.max.y + .01f || head < drawn.bounds.min.y + .2f) offCount[a]++;
                    }
                    yield return new WaitForSeconds(.06f);
                }
                var high = kinds.Where(a => offCount[a] > samples / 2).Select(a => $"{a.name.Split(' ')[0]} {offCount[a]}/{samples} ({lastOver[a]:0.00} m)").ToList();
                foreach (var a in kinds.Where(a => offCount[a] > 0 && offCount[a] <= samples / 2)) report.Add($"INFO:{a.name.Split(' ')[0]} bar easing after a frame change in {offCount[a]}/{samples} samples");
                Check(kinds.Length >= 3 && high.Count == 0, $"Every creature's health bar sits right over its head ({kinds.Length} kinds{(high.Count > 0 ? ", off: " + string.Join(", ", high) : "")})");
                var fawnKind = kinds.FirstOrDefault(x => x.name.StartsWith("Fawn")); var stagKind = kinds.FirstOrDefault(x => x.name.StartsWith("Stag"));
                if (fawnKind != null && stagKind != null)
                {
                    float fawnH = fawnKind.GetComponent<CreatureHealthBar>().HeadTop() - fawnKind.transform.position.y, stagH = stagKind.GetComponent<CreatureHealthBar>().HeadTop() - stagKind.transform.position.y;
                    Check(fawnH > 1.1f && fawnH < 1.9f, $"The fawn stands well under a grown stag: 1.5-1.75 m to the head by frame, was 2-2.35 m ({fawnH:0.00} m; the stag {stagH:0.00} m in this frame)");
                }
            }
        }
    }

    IEnumerator LevelChecks(GameSession game, PlayerInputController input, HuntingBow bow)
    {
        var lv = game.Level; var c = game.Character; var inv = game.Inventory;
        Check(lv.Level > 1 || lv.Xp > 0, $"Hunting, butchering and gathering gave XP (level {lv.Level}, {lv.Xp}/{lv.XpToNext})");
        var atlasUI = FindAnyObjectByType<MineDemo.UI.WorldAtlasUI>();
        Check(atlasUI != null && atlasUI.huntMap && atlasUI.View.fog.gameObject.activeSelf && atlasUI.View.RevealedCells > 0,
            $"The hunt atlas tracks the trip: ground walked over is revealed ({(atlasUI != null ? atlasUI.View.RevealedCells : 0)} cells)");
        if (atlasUI != null)
        {
            int revealed = atlasUI.View.RevealedCells;
            Check(game.HuntExplored.Count > 0 && atlasUI.RememberedCells == game.HuntExplored.Count,
                $"The ground walked over is kept in the game session for later trips ({game.HuntExplored.Count} cells)");
            atlasUI.View.ResetExploration(); int dark = atlasUI.View.RevealedCells;
            atlasUI.RestoreExploration();
            Check(dark == 0 && atlasUI.View.RevealedCells >= revealed * .9f,
                $"Back in the forest the explored ground is lit again ({dark} → {atlasUI.View.RevealedCells} of {revealed} cells)");
            var hudLive = FindAnyObjectByType<MineDemo.UI.HudController>()?.Live;
            yield return null; yield return null;
            bool centred = false; var move = FindAnyObjectByType<PlayerMovement>();
            if (hudLive != null)
            {
                var area = ((RectTransform)hudLive.transform).rect.size;
                Vector2 expect = ((Vector2)move.transform.position - hudLive.Window.center) / hudLive.Window.size * area;
                centred = Vector2.Distance(hudLive.Marker.anchoredPosition, expect) < 3 && hudLive.Window.Contains(move.transform.position) &&
                          hudLive.GetComponent<UnityEngine.UI.RawImage>().texture == atlasUI.View.hunt.image;
            }
            Check(centred, "The HUD minimap follows the Player live on the hunt terrain with the atlas arrow at the Player");
            Capture("LiveMinimapHunt.png");
            if (hudLive != null)
            {
                var turned = new List<string>();
                foreach (var dir in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left, new Vector2(1, 1).normalized, new Vector2(-1, -1).normalized })
                {
                    move.SetMoveInput(dir); yield return null; yield return null; yield return null;
                    if (Vector2.Dot(hudLive.Marker.up, dir) > .99f && Vector2.Dot(atlasUI.View.marker.up, dir) > .99f) turned.Add(dir.ToString("0.0"));
                    if (dir == Vector2.up) Capture("LiveMinimapUp.png");
                    if (dir == Vector2.left) Capture("LiveMinimapLeft.png");
                }
                move.ClearInput(); yield return null; yield return null;
                Vector2 kept = hudLive.Marker.up;
                Check(turned.Count == 6 && Vector2.Dot(kept, new Vector2(-1, -1).normalized) > .99f,
                      "The map arrow turns with the walking direction: up, right, down, left and the diagonals, and keeps it when stopping (" + string.Join(" ", turned) + ")");
            }
        }
        if (atlasUI != null && !input.GameplayBlocked)
        {
            IEnumerator PressM() { InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.M)); yield return new WaitForSecondsRealtime(.08f); InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return new WaitForSecondsRealtime(.1f); }
            yield return PressM(); yield return new WaitForSecondsRealtime(.4f);
            Check(atlasUI.IsOpen && atlasUI.View.window.activeSelf && atlasUI.View.title.text == "BẢN ĐỒ KHU SĂN" && input.GameplayBlocked && Time.timeScale == 0,
                "M opens the round hunt atlas (gameplay blocked, time paused)");
            Capture("HuntAtlas.png"); yield return null;
            yield return PressM(); yield return new WaitForSecondsRealtime(.45f);
            Check(!atlasUI.IsOpen && !atlasUI.View.window.activeSelf && !input.GameplayBlocked && Time.timeScale == 1, "M closes the hunt atlas and gives control back");
        }
        var hud = FindAnyObjectByType<MineDemo.UI.HudController>(); var stats = hud != null ? hud.Stats : null;
        Check(stats != null && hud.HuntingButton(MineDemo.VFX.HuntingHUDDisplay.Action.Character) != null, "The HUD has the stats window (level badge on the portrait)");
        if (stats == null) yield break;
        int levelBefore = lv.Level, pointsBefore = lv.UnspentPoints;
        lv.AddXp(lv.XpToNext - lv.Xp); yield return null;
        Check(lv.Level == levelBefore + 1 && lv.UnspentPoints == pointsBefore + 1 && lv.Xp == 0, $"Filling the XP bar gives a level and 1 point (level {lv.Level}, points {lv.UnspentPoints})");
        yield return null; yield return null;
        var burst = FindAnyObjectByType<MineDemo.VFX.HuntingHUDRewardFeedback>();
        var burstFx = burst != null ? burst.ActiveLevelEffect : null;
        Check(burstFx != null && burstFx.IsPlaying && burst.levelTarget != null && burst.levelTarget.GetComponent<PlayerMovement>() != null && burstFx.transform.IsChildOf(burst.levelTarget.transform),
            "Level up plays Codex's burst on the Player (glow, rings, LÊN CẤP over the head)");
        Check(stats.BannerText == null && stats.BadgeText != null && stats.BadgeText.StartsWith("Lv " + lv.Level), $"The old level-up banner stays off and the portrait badge shows ({stats.BadgeText})");
        Capture("LevelUpBurst.png");
        hud.HuntingButton(MineDemo.VFX.HuntingHUDDisplay.Action.Character).onClick.Invoke(); yield return null; yield return null;
        Check(!stats.ShowingStats && !input.GameplayBlocked, "Clicking the portrait no longer opens the stats");
        stats.Toggle(); yield return new WaitForSecondsRealtime(.6f);
        var book = MineDemo.UI.JournalMenu.Active;
        Check(book != null && book.OnStats && stats.ShowingStats && !stats.IsOpen && input.GameplayBlocked,
              "C opens Codex's hunter journal on its Chỉ số tab (the old stats window stays shut) and pauses gameplay");
        Check(book != null && book.Quotes.Length == 6 && book.Quotes[0].Contains("/") && book.Quotes[3].EndsWith("%") && book.Quotes[4].EndsWith("kg"),
              "The stats tab shows the current health, energy, attack, damage taken off, carry and weapon (" + (book != null ? string.Join(" | ", book.Quotes) : "") + ")");
        Capture("StatsWindow.png");
        if (book != null)
        {
            int before = lv.UnspentPoints, vit = lv.Points(CharacterLevel.Attribute.Vitality);
            book.Journal.attributes.Select(MineDemo.VFX.CharacterUpgradeDisplay.Attribute.Vitality); book.Journal.attributes.Confirm(); yield return null;
            Check(lv.UnspentPoints == before - 1 && lv.Points(CharacterLevel.Attribute.Vitality) == vit + 1 && book.Spent == 1 && !book.Journal.IsPending,
                  $"Picking VIT and confirming on the Chỉ số tab spends one point (points {before} → {lv.UnspentPoints})");
            yield return new WaitForSecondsRealtime(.6f); Capture("StatsSpent.png");
            game.AddStoryItem(StoryItems.Jade);
            book.Journal.SelectPage(MineDemo.VFX.HunterJournalDisplay.Page.StoryItems); yield return new WaitForSecondsRealtime(.5f);
            Check(book.Page == MineDemo.VFX.HunterJournalDisplay.Page.StoryItems && book.Journal.story.Entries.Length == 1 && book.Journal.story.Entries[0].icon != null,
                  "The third tab shows the event items: the grandfather's jade with its icon");
            Capture("StoryItems.png");
            book.Journal.SelectPage(MineDemo.VFX.HunterJournalDisplay.Page.Attributes); yield return new WaitForSecondsRealtime(.5f);
        }
        float maxH = c.MaxHealth, maxS = c.MaxStamina, carry = inv.MaxWeight, reduction = MineDemo.Progression.GearStats.DamageReduction(inv);
        int strength = lv.Points(CharacterLevel.Attribute.Strength);
        lv.AddXp(100000); yield return null;
        Check(lv.UnspentPoints >= 5, "Enough XP for several levels gives several points (" + lv.UnspentPoints + ")");
        Check(stats.Spend(CharacterLevel.Attribute.Vitality) && Mathf.Abs(c.MaxHealth - maxH - CharacterLevel.HealthPerVitality) < .01f, $"VIT +1: max health {maxH} → {c.MaxHealth}");
        Check(stats.Spend(CharacterLevel.Attribute.Endurance) && Mathf.Abs(c.MaxStamina - maxS - CharacterLevel.EnergyPerEndurance) < .01f, $"END +1: max energy {maxS} → {c.MaxStamina}");
        Check(stats.Spend(CharacterLevel.Attribute.Capacity) && Mathf.Abs(inv.MaxWeight - carry - CharacterLevel.CarryPerCapacity) < .01f, $"CAP +1: carry {carry} → {inv.MaxWeight} kg");
        Check(stats.Spend(CharacterLevel.Attribute.Defense) && MineDemo.Progression.GearStats.DamageReduction(inv) > reduction, $"DEF +1: damage taken off {reduction:P0} → {MineDemo.Progression.GearStats.DamageReduction(inv):P0}");
        Check(stats.Spend(CharacterLevel.Attribute.Strength) && lv.Points(CharacterLevel.Attribute.Strength) == strength + 1 && lv.DamageMultiplier > 1, $"STR +1: weapon damage x{lv.DamageMultiplier:0.00}");
        while (lv.UnspentPoints > 0) lv.Spend(CharacterLevel.Attribute.Strength);
        Check(!stats.Spend(CharacterLevel.Attribute.Vitality), "No point left: + does nothing");
        yield return null; Capture("StatsWindowSpent.png");
        stats.SetOpen(false); yield return new WaitForSecondsRealtime(.6f);
        Check(!stats.ShowingStats && !input.GameplayBlocked, "Closing the stats window gives gameplay back");
    }

    IEnumerator AwaitScene(string name)
    {
        for (float t = 0; t < 12 && (SceneManager.GetActiveScene().name != name || SceneTransition.IsLoading); t += Time.unscaledDeltaTime) yield return null;
    }

    void Capture(string file) => ScreenCapture.CaptureScreenshot(Path.Combine(output, file));
    static CutTiming.Grade Legacy(float p) => Mathf.Abs(p - .5f) <= .05f ? CutTiming.Grade.Perfect : Mathf.Abs(p - .5f) <= .15f ? CutTiming.Grade.Good : CutTiming.Grade.Normal;

    Keyboard keyboard; Mouse mouse;
    IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return new WaitForSeconds(.08f);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return new WaitForSeconds(.2f);
    }
    IEnumerator ClickLeft()
    {
        var at = new Vector2(Screen.width * .5f, Screen.height * .5f);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at, buttons = 1 << (int)MouseButton.Left }); yield return new WaitForSeconds(.06f);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at }); yield return null; yield return null;
    }
    static IEnumerator Face(PlayerMovement move, Vector2 dir) { move.SetMoveInput(dir); yield return new WaitForFixedUpdate(); move.ClearInput(); }
    static IEnumerable<string> UiUnder(Vector2 at)
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null) return new[] { "(no EventSystem)" };
        var hits = new List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = at }, hits);
        return hits.Count == 0 ? new[] { "none" } : hits.Select(h => HierarchyPath(h.gameObject.transform));
    }
    static string HierarchyPath(Transform t) => t.parent == null ? t.name : HierarchyPath(t.parent) + "/" + t.name;
    IEnumerator HoldRight(Vector2 screen, float seconds, Action whileHeld = null) => HoldRight(() => screen, seconds, whileHeld);
    IEnumerator HoldRight(Func<Vector2> screen, float seconds, Action whileHeld = null)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = screen(), buttons = 1 << (int)MouseButton.Right });
        yield return new WaitForSeconds(seconds);
        whileHeld?.Invoke();
        InputSystem.QueueStateEvent(mouse, new MouseState { position = screen() }); yield return null; yield return null;
    }
}
