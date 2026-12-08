using System.Collections.Generic;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.VFX;
using MineDemo.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class WorldAtlasUI : MonoBehaviour
    {
        public WorldAtlasDisplay view;
        [Tooltip("HuntScene: the hunting area with exploration fog; otherwise the village.")]
        public bool huntMap;
        public Transform player;
        public PlayerInputController playerInput;
        private PlayerMovement movement;
        private bool open, closing;
        private float previousScale = 1;
        private GameObject previousSelection;

        public bool IsOpen => open;
        public WorldAtlasDisplay View => view;

        private void Start()
        {
            if (player == null) player = FindAnyObjectByType<PlayerMovement>()?.transform;
            if (playerInput == null) playerInput = FindAnyObjectByType<PlayerInputController>();
            if (player != null) movement = player.GetComponent<PlayerMovement>();
            if (view == null) return;
            view.window.SetActive(false);
            view.SelectMap(huntMap);
            view.Closed += Finish;
            if (huntMap) RestoreExploration();
            BuildPins();
            if (movement != null) view.Track(player.position, movement.FacingDirection);
        }

        private void OnDestroy()
        {
            if (view != null) view.Closed -= Finish;
            if (open) Restore();
        }

        public void Toggle() { if (open) Close(); else Open(); }

        public void Open()
        {
            if (open || view == null || SceneTransition.IsLoading) return;
            if (playerInput != null && playerInput.GameplayBlocked) return;
            open = true; closing = false;
            previousScale = Time.timeScale; Time.timeScale = 0;
            if (playerInput != null) playerInput.SetGameplayBlocked(this, true);
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            transform.SetAsLastSibling();
            Track();
            view.Open();
            if (view.close != null) view.close.Select();
        }

        public void Close()
        {
            if (!open || closing) return;
            closing = true;
            view.Close();
        }

        private void Finish()
        {
            if (!open) return;
            Restore();
        }

        private void Restore()
        {
            open = closing = false;
            Time.timeScale = previousScale;
            if (playerInput != null) playerInput.SetGameplayBlocked(this, false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
            previousSelection = null;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys == null || view == null) return;
            if (keys.mKey.wasPressedThisFrame) Toggle();
            else if (open && keys.escapeKey.wasPressedThisFrame) Close();
        }

        private void LateUpdate() { if (!open) Track(); else PlacePins(); }

        private void Track()
        {
            if (view == null || player == null) return;
            Vector2 input = movement != null ? movement.MovementInput : Vector2.zero;
            var heading = input.sqrMagnitude > .01f ? Snap8(input) : Vector2.zero;
            view.Track(player.position, heading);
            if (huntMap) Remember(player.position);
            PlacePins();
        }

        public static Vector2 Snap8(Vector2 v)
        {
            float step = Mathf.Round(Mathf.Atan2(v.y, v.x) / (Mathf.PI / 4)) * (Mathf.PI / 4);
            return new Vector2(Mathf.Cos(step), Mathf.Sin(step));
        }

        const float ExploredCell = 2f;
        private readonly HashSet<Vector2Int> remembered = new HashSet<Vector2Int>();
        private static Vector2Int CellOf(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x / ExploredCell), Mathf.FloorToInt(p.y / ExploredCell));
        private static Vector2 CentreOf(Vector2Int c) => new Vector2((c.x + .5f) * ExploredCell, (c.y + .5f) * ExploredCell);
        private Vector2 Nowhere => view.hunt.world.min - new Vector2(1000, 1000);
        public int RememberedCells => remembered.Count;

        public void RestoreExploration()
        {
            var game = GameSession.Instance;
            if (game == null || view == null) return;
            remembered.Clear();
            foreach (var cell in game.HuntExplored)
            {
                if (!remembered.Add(cell)) continue;
                view.Track(Nowhere, Vector2.zero);
                view.Track(CentreOf(cell), Vector2.zero);
            }
            view.Track(Nowhere, Vector2.zero);
            view.FlushFog();
        }

        private void Remember(Vector2 position)
        {
            var game = GameSession.Instance;
            if (game == null || !view.hunt.world.Contains(position)) return;
            var cell = CellOf(position);
            if (remembered.Add(cell)) game.HuntExplored.Add(cell);
        }

        private readonly List<(RectTransform pin, Vector2 position)> pins = new List<(RectTransform, Vector2)>();
        private RectTransform pinLayer;
        public int PinCount => pins.Count;
        public IEnumerable<(RectTransform pin, Vector2 position)> Pins => pins;

        private void BuildPins()
        {
            if (view == null || view.mapFrame == null) return;
            pinLayer = new GameObject("Landmark Pins", typeof(RectTransform)).GetComponent<RectTransform>();
            pinLayer.SetParent(view.mapFrame, false);
            pinLayer.anchorMin = pinLayer.anchorMax = pinLayer.pivot = new Vector2(.5f, .5f); pinLayer.sizeDelta = Vector2.zero;
            var font = view.title != null ? view.title.font : null;
            foreach (var mark in MapLandmarks.Gather()) pins.Add((MapLandmarks.Pin(pinLayer, mark, font, 12, 17), mark.position));
            PlacePins();
        }

        private void PlacePins()
        {
            if (pinLayer == null) return;
            Rect bounds = huntMap ? view.hunt.world : view.hub.world;
            Vector2 frame = view.mapFrame.sizeDelta;
            pinLayer.SetAsLastSibling();
            foreach (var (pin, position) in pins)
            {
                pin.anchoredPosition = (position - bounds.center) / bounds.size * frame;
                pin.localScale = Vector3.one * (view.IsOverview ? .8f : 1f);
            }
        }
    }
}
