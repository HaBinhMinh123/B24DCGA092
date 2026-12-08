using UnityEngine;

namespace MineDemo.UI
{
    [CreateAssetMenu(menuName = "Mine Demo/Feedback UI Library")]
    public sealed class FeedbackUILibrary : ScriptableObject
    {
        public GameObject butcherDial, harvestProgress, itemReceived, beerPour, prohibited;
        [Header("Woodland windows (Codex InventoryUI / ServiceUI / CommerceUI)")]
        public GameObject sleepConfirmation, settings, buyShop, sellShop, equipmentUpgrade, backpack, warehouse, itemInfo, dialogue, contextPrompt, bowRepair;
        [Header("Codex ItemDetails / TimeSkipUI (2026-12-04)")]
        public GameObject itemDetails, timeSkip;
        [Header("Codex HunterJournal (backpack / stats / event items) and the grandfather jade gift (2026-12-04)")]
        public GameObject journal, jadeGift;
        public Sprite jadeIcon;
        [Tooltip("Chapter one keepsakes: the letter copy (M3) and the stream route notes (M4); Codex HUD icons.")]
        public Sprite letterIcon, routeNotesIcon;
        [Header("Codex story (2026-12-07): the recipe card when the story teaches a dish, the grandmother in the map")]
        public GameObject recipeUnlocked, grandmother, reunion;
        [Header("Codex white dog rescue (2026-12-03): the dog (wounded / recover / walk / idle) and the Player healing it")]
        public GameObject whiteDog, healWhiteDog;
        [Header("Codex Hunter Pixel fonts (PixelFontApplier puts them on every text)")]
        public TMPro.TMP_FontAsset pixelRegular, pixelStrong;
        public Font pixelLegacy, pixelLegacyStrong;

        private static FeedbackUILibrary instance;
        private static bool loaded;
        public static FeedbackUILibrary Instance
        {
            get { if (!loaded) { instance = Resources.Load<FeedbackUILibrary>("FeedbackUI"); loaded = true; } return instance; }
        }
    }
}
