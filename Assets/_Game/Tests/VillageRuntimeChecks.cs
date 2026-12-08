#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MineDemo.Player;
using MineDemo.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

public sealed class VillageRuntimeChecks : MonoBehaviour
{
    readonly List<string> report=new List<string>();string output;int failed;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(Environment.GetCommandLineArgs().Any(a=>a=="--village-check"||a=="--equipment-check")){var g=new GameObject("Village Runtime Checks");DontDestroyOnLoad(g);g.AddComponent<VillageRuntimeChecks>();}}
    void Check(bool success,string label){report.Add((success?"PASS: ":"FAIL: ")+label);Debug.Log(report[report.Count-1]);if(!success)failed++;}
    void CheckBareHanded(string where){var p=FindObjectsByType<MineDemo.Player.HunterCharacterAnimator>(FindObjectsSortMode.None).FirstOrDefault(a=>a.GetComponent<PlayerMovement>()!=null);var bare=p!=null?p.GetComponent<MineDemo.Player.HunterUnarmedScene>():null;var pose=p!=null?p.GetComponent<MineDemo.Player.HunterEquipmentPose>():null;var held=p!=null?p.GetComponent<MineDemo.Player.PlayerHeldItem>():null;
        Check(bare!=null&&bare.Active&&p.animator.runtimeAnimatorController!=null&&p.animator.runtimeAnimatorController.name.StartsWith("HunterUnarmed")&&(pose==null||(!pose.enabled&&pose.State==null))&&(held==null||held.Shown==null),$"{where}: the hunter is bare-handed (Codex HunterUnarmed8, state {p?.State}, no weapon pose or held item)");}
    IEnumerator Start()
    {
        output=Environment.GetCommandLineArgs().First(a=>a.StartsWith("--village-output=")).Substring(17);Directory.CreateDirectory(output);Application.runInBackground=true;Time.timeScale=1;
        UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        yield return SceneManager.LoadSceneAsync("HubScene");yield return new WaitForSeconds(.6f);
        if(Environment.GetCommandLineArgs().Contains("--equipment-check")){yield return EquipmentChecks();File.WriteAllLines(Path.Combine(output,"Equipment.txt"),report);Application.Quit(failed==0?0:1);yield break;}
        var move=FindAnyObjectByType<PlayerMovement>();var body=move.GetComponent<Rigidbody2D>();var input=move.GetComponent<PlayerInputController>();input.enabled=false;
        Check(MineDemo.Audio.GameAudio.Ambience=="Ambience/Hub"&&MineDemo.Audio.GameAudio.AmbiencePlaying&&move.GetComponent<MineDemo.Audio.PlayerSounds>()!=null&&MineDemo.Audio.GameAudio.PlayCount("Ui/Coins")==0,"HubScene plays the village ambience; the Player has its sounds; no coin sound on entering the game ("+MineDemo.Audio.GameAudio.Ambience+")");
        Check(MineDemo.Audio.WaterSound.Instance!=null&&MineDemo.Audio.WaterSound.Instance.Bodies>=4,"HubScene water sounds: river, ponds and sea ("+(MineDemo.Audio.WaterSound.Instance!=null?MineDemo.Audio.WaterSound.Instance.Bodies:0)+")");
        var hubPortals=FindObjectsByType<ScenePortal>(FindObjectsSortMode.None);
        foreach(var portal in hubPortals)portal.enabled=false;
        yield return CheckHubUI(move,input);
        Check(SceneManager.GetActiveScene().GetRootGameObjects().Any(g=>g.name.StartsWith("Modular Hub")&&!g.activeSelf)&&GameObject.Find("Village Hub/Walkable Ground")!=null,"Epic RPG village replaces the disabled legacy Hub art");
        var yardFence=GameObject.Find("Village Hub/Props/Yard Fence").GetComponentInChildren<BoxCollider2D>();
        body.position=(Vector2)yardFence.bounds.center+Vector2.down*.9f;body.linearVelocity=Vector2.zero;yield return new WaitForFixedUpdate();move.SetMoveInput(Vector2.up);yield return new WaitForSeconds(.35f);move.ClearInput();Check(body.position.y<yardFence.bounds.min.y,"Yard fence panels are solid");
        var well=GameObject.Find("Village Hub/Town Square/Fountain");var wellCollider=well.GetComponent<BoxCollider2D>();var wellPosition=(Vector2)wellCollider.bounds.center;var wellHalf=(Vector2)wellCollider.bounds.extents;
        Vector2[] wellStarts={new Vector2(0,-wellHalf.y-.7f),new Vector2(0,wellHalf.y+.7f),new Vector2(-wellHalf.x-.7f,0),new Vector2(wellHalf.x+.7f,0)};Vector2[] wellDirections={Vector2.up,Vector2.down,Vector2.right,Vector2.left};
        for(int i=0;i<4;i++)
        {
            move.ClearInput();body.position=wellPosition+wellStarts[i];body.linearVelocity=Vector2.zero;yield return new WaitForFixedUpdate();move.SetMoveInput(wellDirections[i]);yield return new WaitForSeconds(.35f);move.ClearInput();
            Check(!wellCollider.OverlapPoint(body.position),"Fountain footprint blocks approach side "+i);
        }
        body.position=wellPosition+Vector2.down*(wellHalf.y+.4f);yield return new WaitForFixedUpdate();move.RequestJump();move.SetMoveInput(Vector2.up);yield return new WaitForSeconds(1);move.ClearInput();Check(!wellCollider.OverlapPoint(body.position)&&body.position.y<wellPosition.y,"Jump cannot pass through fountain base");
        var stairs=GameObject.Find("Village Hub/Mine Entrance/WoodenStairs");Vector2 stairPosition=stairs.transform.position;
        body.position=stairPosition+Vector2.down*.25f;body.linearVelocity=Vector2.zero;yield return new WaitForFixedUpdate();move.SetMoveInput(Vector2.up);yield return new WaitForSeconds(.18f);move.ClearInput();Check(body.position.y>stairPosition.y+.35f,"Mine stairs central lane stays walkable");Check(stairs.GetComponentInChildren<SpriteRenderer>().sortingOrder<move.GetComponent<VillageCharacterAnimator>().visual.sortingOrder,"Player renders above stair tread");
        for(int i=0;i<2;i++){body.position=stairPosition+new Vector2(i==0?-1.2f:1.2f,.55f);body.linearVelocity=Vector2.zero;yield return new WaitForFixedUpdate();move.SetMoveInput(i==0?Vector2.right:Vector2.left);yield return new WaitForSeconds(.35f);move.ClearInput();Check(i==0?body.position.x<stairPosition.x-.8f:body.position.x>stairPosition.x+.8f,"Mine stair railing blocks side "+i);}
        Check(!hubPortals.Any(p=>p.Target==ScenePortal.Destination.Mine)&&GameObject.Find("Village Hub/Mine Entrance/MineEntrance")==null&&!FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t=>t.name.StartsWith("MiningCart")),"The village has no mine: no mine door, gate or mining carts");
        var horse=GameObject.Find("Village Hub/Props/VillageHorse").GetComponentInChildren<SpriteRenderer>();var fire=GameObject.Find("Village Hub/Props/Campfire").GetComponentInChildren<SpriteRenderer>();var horseFrames=new HashSet<Sprite>{horse.sprite};var fireFrames=new HashSet<Sprite>{fire.sprite};for(int i=0;i<10;i++){yield return new WaitForSeconds(.12f);horseFrames.Add(horse.sprite);fireFrames.Add(fire.sprite);}Check(horseFrames.Count>1,"Horse idle changes real sprite frames");Check(fireFrames.Count>1,"Campfire changes real sprite frames");
        var smoke=FindObjectsByType<Animator>(FindObjectsSortMode.None).Where(a=>a.name=="Chimney Smoke").ToArray();
        Check(smoke.Length==3&&smoke.All(a=>a.runtimeAnimatorController!=null),"Three chimney smoke prefab animators configured on village chimneys");
        var puff=smoke.First().transform.GetChild(0);Vector3 smokeBefore=puff.localPosition;yield return new WaitForSeconds(.4f);
        Check(Vector3.Distance(smokeBefore,puff.localPosition)>.05f,"Chimney smoke rises in runtime");
        Check(smoke.SelectMany(a=>a.GetComponentsInChildren<SpriteRenderer>()).Any(s=>s.color.a>.1f),"Chimney smoke is visible with animated opacity");
        var ridge=GameObject.Find("Village Hub/Mine Entrance/Northern Mountain").GetComponentsInChildren<PolygonCollider2D>();
        Check(ridge.Length==3&&ridge.All(c=>c.enabled&&!c.isTrigger),"Northern rock modules have solid collision");
        var cliff=ridge.OrderBy(c=>c.transform.position.x).First();
        body.position=new Vector2(cliff.bounds.center.x,cliff.bounds.min.y-.7f);body.linearVelocity=Vector2.zero;
        yield return new WaitForFixedUpdate();move.SetMoveInput(Vector2.up);yield return new WaitForSeconds(.65f);move.ClearInput();
        Check(body.position.y<cliff.bounds.min.y,"Player cannot walk through northern cliff footprint");
        var services=FindObjectsByType<NpcInteractable>(FindObjectsSortMode.None).Where(n=>n.Definition!=null&&n.Definition.Id.StartsWith("service_")).ToArray();
        Check(services.Length==2,"Inn and Food reuse the existing dialogue interaction contract");
        var labels=FindObjectsByType<TMPro.TextMeshPro>(FindObjectsSortMode.None);
        Check(new[]{"NHÀ NGHỈ","NÂNG CẤP","BÃI VẬT TƯ","TRẠI THỢ SĂN","RỪNG SĂN","CHỢ","THỊT"}.All(name=>labels.Any(t=>t.text==name))&&!labels.Any(t=>t.text.Contains("MỎ")),"Seven readable world-space village labels, none about the mine (the Shop sign went with ShopScene, the Mine sign with the Mine)");
        foreach(var service in services)
        {
            move.ClearInput();body.position=(Vector2)service.transform.position+Vector2.down*.55f;body.linearVelocity=Vector2.zero;
            move.SetMoveInput(Vector2.up);yield return new WaitForFixedUpdate();move.ClearInput();yield return null;
            Check(ReferenceEquals(move.GetComponent<PlayerInteraction>().GetCurrentTarget(),service),service.Definition.DisplayName+" reachable interaction selected nearby");
            int coinsBefore=MineDemo.Progression.GameSession.Instance.CurrentCoins;
            int talkBefore=MineDemo.Audio.GameAudio.PlayCount("Npc/Talk");
            move.GetComponent<PlayerInteraction>().TryInteract();yield return null;
            var dialogue=FindObjectsByType<MineDemo.UI.DialogueUI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single();
            Check(dialogue.IsOpen&&input.GameplayBlocked,service.Definition.DisplayName+" opens existing dialogue and locks gameplay input");
            Check(MineDemo.Audio.GameAudio.PlayCount("Npc/Talk")>talkBefore,service.Definition.DisplayName+" speaks with the villager mumble (Npc/Talk)");
            double pausedTime=MineDemo.Progression.GameSession.Instance.HubElapsedSeconds;yield return new WaitForSeconds(.12f);
            Check(Math.Abs(MineDemo.Progression.GameSession.Instance.HubElapsedSeconds-pausedTime)<.0001,service.Definition.DisplayName+" UI pauses Hub clock");
            Check(MineDemo.Progression.GameSession.Instance.CurrentCoins==coinsBefore,service.Definition.DisplayName+" introduction does not charge Coins");
            var dialogueX=dialogue.CloseButtonView;
            yield return new WaitForSecondsRealtime(.25f);Check(IsPointerTarget(dialogueX),service.Definition.DisplayName+" dialogue X is visible and clickable");
            CaptureWithUI(service.Definition.Id+"_dialogue.png");dialogueX.onClick.Invoke();Check(input.GameplayBlocked,service.Definition.DisplayName+" stays locked during close animation");yield return new WaitForSecondsRealtime(.35f);Check(!dialogue.IsOpen&&!input.GameplayBlocked,service.Definition.DisplayName+" X close restores gameplay input");
            Camera.main.GetComponent<CameraFollow>().Snap();CaptureWorld(service.Definition.Id+".png");
        }
        var restaurant=GameObject.Find("Village Hub/Buildings/Restaurant").transform;
        body.position=(Vector2)restaurant.position+new Vector2(-6,-.7f);body.linearVelocity=Vector2.zero;
        yield return new WaitForFixedUpdate();move.SetMoveInput(Vector2.up);yield return new WaitForSeconds(.45f);move.ClearInput();
        Check(body.position.y<restaurant.position.y+.5f,"Restaurant facade blocks walking into the building");
        body.position=new Vector2(-2,-1);body.linearVelocity=Vector2.zero;yield return new WaitForFixedUpdate();
        Vector2 origin=body.position;move.SetMoveInput(Vector2.right);yield return new WaitForSeconds(.3f);float straight=Vector2.Distance(origin,body.position);Check(straight>.9f,"Right movement");Check(move.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Walk_Right"),"Walk Right animation");move.ClearInput();
        origin=body.position;move.SetMoveInput(Vector2.up);yield return new WaitForSeconds(.3f);Check(body.position.y-origin.y>.9f,"Up movement");Check(move.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Walk_Up"),"Walk Up animation");move.ClearInput();
        body.position=new Vector2(-2,-1);yield return new WaitForFixedUpdate();origin=body.position;move.SetMoveInput(new Vector2(-1,1));yield return new WaitForSeconds(.3f);float diagonal=Vector2.Distance(origin,body.position);Check(Mathf.Abs(diagonal-straight)<.35f,"Normalized diagonal speed");move.ClearInput();
        move.RequestJump();float peak=0;bool jumpState=false;for(float t=0;t<1.1f;t+=.05f){yield return new WaitForSeconds(.05f);peak=Mathf.Max(peak,move.VisualHeight);var state=move.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0);jumpState|=move.GetComponentInChildren<Animator>().transform.localPosition.y>.5f&&(state.IsName("Idle_Up")||state.IsName("Idle_Left")||state.IsName("Walk_Up")||state.IsName("Walk_Left"));}
        Check(peak<.05f&&move.IsGrounded&&!jumpState,"Jumping is removed: a jump request leaves the Player on the ground ("+peak.ToString("0.00")+")");
        body.position=new Vector2(-2,-1);move.SetMoveInput(Vector2.left);yield return new WaitForSeconds(.2f);Check(move.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Walk_Left"),"Walk Left animation");move.SetMoveInput(Vector2.down);yield return new WaitForSeconds(.2f);Check(move.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Walk_Down"),"Walk Down animation");move.ClearInput();yield return new WaitForSeconds(.18f);Check(move.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Idle_Down"),"Idle returns when stopped");
        body.position=(Vector2)restaurant.position+new Vector2(5,-1.2f);body.linearVelocity=Vector2.zero;move.SetMoveInput(Vector2.up);yield return new WaitForSeconds(.7f);Check(body.position.y<restaurant.position.y+.5f,"Shop wall blocks Player");move.RequestJump();yield return new WaitForSeconds(1);Check(body.position.y<restaurant.position.y+.5f,"Jump cannot cross Shop wall");move.ClearInput();
        foreach(var p in hubPortals.Where(p=>p.Target!=ScenePortal.Destination.Hunt))
        {
            body.position=(Vector2)p.transform.position+Vector2.down*1.2f;yield return new WaitForFixedUpdate();
            Check(!p.CanApproach(move.gameObject),p.Target+" far approach rejected");
            body.position=(Vector2)p.transform.position+Vector2.down*.5f;yield return new WaitForFixedUpdate();
            Check(p.CanApproach(move.gameObject)&&!p.CanTarget(move.gameObject)&&string.IsNullOrEmpty(p.InteractionPrompt),p.Target+" automatic entrance has no E prompt");
        }
        body.position=Vector2.zero;move.ClearInput();yield return new WaitForSeconds(.2f);Camera.main.GetComponent<CameraFollow>().Snap();
        var day=FindAnyObjectByType<HubTimeOfDay>();var game=MineDemo.Progression.GameSession.Instance;
        double clockBefore=game.HubElapsedSeconds;yield return new WaitForSeconds(.15f);Check(game.HubElapsedSeconds>clockBefore,"Hub clock advances naturally while playing");
        float noonLight=0,nightLight=0;var window=GameObject.Find("Village Hub/Buildings/Inn House/Night Window Light").GetComponent<UnityEngine.Rendering.Universal.Light2D>();var lamp=GameObject.Find("Village Hub/Town Square/Street Lamp/Warm Light").GetComponent<UnityEngine.Rendering.Universal.Light2D>();float noonLamp=0;float noonWindow=0;
        foreach(var phase in new[]{("Morning",9f,"SÁNG"),("Noon",13f,"TRƯA"),("Afternoon",17f,"CHIỀU"),("Night",22f,"TỐI")})
        {
            game.AdvanceHubTime(Mathf.Repeat(phase.Item2-day.Hour,24)/24*day.DayDurationSeconds);yield return null;yield return null;
            Check(day.Period==phase.Item3,"Hub phase "+phase.Item1+" evaluates actual persistent clock");
            Camera.main.GetComponent<CameraFollow>().Snap();CaptureWithUI("Runtime"+phase.Item1+".png");
            if(phase.Item1=="Noon"){noonLight=day.TotalEnvironmentIntensity;noonWindow=window.intensity;noonLamp=lamp.intensity;}
            if(phase.Item1=="Night")nightLight=day.AmbientIntensity;
        }
        Check(noonLight>1.18f&&nightLight<=.23f&&nightLight>=.18f,"Noon is brighter and night is much darker with a readable ambient floor");
        Check(window.intensity>noonWindow*2,"Inn window light grows stronger at night");
        Check(lamp.isActiveAndEnabled&&lamp.intensity>noonLamp*3,"Town Square street lamp lights up at night");
        foreach(var view in new[]{("NightSquare",new Vector2(0,0)),("NightRestaurant",new Vector2(16,10))}){body.position=view.Item2;yield return new WaitForFixedUpdate();Camera.main.GetComponent<CameraFollow>().Snap();yield return null;CaptureWorld(view.Item1+".png");}
        day.ApplyHour(18.99f);float beforeBoundary=day.AmbientIntensity;day.ApplyHour(19.01f);Check(Mathf.Abs(day.AmbientIntensity-beforeBoundary)<.02f,"Lighting blends continuously across evening boundary");yield return null;
        foreach(var p in hubPortals)p.enabled=true;
        int coins=game.CurrentCoins;
        Check(FindAnyObjectByType<MineDemo.UI.MineEntryConfirmation>(FindObjectsInactive.Include)==null,"No mine entry window is left in the village");
        var shop=FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).Single(p=>p.Target==ScenePortal.Destination.Shop);
        yield return WalkIntoDoor(shop);yield return new WaitForSeconds(.4f);
        Check(shop.IsClosed&&!SceneTransition.IsLoading&&!input.GameplayBlocked&&SceneManager.GetActiveScene().name=="HubScene","Walking into the closed Shop neither prompts nor loads");
        var home=FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).Single(p=>p.Target==ScenePortal.Destination.Home);
        yield return WalkIntoDoor(home);
        Check(SceneTransition.IsLoading&&input.GameplayBlocked,"Walking into the home door starts the transition without E");
        Check(SceneTransitionCurtain.Instance.Opacity>0&&SceneTransitionCurtain.Instance.Opacity<1,"Transition opacity animates between clear and covered");CaptureWithUI("HomeFade.png");
        yield return AwaitScene("HomeScene");Check(SceneManager.GetActiveScene().name=="HomeScene","The home doorway loads HomeScene");
        Check(!FindAnyObjectByType<PlayerInputController>().GameplayBlocked,"Home input is restored after fade-in");
        CheckBareHanded("Home");
        double outsideHub=game.HubElapsedSeconds;yield return new WaitForSeconds(.2f);Check(game.HubElapsedSeconds==outsideHub,"Being at home does not advance the stored Hub clock");
        Check(game.Character.Health==72&&game.Character.Stamina>=61,"Character status persists through Hub, Mine and Home transitions (stamina only refills)");
        CaptureWithUI("HomeInside.png");
        var homeChestUI=FindAnyObjectByType<MineDemo.UI.ChestUI>();var homeChest=FindObjectsByType<StorageChest>(FindObjectsSortMode.None).Single(c=>c.Type==StorageChest.Kind.Home);
        var knife=game.Configuration.FindResource("hunting_knife");var meat=game.Configuration.FindResource("rabbit_meat");
        {int free=0;while(free<game.Inventory.Capacity&&game.Inventory.GetSlot(free)!=null)free++;
         game.Inventory.TryMove(MineDemo.Progression.SlotArea.Weapon,1,MineDemo.Progression.SlotArea.Bag,free,game.Inventory.GetWeaponSlot(1),out _);
         if(!game.Inventory.Items.Any(s=>MineDemo.UI.ChestUI.HomeAccepts(s.Item)&&!s.Item.IsTool))game.Inventory.Add(game.Configuration.Resources.First(r=>MineDemo.UI.ChestUI.HomeAccepts(r)&&!r.IsTool&&!r.IsWearable&&r.BuyPrice==0),3);}
        homeChest.Interact(FindAnyObjectByType<PlayerMovement>().gameObject);yield return null;
        Check(homeChestUI.IsOpen&&FindAnyObjectByType<PlayerInputController>().GameplayBlocked,"[F] at the chest opens the home chest and blocks gameplay");
        Check(homeChest.LidOpen&&homeChestUI.Window.ChestMode&&homeChestUI.Window.Stock==game.HomeChest,"The chest lid opens and the Shop-style window shows the home chest");
        {
            var w=homeChestUI.Window;var drag=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            var stoneCell=w.bagCells.First(c=>c.gameObject.activeSelf&&c.Item?.Resource!=null&&MineDemo.UI.ChestUI.HomeAccepts(c.Item.Resource));var stone=stoneCell.Item.Resource;int had=game.Inventory.GetQuantity(stone.Id);
            w.BeginDrag(stoneCell,drag);bool stored=w.DropOn(w.warehouseCells[0]);w.Refresh();
            Check(stored&&game.HomeChest.GetQuantity(stone.Id)>0&&game.Inventory.GetQuantity(stone.Id)<had,"Dragging a bag stack onto the chest grid stores it ("+w.Status+")");
            var chestCell=w.warehouseCells.First(c=>c.ResourceId==stone.Id);var empty=w.bagCells.First(c=>c.gameObject.activeSelf&&c.Item==null);
            w.BeginDrag(chestCell,drag);bool taken=w.DropOn(empty);w.Refresh();
            Check(taken&&game.Inventory.GetQuantity(stone.Id)==had&&game.HomeChest.GetQuantity(stone.Id)==0,"Dragging the chest stack onto an empty bag cell takes it back ("+w.Status+")");
        }
        int knivesInBag=game.Inventory.GetQuantity(knife.Id);
        Check(knivesInBag==1&&homeChestUI.Deposit(knife)&&game.HomeChest.GetQuantity(knife.Id)==1&&game.Inventory.GetQuantity(knife.Id)==0,"The home chest stores the knife from the bag");
        game.Inventory.Add(meat,1);yield return new WaitForSeconds(.6f);yield return CaptureScreen("HomeChest.png");
        Check(!homeChestUI.Deposit(meat)&&homeChestUI.LastMessage.Contains("nhà hàng")&&game.HomeChest.GetQuantity(meat.Id)==0,"Food is refused by the home chest (it goes to the restaurant pantry)");
        Check(homeChestUI.Withdraw(knife)&&game.Inventory.GetQuantity(knife.Id)==1&&game.HomeChest.GetQuantity(knife.Id)==0,"The knife can be taken back from the chest");
        game.Inventory.TryRemove(meat,1);homeChestUI.Close();yield return null;
        for(int i=0;i<game.Inventory.Capacity;i++)if(game.Inventory.GetSlot(i)?.Resource==knife){game.Inventory.TryMove(MineDemo.Progression.SlotArea.Bag,i,MineDemo.Progression.SlotArea.Weapon,1,game.Inventory.GetSlot(i),out _);break;}
        Check(!homeChestUI.IsOpen&&!homeChest.LidOpen&&!FindAnyObjectByType<PlayerInputController>().GameplayBlocked,"Closing the chest window closes the lid and gives control back");
        var bed=FindAnyObjectByType<HomeBed>();int today=bed.Day;
        var homeInput=FindAnyObjectByType<PlayerInputController>();bed.Interact(homeInput.gameObject);yield return null;
        Check(bed.ConfirmOpen&&homeInput.GameplayBlocked&&bed.UsesCodexConfirm,"[F] at the bed first asks whether to sleep (Codex sleep window)");yield return new WaitForSecondsRealtime(.5f);CaptureWithUI("SleepConfirm.png");
        bed.CancelSleep();yield return new WaitForSecondsRealtime(.4f);Check(!bed.ConfirmOpen&&!GameObject.Find("Sleep Confirm")&&!homeInput.GameplayBlocked&&bed.Day==today,"ĐỂ SAU closes the question and nothing changes");
        Check(bed.InteractionPrompt=="[F] Ngủ · sang ngày "+(today+1),"The bed offers to sleep until the next day ("+bed.InteractionPrompt+")");
        yield return bed.Sleep(FindAnyObjectByType<PlayerInputController>());
        Check(bed.Day==today+1&&game.Character.Health==game.Character.MaxHealth&&game.Character.Stamina==game.Character.MaxStamina&&game.HasSlept,"Sleeping wakes on the next morning with full health and stamina");
        Check(bed.PlayedNewDayCard&&!bed.Sleeping&&!homeInput.GameplayBlocked&&bed.NewDayShown!=null&&bed.NewDayShown.EndsWith((today+1).ToString("00")),"Sleeping plays the new-day card (Codex) up to the new date and gives control back ("+bed.NewDayShown+")");
        var homeExit=FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).Single(p=>p.Target==ScenePortal.Destination.Hub);
        move=FindAnyObjectByType<PlayerMovement>();body=move.GetComponent<Rigidbody2D>();move.GetComponent<PlayerInputController>().enabled=false;
        body.position=(Vector2)homeExit.transform.position+Vector2.up*1.1f;body.linearVelocity=Vector2.zero;yield return new WaitForFixedUpdate();
        move.SetMoveInput(Vector2.down);for(float t=0;t<2&&!SceneTransition.IsLoading;t+=Time.deltaTime)yield return null;move.ClearInput();
        yield return AwaitScene("HubScene");move=FindAnyObjectByType<PlayerMovement>();body=move.GetComponent<Rigidbody2D>();move.GetComponent<PlayerInputController>().enabled=false;
        Check(Vector2.Distance(body.position,GameObject.Find("Systems/SpawnPoints/HubHomeReturnSpawn").transform.position)<.15f,"Leaving home returns in front of the cottage door");yield return new WaitForSeconds(.4f);
        Check(SceneManager.GetActiveScene().name=="HubScene"&&!SceneTransition.IsLoading,"Returning from home does not bounce immediately back inside");
        Check(FindAnyObjectByType<HubTimeOfDay>().Day==today+1,"The village clock shows the new day after sleeping");
        Check(FindObjectsByType<MineDemo.Progression.GameSession>(FindObjectsSortMode.None).Length==1&&game.CurrentCoins==coins,"One GameSession and Coins persist through confirmed/automatic transitions");
        Check(FindObjectsByType<SceneTransitionCurtain>(FindObjectsSortMode.None).Length==1,"Curtain duplicates are removed safely after repeated reloads");
        var restaurantDoor=FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).Single(p=>p.Target==ScenePortal.Destination.Restaurant);
        Check(restaurantDoor.transform.parent.name=="Restaurant"&&FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).Single(p=>p.Target==ScenePortal.Destination.Shop).transform.parent.name=="NW House Hall","Restaurant manor door leads to the restaurant; the Shop door is on the purple hall");
        yield return WalkIntoDoor(restaurantDoor);yield return AwaitScene("RestaurantScene");
        Check(SceneManager.GetActiveScene().name=="RestaurantScene"&&FindAnyObjectByType<MineDemo.Player.HunterCharacterAnimator>()!=null,"Walking into the restaurant door loads RestaurantScene with the Hunter character");
        CaptureWithUI("RestaurantInside.png");
        var restaurantExit=FindObjectsByType<ScenePortal>(FindObjectsSortMode.None).Single(p=>p.Target==ScenePortal.Destination.Hub);
        move=FindAnyObjectByType<PlayerMovement>();body=move.GetComponent<Rigidbody2D>();move.GetComponent<PlayerInputController>().enabled=false;
        body.position=(Vector2)restaurantExit.transform.position+Vector2.up*1.1f;body.linearVelocity=Vector2.zero;yield return new WaitForFixedUpdate();
        move.SetMoveInput(Vector2.down);for(float t=0;t<2&&!SceneTransition.IsLoading;t+=Time.deltaTime)yield return null;move.ClearInput();
        yield return AwaitScene("HubScene");move=FindAnyObjectByType<PlayerMovement>();body=move.GetComponent<Rigidbody2D>();move.GetComponent<PlayerInputController>().enabled=false;
        Check(SceneManager.GetActiveScene().name=="HubScene"&&Vector2.Distance(body.position,GameObject.Find("Systems/SpawnPoints/HubRestaurantReturnSpawn").transform.position)<.15f,"Leaving the restaurant returns in front of the manor");
        yield return new WaitForSeconds(.4f);Check(SceneManager.GetActiveScene().name=="HubScene"&&!SceneTransition.IsLoading,"Returning from the restaurant does not bounce back inside");
        Check(game.HasVillageConversation&&game.HasSlept&&FindAnyObjectByType<MineDemo.UI.CharacterHud>().GuideCompleted==2,"Guide completes NPC conversation and sleeping at home (Mine step waits while the Mine is closed)");
        File.WriteAllLines(Path.Combine(output,"Runtime.txt"),report);Application.Quit(failed==0?0:1);
    }
    IEnumerator CheckHubUI(PlayerMovement movement,PlayerInputController input)
    {
        var settings=FindAnyObjectByType<MineDemo.UI.GameplaySettingsMenu>();var map=FindAnyObjectByType<MineDemo.UI.HubMapUI>();
        Check(settings!=null&&map!=null,"Hub has native settings and minimap controllers");
        var characterHUD=FindAnyObjectByType<MineDemo.UI.CharacterHud>();var profile=MineDemo.Progression.GameSession.Instance.Character;
        Check(profile.Name==MineDemo.Progression.GameSession.Instance.Configuration.CharacterName&&profile.Health==profile.MaxHealth&&profile.Stamina==profile.MaxStamina,"New session initializes one named character with full Health and Stamina");
        profile.SetHealth(-5);Check(profile.Health==0,"Health cannot become negative");profile.SetHealth(99999);Check(profile.Health==profile.MaxHealth&&!profile.SetStamina(float.NaN),"Status values clamp to maxima and reject NaN");profile.SetHealth(72);profile.SetStamina(61);Canvas.ForceUpdateCanvases();
        yield return new WaitForSecondsRealtime(.6f);var huntingHud=FindAnyObjectByType<MineDemo.UI.HudController>().Hunting;var session=MineDemo.Progression.GameSession.Instance;
        Check(huntingHud!=null&&huntingHud.isActiveAndEnabled&&FindAnyObjectByType<MineDemo.UI.HudController>().GetComponent<CanvasGroup>().alpha==0,"The Codex hunting HUD replaces the Woodland visual (hidden, click-through)");
        Check(characterHUD.transform.Find("Village Name")==null&&Mathf.Abs(huntingHud.healthFill.fillAmount-.72f)<.01f&&Mathf.Abs(huntingHud.energyFill.fillAmount-.61f)<.01f&&huntingHud.healthValue.text.StartsWith("72 /")&&huntingHud.energyValue.text.StartsWith("61 /"),
              $"HUD meters update from session status events ({huntingHud.healthValue.text}, {huntingHud.energyValue.text})");
        Check(huntingHud.goldValue.text==session.CurrentCoins.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))&&FindAnyObjectByType<MineDemo.UI.HudController>().LoadLabel!=null&&FindAnyObjectByType<MineDemo.UI.HudController>().LoadLabel.Contains("kg")&&huntingHud.xpCaption.text.Contains("CẤP"),
              $"HUD shows persistent Coins, XP and the carried load ({huntingHud.goldValue.text}, {huntingHud.xpValue.text}, {huntingHud.weightValue.text})");
        var journal=characterHUD.transform.Find("Quest Journal");journal.Find("Side Tasks Tab").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Check(journal.Find("Journal Body/Side Page").gameObject.activeSelf,"Quest journal side tab shows honest empty state");journal.Find("Main Tasks Tab").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Check(journal.GetComponent<RectTransform>().rect.size==new Vector2(420,264),"Compact quest journal occupies 420x264 reference pixels");
        journal.Find("Collapse Journal").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return new WaitForSecondsRealtime(.3f);
        var woodland=FindAnyObjectByType<MineDemo.UI.HudController>();var journalShortcut=woodland.HuntingButton(MineDemo.VFX.HuntingHUDDisplay.Action.Journal);
        Check(!characterHUD.JournalVisible&&journalShortcut.gameObject.activeInHierarchy,"Minimize hides the quest journal; the T journal shortcut stays on the HUD");
        Check(IsPointerTarget(journalShortcut),"The T journal shortcut has a real clickable target");CaptureWithUI("CollapsedScroll.png");
        journalShortcut.onClick.Invoke();yield return new WaitForSecondsRealtime(.3f);Check(characterHUD.JournalVisible&&journal.Find("Journal Body").gameObject.activeSelf&&characterHUD.GuideCompleted==0,"Clicking the journal shortcut restores the full journal without changing its progress");
        yield return PressKey(UnityEngine.InputSystem.Key.T);yield return new WaitForSecondsRealtime(.35f);Check(!characterHUD.JournalVisible,"T hides the quest journal");
        yield return PressKey(UnityEngine.InputSystem.Key.T);yield return new WaitForSecondsRealtime(.35f);Check(characterHUD.JournalVisible,"T shows the quest journal again");
        journal.Find("Close Journal").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return new WaitForSecondsRealtime(.3f);Check(!characterHUD.JournalVisible&&!input.GameplayBlocked&&Time.timeScale==1,"Journal X hides with animation and does not pause village gameplay");yield return PressKey(UnityEngine.InputSystem.Key.J);yield return new WaitForSecondsRealtime(.3f);Check(characterHUD.JournalVisible,"J restores the journal");
        Check(!FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Any(t=>t.name=="UI_InteractionPrompt"),"Obsolete fixed mining prompt does not leak into Hub HUD");
        bool savedMap=MineDemo.UI.GamePreferences.ShowHubMap,savedMute=MineDemo.UI.GamePreferences.Muted,savedMotion=MineDemo.UI.GamePreferences.ReducedMotion;
        MineDemo.UI.GamePreferences.SetReducedMotion(false);
        float savedVolume=MineDemo.UI.GamePreferences.Volume;bool savedFullscreen=Screen.fullScreen;
        Check(Mathf.Abs(Camera.main.orthographicSize-5.625f)<.01f,"Hub camera zoom 5.625 shows whole 32 px village tiles (3x at 1080p, 2x at 720p)");
        var mapFrame=map.GetComponentsInChildren<RectTransform>(true).Single(r=>r.name=="Village Minimap");
        Check(mapFrame.rect.width==264&&mapFrame.rect.height==274,"Minimap is compact at 264 by 274 reference pixels");
        Check(settings.openButton.GetComponentsInChildren<RectTransform>(true).Any(t=>t.name=="Brass Gear Icon"),"Settings toolbar uses a real gear graphic instead of a text button");
        var hover=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        UnityEngine.EventSystems.ExecuteEvents.Execute(settings.openButton.gameObject,hover,UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);yield return new WaitForSecondsRealtime(.15f);
        var settingsShortcut=woodland.HuntingButton(MineDemo.VFX.HuntingHUDDisplay.Action.Settings);
        Check(IsPointerTarget(settingsShortcut)&&settingsShortcut.GetComponentsInChildren<UnityEngine.UI.Image>(true).Any(i=>i.sprite!=null&&(i.sprite.name.Contains("Settings")||i.sprite.name.Contains("Gear"))),"The O shortcut shows the settings gear and is clickable");
        UnityEngine.EventSystems.ExecuteEvents.Execute(settings.openButton.gameObject,hover,UnityEngine.EventSystems.ExecuteEvents.pointerExitHandler);
        map.Show();yield return new WaitForSecondsRealtime(.3f);var markerBefore=map.MarkerPosition;var body=movement.GetComponent<Rigidbody2D>();body.position=new Vector2(1,-1);yield return new WaitForFixedUpdate();yield return null;
        Check(Vector2.Distance(markerBefore,map.MarkerPosition)>1,"Minimap marker follows actual Player world position");
        map.Hide();yield return new WaitForSecondsRealtime(.06f);Check(map.IsVisible&&mapFrame.GetComponent<CanvasGroup>().alpha<1,"Minimap close fades before hiding");yield return new WaitForSecondsRealtime(.25f);Check(!map.IsVisible,"Minimap X hides map");
        FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).Single(b=>b.name=="Hub Map Button").onClick.Invoke();yield return new WaitForSecondsRealtime(.3f);
        Check(map.IsExpanded&&input.GameplayBlocked&&Time.timeScale==0,"Map toolbar opens the large atlas even when minimap is hidden");
        var atlasUI=map.Atlas;Canvas.ForceUpdateCanvases();
        Check(atlasUI!=null&&atlasUI.View.window.activeInHierarchy&&!atlasUI.huntMap&&atlasUI.View.title.text=="BẢN ĐỒ LÀNG"&&atlasUI.View.terrain.texture!=null&&!atlasUI.View.fog.gameObject.activeSelf,"The map opens Codex's round village atlas (village terrain, no fog)");
        var atlasMarker=map.LargeMarkerPosition;Check(atlasUI!=null&&atlasUI.View.marker.gameObject.activeSelf&&atlasMarker.magnitude<MineDemo.VFX.WorldAtlasDisplay.MapDiameter*.5f,$"The atlas arrow marks the Player inside the round map ({atlasMarker})");
        if(atlasUI!=null){var zoomedMarker=atlasMarker;atlasUI.View.zoom.onClick.Invoke();Check(atlasUI.View.IsOverview&&atlasUI.View.marker.anchoredPosition!=zoomedMarker,"The atlas zoom button switches to the whole village");CaptureWithUI("LargeAtlasOverview.png");yield return null;atlasUI.View.zoom.onClick.Invoke();}
        double atlasClock=MineDemo.Progression.GameSession.Instance.HubElapsedSeconds;yield return new WaitForSecondsRealtime(.4f);Check(atlasClock==MineDemo.Progression.GameSession.Instance.HubElapsedSeconds,"Large map pauses Hub time while being read");CaptureWithUI("LargeAtlas.png");yield return null;
        var atlasX=atlasUI!=null?atlasUI.View.close:null;Check(atlasX!=null&&IsPointerTarget(atlasX),"Large map close button is reachable");if(atlasX!=null){atlasX.onClick.Invoke();atlasX.onClick.Invoke();}yield return new WaitForSecondsRealtime(.45f);
        Check(!map.IsExpanded&&!input.GameplayBlocked&&Time.timeScale==1&&!settings.IsOpen,"Atlas X closes once and restores gameplay without opening Settings");
        map.Show();yield return new WaitForSecondsRealtime(.3f);var miniButton=woodland.HuntingButton(MineDemo.VFX.HuntingHUDDisplay.Action.Map);Check(IsPointerTarget(miniButton),"The round Woodland minimap is a real clickable map control");miniButton.onClick.Invoke();yield return new WaitForSecondsRealtime(.3f);Check(map.IsExpanded,"Clicking the minimap expands the village map");yield return PressEscape();yield return new WaitForSecondsRealtime(.35f);Check(!map.IsExpanded&&!settings.IsOpen,"Escape closes atlas without opening another window");
        yield return PressKey(UnityEngine.InputSystem.Key.M);yield return new WaitForSecondsRealtime(.3f);Check(map.IsExpanded,"M hotkey opens the atlas");yield return PressKey(UnityEngine.InputSystem.Key.M);yield return new WaitForSecondsRealtime(.35f);Check(!map.IsExpanded&&!input.GameplayBlocked,"M hotkey closes the atlas and releases input");
        CheckBareHanded("Village");
        Vector2 Spot(string path,Vector2 offset)=>(Vector2)GameObject.Find(path).transform.position+offset;
        foreach(var location in new[]{("Plaza",new Vector2(0,-2)),("Shop",Spot("Systems/SpawnPoints/HubShopReturnSpawn",Vector2.zero)),("Mine",Spot("Systems/SpawnPoints/HubMineReturnSpawn",Vector2.zero)),("Upgrade",Spot("Village Hub/Buildings/Blacksmith/Upgrade Interaction",Vector2.down)),("NPC",Spot("Village Hub/NPCs/Foreman NPC",Vector2.down)),("Spawn",Spot("Systems/SpawnPoints/HubDefaultSpawn",Vector2.zero))})
        {
            body.position=location.Item2;yield return new WaitForFixedUpdate();Camera.main.GetComponent<CameraFollow>().Snap();
            var camera=Camera.main;var view=camera.WorldToViewportPoint(body.position);var cameraPosition=camera.transform.position;float halfWidth=camera.orthographicSize*camera.aspect;
            Check(view.x>.1f&&view.x<.9f&&view.y>.1f&&view.y<.9f&&cameraPosition.x-halfWidth>=-56.01f&&cameraPosition.x+halfWidth<=56.01f&&cameraPosition.y-camera.orthographicSize>=-48.01f&&cameraPosition.y+camera.orthographicSize<=52.01f,"Zoomed camera keeps Player visible and stays inside village bounds at "+location.Item1);
            CaptureWithUI("Camera_"+location.Item1+".png");
        }
        body.position=new Vector2(1,-1);yield return new WaitForFixedUpdate();Camera.main.GetComponent<CameraFollow>().Snap();CaptureWithUI("HubHUD.png");
        settings.openButton.onClick.Invoke();yield return new WaitForSecondsRealtime(.06f);CaptureWithUI("SettingsOpening.png");yield return new WaitForSecondsRealtime(.45f);
        var woodSettings=settings.panel.GetComponentInChildren<MineDemo.VFX.SettingsDisplay>(true);
        Check(settings.UsesCodexSettings&&woodSettings!=null&&woodSettings.gameObject.activeInHierarchy,"Settings opens Codex's woodland Settings window");
        Check(settings.IsOpen&&input.GameplayBlocked&&Time.timeScale==0,"Settings button opens animated pause window and blocks gameplay");
        double time=MineDemo.Progression.GameSession.Instance.HubElapsedSeconds;var position=body.position;yield return new WaitForSecondsRealtime(.2f);
        Check(time==MineDemo.Progression.GameSession.Instance.HubElapsedSeconds&&body.position==position,"Settings pauses Hub clock and movement");
        var slider=woodSettings.volume;var mute=woodSettings.muted;slider.value=.37f;mute.isOn=false;
        map.OpenLargeMap();Check(!map.IsExpanded,"Settings blocks opening the atlas behind its window");
        FindAnyObjectByType<HubTimeOfDay>().OpenTimeControl();Check(!FindAnyObjectByType<HubTimeOfDay>().IsTimeControlOpen,"Settings blocks opening time test controls behind it");
        Check(Mathf.Abs(AudioListener.volume-.37f)<.01f&&woodSettings.volumeLabel.text=="37%","Volume slider controls actual AudioListener gain and shows the percent");
        mute.isOn=true;Check(AudioListener.volume==0&&Mathf.Abs(slider.value-.37f)<.01f,"Mute silences audio without discarding selected volume");
        mute.isOn=false;Check(Mathf.Abs(AudioListener.volume-.37f)<.01f,"Unmute restores previous gain");
        woodSettings.tabs[1].onClick.Invoke();yield return null;Check(woodSettings.sections[1].activeInHierarchy&&!woodSettings.sections[0].activeInHierarchy&&woodSettings.fullscreen.gameObject.activeInHierarchy,"Display tab shows the display switches");
        var mapToggle=woodSettings.minimap;mapToggle.isOn=false;yield return new WaitForSecondsRealtime(.3f);Check(!map.IsVisible,"Settings map toggle hides minimap");mapToggle.isOn=true;yield return new WaitForSecondsRealtime(.3f);Check(map.IsVisible,"Settings map toggle restores minimap");
        var fullscreen=woodSettings.fullscreen;bool hadFullscreenKey=PlayerPrefs.HasKey("MachDa.Settings.Fullscreen");fullscreen.isOn=!savedFullscreen;yield return new WaitForSecondsRealtime(.5f);
        Check(Screen.fullScreen==!savedFullscreen,"Fullscreen toggle changes actual game window mode");fullscreen.isOn=savedFullscreen;yield return new WaitForSecondsRealtime(.5f);
        if(!savedFullscreen){Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);}
        if(!hadFullscreenKey)PlayerPrefs.DeleteKey("MachDa.Settings.Fullscreen");
        bool beforeMotion=MineDemo.UI.GamePreferences.ReducedMotion;woodSettings.reducedMotion.isOn=!beforeMotion;Check(MineDemo.UI.GamePreferences.ReducedMotion!=beforeMotion,"Reduce Motion switch changes real panel animation preference");
        MineDemo.UI.GamePreferences.SetReducedMotion(false);yield return new WaitForSecondsRealtime(.18f);CaptureWithUI("HubSettingsDisplay.png");
        woodSettings.tabs[2].onClick.Invoke();yield return null;Check(woodSettings.sections[2].activeInHierarchy,"Controls tab opens");CaptureWithUI("HubSettingsControls.png");
        woodSettings.tabs[0].onClick.Invoke();yield return null;CaptureWithUI("HubSettingsAudio.png");
        Check(IsPointerTarget(woodSettings.close),"Settings X is topmost clickable UI rather than covered by the backdrop");woodSettings.close.onClick.Invoke();woodSettings.close.onClick.Invoke();
        Check(input.GameplayBlocked,"Input stays locked during settings close animation");yield return new WaitForSecondsRealtime(.07f);CaptureWithUI("SettingsClosing.png");yield return new WaitForSecondsRealtime(.4f);
        Check(!settings.IsOpen&&!input.GameplayBlocked&&Time.timeScale==1,"Settings X closes once and restores time/input");
        settings.Open();yield return new WaitForSecondsRealtime(.45f);
        Check(Mathf.Abs(slider.value-.37f)<.01f&&!mute.isOn,"Reopening settings retains selected values");
        yield return PressEscape();yield return new WaitForSecondsRealtime(.45f);Check(!settings.IsOpen&&!input.GameplayBlocked,"Escape closes Settings without reopening it");
        int coinsBefore=MineDemo.Progression.GameSession.Instance.CurrentCoins;
        var upgrade=FindAnyObjectByType<MineDemo.UI.UpgradeUI>();Check(upgrade.TryOpen(),"Existing Upgrade panel still opens");yield return new WaitForSecondsRealtime(.3f);
        var upgradeX=upgrade.CloseXButton;Check(upgrade.UsesCodexWindow,"The workshop opens Codex's woodland upgrade window");
        Check(IsPointerTarget(upgradeX),"Upgrade X is reachable above its panel");CaptureWithUI("HubUpgrade.png");upgradeX.onClick.Invoke();Check(input.GameplayBlocked,"Upgrade close animation retains input lock");yield return new WaitForSecondsRealtime(.35f);
        Check(!upgrade.IsOpen&&!input.GameplayBlocked&&MineDemo.Progression.GameSession.Instance.CurrentCoins==coinsBefore,"Upgrade X closes existing UI without spending Coins");
        yield return CheckTimeControl(input);
        MineDemo.UI.GamePreferences.SetVolume(savedVolume);MineDemo.UI.GamePreferences.SetMuted(savedMute);MineDemo.UI.GamePreferences.SetHubMap(savedMap);MineDemo.UI.GamePreferences.SetReducedMotion(savedMotion);
        MineDemo.UI.GamePreferences.Save();
        Check(Screen.fullScreen==savedFullscreen,"Settings initialization leaves fullscreen mode unchanged");
    }
    IEnumerator CheckTimeControl(PlayerInputController input)
    {
        var clock=FindAnyObjectByType<HubTimeOfDay>();var game=MineDemo.Progression.GameSession.Instance;int originalDay=clock.Day;float originalHour=clock.Hour;
        int coins=game.CurrentCoins,stock=game.Storage.TotalQuantity;float health=game.Character.Health,stamina=game.Character.Stamina;
        var frame=GameObject.Find("MachDa Design/Hub HUD/Hub Clock").GetComponent<RectTransform>();var button=frame.GetComponent<UnityEngine.UI.Button>();
        Check(frame.anchorMax==Vector2.one&&frame.anchoredPosition.x== -276,"Clock sits next to map/settings controls instead of screen center");
        var clockFace=FindAnyObjectByType<MineDemo.UI.HudController>().clockButton;
        Check(IsPointerTarget(FindAnyObjectByType<MineDemo.UI.HudController>().HuntingButton(MineDemo.VFX.HuntingHUDDisplay.Action.Clock)),"The HUD clock is clickable (time skip; Shift + click opens the time test window)");clockFace.onClick.Invoke();yield return new WaitForSecondsRealtime(.3f);
        Check(clock.IsTimeControlOpen&&input.GameplayBlocked&&Time.timeScale==0,"Time test window locks movement and pauses the simulation while scrubbing");
        var panel=GameObject.Find("MachDa Design/Hub Time Test Panel");var slider=panel.GetComponentInChildren<UnityEngine.UI.Slider>();slider.value=22;yield return null;yield return null;
        Check(Mathf.Abs(clock.Hour-22)<.01f&&clock.AmbientIntensity<.24f&&frame.Find("Moon Icon").gameObject.activeSelf,"Time slider applies real night lighting and moon icon immediately");CaptureWithUI("TimeTestNight.png");
        var sun=FindAnyObjectByType<HubSunlight>();var shadowRoot=GameObject.Find("Systems/Hub Sunlight/Realtime Casters");
        var grade=FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None).Single(v=>v.name=="Hub Color Grade");
        Check(grade.sharedProfile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var tone)&&tone.saturation.value< -10&&tone.postExposure.value<0&&Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing,"Hub uses a saved restrained color grade with active camera post-processing");
        Check(sun!=null&&sun.CasterCount>20&&shadowRoot.GetComponentsInChildren<Collider2D>().Length==0,"One visual sunlight controller has authored object shadows without adding collision");
        var silhouettes=GameObject.Find("Systems/Hub Sunlight/Silhouette Shadows");
        Check(silhouettes!=null&&silhouettes.transform.childCount>20&&shadowRoot.GetComponentsInChildren<UnityEngine.Rendering.Universal.ShadowCaster2D>().Length==0,"Sun shadows follow each sprite's shape instead of box casters");
        Check(!sun.RealtimeSun.enabled&&shadowRoot.GetComponentsInChildren<UnityEngine.Rendering.Universal.ShadowCaster2D>().All(r=>!r.enabled)&&silhouettes.GetComponentsInChildren<SpriteRenderer>().All(s=>!s.enabled),"Realtime sun, its casters and the silhouette shadows disable at night");
        slider.value=8;yield return null;yield return null;Vector3 morningSun=sun.RealtimeSun.transform.localPosition;float morningShadow=sun.RealtimeSun.shadowIntensity,morningLength=sun.ShadowLengthScale;Check(morningSun.x>0&&sun.RealtimeSun.enabled&&sun.SunIntensity>0,"Morning realtime sun lights the village from the east (+x)");CaptureWithUI("SunMorning.png");
        var playerShadow=silhouettes.transform.Find(input.name+" Shadow");
        Check(playerShadow!=null&&playerShadow.position==input.transform.position&&input.GetComponentsInChildren<SpriteRenderer>().Any(s=>s.sprite==playerShadow.GetComponentInChildren<SpriteRenderer>().sprite),"Player shadow follows the ground position (the visual can jump) and casts its current frame");
        var morningShade=silhouettes.GetComponentsInChildren<SpriteRenderer>(true).OrderBy(s=>Vector2.Distance(s.transform.position,input.transform.position)).First();
        Check(morningShade.enabled&&morningShade.color.a>.1f&&morningShade.transform.parent.localToWorldMatrix.MultiplyVector(Vector3.up).x< -.05f,"Morning silhouette shadows show and lean west, away from the eastern sun");
        slider.value=12;yield return null;yield return null;Check(sun.RealtimeSun.transform.localPosition.y>morningSun.y&&sun.RealtimeSun.shadowIntensity<morningShadow&&sun.ShadowLengthScale<morningLength*.5f,"Noon realtime sun rises, shortens finite shadows and softens their contrast");CaptureWithUI("SunNoon.png");
        slider.value=17;yield return null;yield return null;Check(sun.RealtimeSun.transform.localPosition.x<0&&sun.RealtimeSun.shadowIntensity>morningShadow*.9f,"Afternoon realtime light moves to the west side of the village");
        {var noonShade=silhouettes.GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.enabled).OrderBy(s=>Vector2.Distance(s.transform.position,input.transform.position)).First();Check(noonShade.transform.parent.localToWorldMatrix.MultiplyVector(Vector3.up).x>.05f,"Afternoon silhouette shadows lean east, away from the western sun");}CaptureWithUI("SunAfternoon.png");
        Check(FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsSortMode.None).Count(l=>l.lightType==UnityEngine.Rendering.Universal.Light2D.LightType.Global)==1,"Virtual sun reuses the existing ambient light without a second Global Light");
        Canvas.ForceUpdateCanvases();{var spill=frame.GetComponentsInChildren<TMPro.TMP_Text>().Where(t=>t.isTextOverflowing&&t.color.a>.05f&&t.canvasRenderer.GetInheritedAlpha()>.05f&&!t.canvasRenderer.cull).ToArray();Check(spill.Length==0,"Clock hour, period and day fit beside the map buttons"+(spill.Length>0?" (spilling: "+string.Join(", ",spill.Select(t=>t.name+" '"+t.text+"' "+t.fontSize+" in "+t.rectTransform.rect.size+" margin "+t.margin))+")":""));}
        slider.value=12;yield return null;Check(clock.TotalEnvironmentIntensity>1.18f&&frame.Find("Sun Icon").gameObject.activeSelf,"Time slider applies real noon lighting and sun icon");
        panel.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Next Day").onClick.Invoke();Check(clock.Day==originalDay+1,"Next-day test button updates the persistent day");
        panel.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Previous Day").onClick.Invoke();Check(clock.Day==originalDay,"Previous-day test button returns to the prior day");
        Check(clock.SetTestTime(1,0)&&clock.Day==1&&Mathf.Abs(clock.Hour)<.01f,"Testing supports Day 1 before the normal 08:00 start");
        Check(!clock.SetTestTime(0,12)&&!clock.SetTestTime(1,float.NaN)&&clock.Day==1,"Invalid test dates are rejected without changing the clock");
        clock.SetTestTime(1,23.99f);game.AdvanceHubTime(1);yield return null;Check(clock.Day==2&&frame.Find("Day Label").GetComponent<TMPro.TMP_Text>().text=="NGÀY 02","Day counter rolls over at midnight");
        clock.SetTestTime(originalDay,originalHour);var freeze=panel.GetComponentInChildren<UnityEngine.UI.Toggle>();freeze.isOn=true;var close=panel.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Close Time Test");
        Check(IsPointerTarget(close),"Time test X is reachable");close.onClick.Invoke();close.onClick.Invoke();yield return new WaitForSecondsRealtime(.35f);double frozenTime=game.HubElapsedSeconds;yield return new WaitForSecondsRealtime(.15f);
        Check(!clock.IsTimeControlOpen&&clock.ClockFrozen&&game.HubElapsedSeconds==frozenTime&&!input.GameplayBlocked&&Time.timeScale==1,"Freeze keeps the chosen hour while gameplay resumes after X");
        clock.OpenTimeControl();yield return new WaitForSecondsRealtime(.3f);freeze.isOn=false;yield return PressEscape();yield return new WaitForSecondsRealtime(.35f);
        Check(!clock.IsTimeControlOpen&&!clock.ClockFrozen&&!input.GameplayBlocked&&!FindAnyObjectByType<MineDemo.UI.GameplaySettingsMenu>().IsOpen,"Escape closes time test and resumes clock without opening Settings");
        Check(game.CurrentCoins==coins&&game.Storage.TotalQuantity==stock&&game.Character.Health==health&&game.Character.Stamina==stamina,"Time testing does not alter Coins, stock or character status");
    }
    bool IsPointerTarget(UnityEngine.UI.Button button)
    {
        var eventSystem=UnityEngine.EventSystems.EventSystem.current;
        var point=RectTransformUtility.WorldToScreenPoint(null,button.GetComponent<RectTransform>().TransformPoint(button.GetComponent<RectTransform>().rect.center));
        var data=new UnityEngine.EventSystems.PointerEventData(eventSystem){position=point};var hits=new List<UnityEngine.EventSystems.RaycastResult>();eventSystem.RaycastAll(data,hits);
        return hits.Count>0&&hits[0].gameObject.transform.IsChildOf(button.transform);
    }
    IEnumerator PressEscape()
    {
        if(UnityEngine.InputSystem.Keyboard.current==null)yield break;
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));yield return null;yield return null;
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState());yield return null;
    }
    IEnumerator PressKey(UnityEngine.InputSystem.Key key)
    {
        if(UnityEngine.InputSystem.Keyboard.current==null)yield break;
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState(key));yield return null;yield return null;
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState());yield return null;
    }
    IEnumerator WalkIntoDoor(ScenePortal portal)
    {
        var movement=FindAnyObjectByType<PlayerMovement>();var rigidbody=movement.GetComponent<Rigidbody2D>();movement.ClearInput();
        rigidbody.position=(Vector2)portal.transform.position+Vector2.down*1.1f;rigidbody.linearVelocity=Vector2.zero;
        yield return new WaitForFixedUpdate();yield return null;movement.SetMoveInput(Vector2.up);yield return new WaitForSeconds(.28f);movement.ClearInput();
    }
    IEnumerator AwaitScene(string name)
    {
        float deadline=Time.realtimeSinceStartup+10;
        while((SceneManager.GetActiveScene().name!=name||SceneTransition.IsLoading)&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSeconds(.15f);
    }
    IEnumerator EquipmentChecks()
    {
        var game=MineDemo.Progression.GameSession.Instance;var ui=FindAnyObjectByType<MineDemo.UI.UpgradeUI>();var input=FindAnyObjectByType<PlayerInputController>();input.enabled=false;
        var kind=MineDemo.Progression.UpgradeKind.Backpack;var coal=game.Configuration.Resources.Single(r=>r.Id=="rabbit_pelt");
        Check(ui.TryOpen(),"Native equipment workshop opens and locks gameplay");yield return new WaitForSecondsRealtime(.35f);
        var panel=ui.Window.transform;var buy=ui.PurchaseButtonView;
        Check(IsPointerTarget(buy),"Upgrade purchase button is reachable by pointer");
        foreach(var category in new[]{("CUNG",MineDemo.Progression.UpgradeKind.Bow,1),("KIẾM",MineDemo.Progression.UpgradeKind.Sword,1),("BALO",MineDemo.Progression.UpgradeKind.Backpack,4),("DAO",MineDemo.Progression.UpgradeKind.Knife,1)})
        {
            ui.CategoryButtonView(category.Item2).onClick.Invoke();yield return null;
            var definition=game.Upgrades.GetDefinition(category.Item2);Check(Enumerable.Range(1,5).Select(definition.IconAtLevel).Where(i=>i!=null).Distinct().Count()==category.Item3,category.Item1+" has the workbook's distinct visual tiers across existing demo levels");
            Check(ui.NextNameView.text==definition.NameAtLevel(2),category.Item1+" preview shows the real next tier");
            CaptureWithUI("Workshop_"+category.Item1+".png");
        }
        ui.SelectKind(kind);
        var testCost=game.Upgrades.GetDefinition(kind).CostToLevel(2);var resourcesField=typeof(MineDemo.Progression.UpgradeCost).GetField("resources",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);var originalCosts=resourcesField.GetValue(testCost);
        var extra=new MineDemo.Progression.UpgradeResourceCost();var resourceFields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;var copper=game.Configuration.Resources.Single(r=>r.Id=="deer_hide");
        typeof(MineDemo.Progression.UpgradeResourceCost).GetField("resource",resourceFields).SetValue(extra,copper);typeof(MineDemo.Progression.UpgradeResourceCost).GetField("quantity",resourceFields).SetValue(extra,7);
        resourcesField.SetValue(testCost,testCost.Resources.Concat(new[]{extra}).ToArray());ui.SelectKind(kind);yield return null;
        var costRows=ui.CostRowsView.Cast<Transform>().Where(t=>t.gameObject.activeSelf&&t.Find("Resource Name")!=null).ToArray();Check(costRows.Length==2&&costRows[1].Find("Resource Name").GetComponent<TMPro.TMP_Text>().text==MineDemo.UI.UiTheme.NameFor(copper),"Multiple required resources each receive their own icon and quantity row");
        {var scroll=ui.CostRowsView.GetComponentInParent<UnityEngine.UI.ScrollRect>(true);if(scroll!=null)scroll.verticalNormalizedPosition=0;}yield return null;CaptureWithUI("Workshop_MultipleMaterials.png");
        resourcesField.SetValue(testCost,originalCosts);ui.SelectKind(kind);{var scroll=ui.CostRowsView.GetComponentInParent<UnityEngine.UI.ScrollRect>(true);if(scroll!=null)scroll.verticalNormalizedPosition=1;}
        foreach(var stock in new[]{game.Storage,game.HomeChest})stock.TryRemove(coal.Id,stock.GetQuantity(coal.Id));game.Inventory.TryRemove(coal,game.Inventory.GetQuantity(coal.Id));yield return null;
        int before=game.CurrentCoins;Check(!buy.interactable&&!ui.RequestUpgrade(kind,1)&&game.CurrentCoins==before&&game.Upgrades.GetLevel(kind)==1,"Missing materials disable purchase and spend nothing");
        Check(ui.StatusView.text.Contains("Thiếu 5 "+MineDemo.UI.UiTheme.NameFor(coal)),"Missing material name and exact quantity are visible");CaptureWithUI("Workshop_MissingMaterials.png");yield return new WaitForSecondsRealtime(.45f);
        game.Storage.Add(coal.Id,10);game.CreditCoins(50);yield return null;Check(game.CurrentCoins==150&&game.Storage.GetQuantity(coal.Id)==10,"Critical purchase fixture starts at 150 Coins and 10 rabbit pelts");
        var oldIcon=ui.CurrentIconView.sprite;buy.onClick.Invoke();buy.onClick.Invoke();yield return null;
        Check(game.CurrentCoins==70&&game.Storage.GetQuantity(coal.Id)==5&&game.Upgrades.GetLevel(kind)==2,"Double-click upgrades once: 70 Coins, 5 rabbit pelts, Backpack Lv2");
        Check(ui.CurrentIconView.sprite!=oldIcon&&ui.CurrentNameView.text==game.Upgrades.GetDefinition(kind).NameAtLevel(2),"The upgraded backpack replaces the equipped sprite and name immediately");
        yield return new WaitForSecondsRealtime(.45f);game.Storage.Add("deer_hide",5);yield return null;Check(!buy.interactable&&ui.StatusView.text.Contains("Thiếu "+(game.Upgrades.GetDefinition(kind).CostToLevel(3).Coins-game.CurrentCoins).ToString("N0")+" vàng"),"Insufficient Coins show the exact next-upgrade deficit ("+ui.StatusView.text+")");CaptureWithUI("Workshop_IronPurchased.png");
        game.CreditCoins(100000);foreach(var resource in game.Configuration.Resources)game.Storage.Add(resource.Id,1000);
        foreach(var equipmentKind in new[]{MineDemo.Progression.UpgradeKind.Backpack,MineDemo.Progression.UpgradeKind.Knife,MineDemo.Progression.UpgradeKind.Bow,MineDemo.Progression.UpgradeKind.Sword})
        {
            ui.SelectKind(equipmentKind);
            while(!game.Upgrades.IsMaxLevel(equipmentKind))
            {
                yield return new WaitForSecondsRealtime(.45f);int level=game.Upgrades.GetLevel(equipmentKind);var definition=game.Upgrades.GetDefinition(equipmentKind);var cost=definition.CostToLevel(level+1);
                int coins=game.CurrentCoins;var quantities=cost.Resources.ToDictionary(c=>c.Resource.Id,c=>game.Storage.GetQuantity(c.Resource.Id));
                buy.onClick.Invoke();buy.onClick.Invoke();yield return null;
                Check(game.Upgrades.GetLevel(equipmentKind)==level+1&&game.CurrentCoins==coins-cost.Coins&&cost.Resources.All(c=>game.Storage.GetQuantity(c.Resource.Id)==quantities[c.Resource.Id]-c.Quantity),equipmentKind+" Lv"+(level+1)+" spends its configured cost exactly once");
                Check(ui.CurrentIconView.sprite==definition.IconAtLevel(level+1),equipmentKind+" equipment artwork follows the persistent level");
                CaptureWithUI("Workshop_"+equipmentKind+"_Lv"+(level+1)+".png");
            }
            Check(!buy.interactable,"MAX level disables "+equipmentKind+" purchasing");
        }
        Check(game.Upgrades.GetValue(MineDemo.Progression.UpgradeKind.Backpack)==60,"Backpack Lv5 carries 60 slots");
        Check(game.Upgrades.GetValue(MineDemo.Progression.UpgradeKind.Knife)==45,"Knife Lv5 cuts in 45% of the base butchering time");
        Check(Mathf.Approximately(game.Upgrades.DamageMultiplier(MineDemo.Progression.UpgradeKind.Bow),1.75f)&&Mathf.Approximately(game.Upgrades.DamageMultiplier(MineDemo.Progression.UpgradeKind.Sword),1.75f),"Bow and sword Lv5 deal 175% damage");
        CaptureWithUI("Workshop_1600.png",1600,900);CaptureWithUI("Workshop_1920.png",1920,1080);
        Canvas.ForceUpdateCanvases();foreach(var label in panel.GetComponentsInChildren<TMPro.TMP_Text>().Where(t=>t.isActiveAndEnabled)){label.ForceMeshUpdate();Check(!label.isTextOverflowing,"Workshop label fits: "+label.name+" ("+label.text+")");}
        var cross=ui.CloseXButton;cross.onClick.Invoke();yield return new WaitForSecondsRealtime(.35f);Check(!ui.IsOpen&&!input.GameplayBlocked,"Workshop X closes with animation and restores input");
        int persistentCoins=game.CurrentCoins;yield return SceneManager.LoadSceneAsync("HomeScene");yield return null;yield return SceneManager.LoadSceneAsync("HubScene");yield return new WaitForSeconds(.3f);
        Check(MineDemo.Progression.GameSession.Instance==game&&game.CurrentCoins==persistentCoins&&game.Configuration.Upgrades.Where(d=>d.Kind!=MineDemo.Progression.UpgradeKind.Pickaxe&&d.Kind!=MineDemo.Progression.UpgradeKind.Lamp).All(d=>game.Upgrades.GetLevel(d.Kind)==5),"Coins and all upgraded equipment survive Home and Hub scene changes");
        ui=FindAnyObjectByType<MineDemo.UI.UpgradeUI>();Check(ui.TryOpen(),"Workshop reopens after scene changes without stale subscriptions");yield return new WaitForSecondsRealtime(.3f);yield return PressEscape();yield return new WaitForSecondsRealtime(.35f);Check(!ui.IsOpen&&!ui.PlayerInput.GameplayBlocked,"Escape closes the new workshop after its animation and restores input");
    }
    IEnumerator CaptureScreen(string file)
    {
        yield return new WaitForEndOfFrame();
        var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(output,file),image.EncodeToPNG());Destroy(image);
    }
    void CaptureWithUI(string file,int width=1280,int height=720)
    {
        var camera=Camera.main;var canvases=FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas&&c.enabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        var orders=canvases.Select(c=>c.sortingOrder).ToArray();
        for(int i=0;i<canvases.Length;i++){var c=canvases[i];c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=1;c.sortingOrder=orders[i]+10000;}
        Canvas.ForceUpdateCanvases();CaptureWorld(file,width,height);
        for(int i=0;i<canvases.Length;i++){var c=canvases[i];c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;c.sortingOrder=orders[i];}
    }
    void CaptureWorld(string file,int width=1280,int height=720)
    {
        var camera=Camera.main;var rt=new RenderTexture(width,height,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(output,file),image.EncodeToPNG());
        camera.targetTexture=null;RenderTexture.active=null;Destroy(rt);Destroy(image);
    }
}
#endif
