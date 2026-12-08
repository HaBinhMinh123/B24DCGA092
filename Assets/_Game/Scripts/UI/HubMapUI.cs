using MineDemo.Player;
using UnityEngine;
using UnityEngine.UI;
using MineDemo.Progression;
using TMPro;
using MineDemo.World;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MineDemo.UI
{
    public sealed class HubMapUI : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private PlayerInputController playerInput;
        [SerializeField] private RectTransform mapImage, playerMarker;
        [SerializeField] private Vector2 worldMin=new Vector2(-18,-18),worldMax=new Vector2(18,18);
        [SerializeField] private GameObject mapPanel;
        [SerializeField] private Button closeButton, reopenButton;
        [SerializeField] private TMP_Text coinsText;
        [Header("Village atlas")]
        [SerializeField] private GameObject largeMapPanel;
        [SerializeField] private RectTransform largeMapImage,largePlayerMarker;
        [SerializeField] private Button miniMapButton,largeCloseButton,largeBackButton;
        [SerializeField] private TMP_Text locationText;
        [Tooltip("Codex round world atlas: when set, the large map opens it instead of the old village atlas panel (it also owns the M key).")]
        [SerializeField] private WorldAtlasUI atlas;
        public WorldAtlasUI Atlas=>atlas;
        private bool expanded,closingAtlas;
        private float previousScale=1;
        private GameObject previousSelection;
        public bool IsExpanded=>atlas!=null?atlas.IsOpen:expanded;
        public Vector2 LargeMarkerPosition=>atlas!=null&&atlas.View!=null?atlas.View.marker.anchoredPosition:largePlayerMarker!=null?largePlayerMarker.anchoredPosition:Vector2.zero;
        private GameSession game;
        private Vector2 lastPosition=new Vector2(float.NaN,float.NaN);
        private bool hiding;
        private void Awake(){mapPanel.SetActive(GamePreferences.ShowHubMap);if(largeMapPanel!=null)largeMapPanel.SetActive(false);}
        public Vector2 MarkerPosition => playerMarker.anchoredPosition;
        public bool IsVisible => mapPanel.activeSelf;
        private void OnEnable()
        {
            closeButton.onClick.AddListener(Hide);reopenButton.onClick.AddListener(OpenLargeMap);GamePreferences.Changed+=Refresh;Refresh();
            if(miniMapButton!=null)miniMapButton.onClick.AddListener(OpenLargeMap);
            if(largeCloseButton!=null)largeCloseButton.onClick.AddListener(CloseLargeMap);
            if(largeBackButton!=null)largeBackButton.onClick.AddListener(CloseLargeMap);
            game=GameSession.EnsureInstance();game.CoinsChanged+=RefreshCoins;RefreshCoins();
        }
        private void OnDisable()
        {
            closeButton.onClick.RemoveListener(Hide);reopenButton.onClick.RemoveListener(OpenLargeMap);GamePreferences.Changed-=Refresh;
            if(miniMapButton!=null)miniMapButton.onClick.RemoveListener(OpenLargeMap);
            if(largeCloseButton!=null)largeCloseButton.onClick.RemoveListener(CloseLargeMap);
            if(largeBackButton!=null)largeBackButton.onClick.RemoveListener(CloseLargeMap);
            if(expanded)FinishCloseAtlas();
            if(game!=null)game.CoinsChanged-=RefreshCoins;
        }
        private void RefreshCoins(){if(coinsText!=null)coinsText.text=game.CurrentCoins.ToString("N0")+" vàng";}
        public void Hide(){GamePreferences.SetHubMap(false);GamePreferences.Save();}
        public void Show(){GamePreferences.SetHubMap(true);GamePreferences.Save();}
        private void Update()
        {
            var keyboard=Keyboard.current;if(keyboard==null||atlas!=null)return;
            if(keyboard.mKey.wasPressedThisFrame){if(expanded)CloseLargeMap();else OpenLargeMap();}
            else if(expanded&&keyboard.escapeKey.wasPressedThisFrame)CloseLargeMap();
        }
        public void OpenLargeMap()
        {
            if(atlas!=null){atlas.Open();return;}
            if(expanded||closingAtlas||largeMapPanel==null||playerInput==null||playerInput.GameplayBlocked||SceneTransition.IsLoading)return;
            expanded=true;previousScale=Time.timeScale;playerInput.SetGameplayBlocked(this,true);Time.timeScale=0;
            previousSelection=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            largeMapPanel.SetActive(true);largeMapPanel.transform.SetAsLastSibling();lastPosition=new Vector2(float.NaN,float.NaN);
            if(largeCloseButton!=null)largeCloseButton.Select();UpdateMarkers();
        }
        public void CloseLargeMap()
        {
            if(atlas!=null){atlas.Close();return;}
            if(!expanded||closingAtlas)return;closingAtlas=true;
            var motion=largeMapPanel.GetComponent<PanelMotion>();if(motion!=null)motion.Hide(FinishCloseAtlas);else FinishCloseAtlas();
        }
        private void FinishCloseAtlas()
        {
            if(largeMapPanel!=null)largeMapPanel.SetActive(false);
            if(expanded){Time.timeScale=previousScale;if(playerInput!=null)playerInput.SetGameplayBlocked(this,false);}
            expanded=closingAtlas=false;
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(previousSelection!=null&&previousSelection.activeInHierarchy?previousSelection:null);
            previousSelection=null;
        }
        private void Refresh()
        {
            bool show=GamePreferences.ShowHubMap;
            var motion=mapPanel.GetComponent<PanelMotion>();
            if(show)
            {
                if(!mapPanel.activeSelf)mapPanel.SetActive(true);
                else if(hiding&&motion!=null)motion.Show();
                hiding=false;
            }
            else if(mapPanel.activeSelf&&!hiding)
            {
                hiding=true;
                void Done(){hiding=false;if(!GamePreferences.ShowHubMap)mapPanel.SetActive(false);}
                if(motion!=null)motion.Hide(Done);else Done();
            }
            lastPosition=new Vector2(float.NaN,float.NaN);
        }
        private void LateUpdate()
        {
            bool blocked=playerInput!=null&&playerInput.GameplayBlocked;
            reopenButton.interactable=closeButton.interactable=!blocked;
            if(miniMapButton!=null)miniMapButton.interactable=!blocked;
            UpdateMarkers();
        }
        private void UpdateMarkers()
        {
            if((!mapPanel.activeInHierarchy&&!expanded)||player==null)return;
            Vector2 position=player.position;if(position==lastPosition)return;lastPosition=position;
            float x=Mathf.Clamp01(Mathf.InverseLerp(worldMin.x,worldMax.x,position.x));
            float y=Mathf.Clamp01(Mathf.InverseLerp(worldMin.y,worldMax.y,position.y));
            playerMarker.anchoredPosition=new Vector2((x-.5f)*mapImage.rect.width,(y-.5f)*mapImage.rect.height);
            if(largePlayerMarker!=null&&largeMapImage!=null)largePlayerMarker.anchoredPosition=new Vector2((x-.5f)*largeMapImage.rect.width,(y-.5f)*largeMapImage.rect.height);
            if(locationText!=null)locationText.text=$"Vị trí của bạn   {position.x:0.0}, {position.y:0.0}";
        }
    }
}
