using System.Linq;
using MineDemo.Player;
using MineDemo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class CharacterHud : MonoBehaviour
    {
        [SerializeField] private PlayerInputController input;
        [SerializeField] private TMP_Text characterName,healthText,staminaText,equipmentText,storageText;
        [SerializeField] private Image healthFill,staminaFill;
        [SerializeField] private GameObject journal,mainPage,sidePage,journalBody;
        [SerializeField] private Button mainTab,sideTab,closeJournal,reopenJournal,collapseJournal;
        [SerializeField] private TMP_Text mainTabLabel,guideProgress,collapseLabel;
        [SerializeField] private TMP_Text journalBadge;
        [SerializeField] private TMP_Text[] objectiveLabels;
        [SerializeField] private Image[] objectiveChecks;
        private GameSession game;
        private bool closing;
        private Button[] buttons;
        public bool JournalVisible=>journal.activeSelf;
        public int GuideCompleted => game.TutorialStep != GameSession.IslandLesson.None
            ? (game.TutorialStep >= GameSession.IslandLesson.GoToHunt ? 1 : 0) +
              (game.TutorialStep >= GameSession.IslandLesson.FollowToRestaurant ? 1 : 0) +
              (game.TutorialStep == GameSession.IslandLesson.Complete ? 1 : 0)
            : (game.HasVillageConversation ? 1 : 0) + (game.ProcessedRunCount > 0 ? 1 : 0) + (game.HasSlept ? 1 : 0);
        private void OnEnable()
        {
            game=GameSession.EnsureInstance();game.Character.Changed+=RefreshVitals;game.Upgrades.Changed+=RefreshEquipment;
            buttons=new[]{mainTab,sideTab,closeJournal,reopenJournal,collapseJournal};
            game.Storage.Changed+=RefreshEquipment;game.HubGuideChanged+=RefreshGuide;game.StoryChanged+=RefreshGuide;
            game.Inventory.Changed+=RefreshEquipment;game.Wear.Changed+=RefreshEquipment;
            game.QuestsChanged+=RefreshQuests;game.Inventory.Changed+=RefreshQuests;
            mainTab.onClick.AddListener(ShowMain);sideTab.onClick.AddListener(ShowSide);closeJournal.onClick.AddListener(HideJournal);
            reopenJournal.onClick.AddListener(ShowJournal);collapseJournal.onClick.AddListener(Collapse);
            RefreshVitals();RefreshEquipment();RefreshGuide();RefreshQuests();ShowMain();reopenJournal.gameObject.SetActive(!journal.activeSelf);
        }
        private void OnDisable()
        {
            if(game!=null){game.QuestsChanged-=RefreshQuests;game.Inventory.Changed-=RefreshQuests;}
            if(game!=null){game.Character.Changed-=RefreshVitals;game.Upgrades.Changed-=RefreshEquipment;game.Storage.Changed-=RefreshEquipment;game.Inventory.Changed-=RefreshEquipment;game.Wear.Changed-=RefreshEquipment;game.HubGuideChanged-=RefreshGuide;game.StoryChanged-=RefreshGuide;}
            mainTab.onClick.RemoveListener(ShowMain);sideTab.onClick.RemoveListener(ShowSide);closeJournal.onClick.RemoveListener(HideJournal);
            reopenJournal.onClick.RemoveListener(ShowJournal);collapseJournal.onClick.RemoveListener(Collapse);
        }
        private void RefreshVitals()
        {
            if(characterName==null||healthText==null||staminaText==null||healthFill==null||staminaFill==null)return;
            var c=game.Character;characterName.text=c.Name;healthFill.fillAmount=c.Health/c.MaxHealth;staminaFill.fillAmount=c.Stamina/c.MaxStamina;
            healthText.text=$"Máu  {c.Health:0} / {c.MaxHealth:0}";
            var rest=PlayerStamina.Current;
            staminaText.text=rest!=null&&rest.Exhausted?"Kiệt sức · về nhà ngủ":rest!=null&&Time.time-rest.RefusedAt<1.5f?"<color=#FF7A5C>Không đủ năng lượng!</color>":$"Năng lượng  {c.Stamina:0} / {c.MaxStamina:0}";
        }
        private void RefreshEquipment()
        {
            if(equipmentText==null||storageText==null)return;
            var bag=game.Inventory;var held=bag.HeldItem?.Resource;
            string wear=WeaponWear.Wears(held)?(game.Wear.IsBroken(held)?" <color=#FF7A5C>(HỎNG)</color>":$" {game.Wear.Current(held)}/{game.Wear.Max(held)}"):"";
            equipmentText.text=$"Tay: {(held!=null?held.DisplayName:"trống")}{wear}   •   Túi {bag.UsedSlots}/{bag.Capacity}   •   {bag.Weight:0.#}/{bag.MaxWeight:0} kg";
            storageText.text=$"Kho: {game.Storage.TotalQuantity:N0} tài nguyên";
        }
        private void RefreshGuide()
        {
            bool[] done={game.HasVillageConversation,game.ProcessedRunCount>0,game.HasSlept};
            string[] names={"Trò chuyện với người dân","Hoàn tất một chuyến đi săn","Về nhà ngủ một giấc"};
            if (game.TutorialStep != GameSession.IslandLesson.None)
            {
                done = new[] { game.TutorialStep >= GameSession.IslandLesson.GoToHunt,
                    game.TutorialStep >= GameSession.IslandLesson.FollowToRestaurant,
                    game.TutorialStep == GameSession.IslandLesson.Complete };
                names = new[] { "Theo ông về nhà, lấy đồ và trang bị", "Chuyến săn đầu tiên", "Ca làm ở nhà hàng, về nhà ngủ" };
            }
            for(int i=0;i<3;i++){objectiveLabels[i].text=names[i];objectiveLabels[i].color=done[i]?new Color(.27f,.39f,.26f):new Color(.30f,.23f,.17f);objectiveChecks[i].enabled=done[i];}
            guideProgress.text=GuideCompleted==3?"Đã hoàn tất hướng dẫn":"Hướng dẫn  •  "+GuideCompleted+" / 3";mainTabLabel.text=GuideCompleted==3?"Chính (0)":"Chính (1)";
            if(journalBadge!=null){journalBadge.transform.parent.gameObject.SetActive(GuideCompleted<3);journalBadge.text=(3-GuideCompleted).ToString();}
            var story=game.TutorialStep==GameSession.IslandLesson.Complete?MineDemo.World.ChapterOne.JournalPage:null;
            if(story.HasValue)
            {
                var (title,goals,ticks)=story.Value;
                for(int i=0;i<3;i++){bool on=i<goals.Length;objectiveLabels[i].gameObject.SetActive(on);objectiveChecks[i].gameObject.SetActive(on);if(!on)continue;
                    objectiveLabels[i].text=goals[i];objectiveLabels[i].color=ticks[i]?new Color(.27f,.39f,.26f):new Color(.30f,.23f,.17f);objectiveChecks[i].enabled=ticks[i];}
                int left=ticks.Where((t,i)=>!t&&!goals[i].StartsWith("Tùy chọn")).Count();
                guideProgress.text=title;mainTabLabel.text="Chính (1)";
                if(journalBadge!=null){journalBadge.transform.parent.gameObject.SetActive(left>0);journalBadge.text=left.ToString();}
            }
            else for(int i=0;i<3;i++){objectiveLabels[i].gameObject.SetActive(true);objectiveChecks[i].gameObject.SetActive(true);}
            if(game.TutorialStep==GameSession.IslandLesson.Complete&&!journalWanted&&journal.activeSelf&&!closing){journal.SetActive(false);reopenJournal.gameObject.SetActive(true);}
        }
        private TMP_Text questList;
        public string QuestListText => questList != null ? questList.text : "";
        public string MainPageTitle => guideProgress != null ? guideProgress.text : "";
        private void RefreshQuests()
        {
            if(sidePage==null||game==null)return;
            if(questList==null)
            {
                foreach(Transform child in sidePage.transform)child.gameObject.SetActive(false);
                var rt=(RectTransform)new GameObject("Quest List",typeof(RectTransform)).transform;rt.SetParent(sidePage.transform,false);
                rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=new Vector2(10,6);rt.offsetMax=new Vector2(-10,-6);
                questList=rt.gameObject.AddComponent<TextMeshProUGUI>();questList.font=mainTabLabel.font;questList.fontSize=14;questList.color=new Color(.30f,.23f,.17f);
                questList.alignment=TextAlignmentOptions.TopLeft;questList.raycastTarget=false;questList.textWrappingMode=TextWrappingModes.Normal;
            }
            var taken=MineDemo.Quests.QuestBoard.Accepted.ToList();
            questList.text=taken.Count==0?"Chưa nhận việc nào.\nXem bảng nhiệm vụ ở quảng trường.":string.Join("\n",taken.Select(q=>
            {int have=q.Item!=null?game.Inventory.GetQuantity(q.Item.Id):0;
             return $"<b>{q.Title}</b>\n  {MineDemo.Quests.QuestBoard.GiverName(q)} cần {q.Amount} {q.Item?.DisplayName}: {Mathf.Min(have,q.Amount)}/{q.Amount}"+(have>=q.Amount?"  <color=#3E6B2E>✓ đem đến</color>":"");}));
            var label=sideTab.GetComponentInChildren<TMP_Text>();if(label!=null)label.text=$"Phụ ({taken.Count})";
        }
        private void Update()
        {
            bool allowed=input==null||!input.GameplayBlocked;
            if(PlayerStamina.Current!=null&&Time.time-PlayerStamina.Current.RefusedAt<1.7f)RefreshVitals();
            foreach(var b in buttons)if(b.interactable!=allowed)b.interactable=allowed;
            if(allowed&&Keyboard.current!=null&&Keyboard.current.jKey.wasPressedThisFrame){if(JournalVisible)HideJournal();else ShowJournal();}
        }
        public void ShowMain(){mainPage.SetActive(true);sidePage.SetActive(false);SetTab(mainTab,true);SetTab(sideTab,false);}
        public void ShowSide(){mainPage.SetActive(false);sidePage.SetActive(true);SetTab(mainTab,false);SetTab(sideTab,true);}
        static void SetTab(Button button,bool selected){var motion=button.GetComponent<ButtonHoverEffect>();if(motion!=null)motion.selectedState=selected;button.GetComponentInChildren<TMP_Text>().fontStyle=selected?FontStyles.Bold:FontStyles.Normal;}
        public void HideJournal()
        {
            if(closing||!journal.activeSelf)return;closing=true;
            void Done(){journal.SetActive(false);reopenJournal.gameObject.SetActive(true);closing=false;}
            var motion=journal.GetComponent<PanelMotion>();if(motion!=null)motion.Hide(Done);else Done();
        }
        static bool journalWanted;
        public void ShowJournal(){if(closing)return;if(game!=null&&game.TutorialStep==GameSession.IslandLesson.Complete)journalWanted=true;journalBody.SetActive(true);collapseLabel.text="−";journal.SetActive(true);reopenJournal.gameObject.SetActive(false);}
        private void Collapse()
        {
            HideJournal();
        }
    }
}
