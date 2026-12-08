using MineDemo.Hunting;
using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using UnityEngine;

namespace MineDemo.Audio
{
    [DisallowMultipleComponent]
    public sealed class PlayerSounds : MonoBehaviour
    {
        const float WalkStride = .62f, RunStride = .9f, ChopEvery = .48f, RustleEvery = .95f;

        PlayerMovement movement;
        HuntingBow bow;
        ButcherTiming butcher;
        HunterCharacterAnimator hunter;
        MineDemo.VFX.HunterAnimationEvents events;
        Vector3 lastPosition;
        float stride, lastStep = -10, nextChop, nextRustle;
        int seenShots, seenSwings;
        bool wasCharging, toolKnown;
        HandTool tool;
        HarvestablePlant harvesting;
        ButcherTiming.PlayState butcherState;

        public int Steps { get; private set; }
        public int EventSteps { get; private set; }

        void Start()
        {
            movement = GetComponent<PlayerMovement>();
            bow = GetComponent<HuntingBow>();
            hunter = GetComponent<HunterCharacterAnimator>();
            butcher = FindAnyObjectByType<ButcherTiming>();
            if (bow != null) { seenShots = bow.Shots; seenSwings = bow.MeleeSwings; }
            if (hunter != null && hunter.events != null) { events = hunter.events; events.Footstep += OnFootstepEvent; }
            lastPosition = transform.position;
        }

        void OnDestroy() { if (events != null) events.Footstep -= OnFootstepEvent; }

        void OnFootstepEvent() { EventSteps++; Step(); }

        void Step()
        {
            lastStep = Time.time; stride = 0; Steps++;
            GameAudio.Play("Player/Footstep", transform.position, GroundSurface.At(transform.position));
        }

        void Update()
        {
            Vector3 p = transform.position;
            float moved = ((Vector2)(p - lastPosition)).magnitude;
            lastPosition = p;
            bool walking = movement != null && movement.MovementInput.sqrMagnitude > .01f && moved > 0 && moved < 1;
            if (walking)
            {
                stride += moved;
                if (Time.time - lastStep > .5f && stride >= (movement.Dashing || movement.Sprinting ? RunStride : WalkStride)) Step();
            }
            else stride = Mathf.Min(stride, .3f);

            if (bow != null)
            {
                bool charging = bow.Charging;
                if (charging && !wasCharging) GameAudio.Play("Player/BowDraw");
                wasCharging = charging;
                if (bow.Shots != seenShots) { seenShots = bow.Shots; GameAudio.Play("Player/BowShoot"); }
                if (bow.MeleeSwings != seenSwings) { seenSwings = bow.MeleeSwings; GameAudio.Play("Player/Slash"); }
            }

            var game = GameSession.Instance;
            if (game != null)
            {
                var held = game.Inventory.HeldTool;
                if (toolKnown && held != tool)
                    GameAudio.Play(held == HandTool.Bow ? "Player/EquipBow" : held == HandTool.None ? "Player/Unequip" : "Player/EquipBlade");
                tool = held; toolKnown = true;
            }

            var plant = HarvestablePlant.Current;
            if (plant != null && plant != harvesting) { GameAudio.Play("Player/GatherRustle"); nextRustle = Time.time + RustleEvery; }
            else if (plant != null && Time.time >= nextRustle) { GameAudio.Play("Player/GatherRustle"); nextRustle = Time.time + RustleEvery; }
            if (harvesting != null && plant != harvesting && !harvesting.Ready) GameAudio.Play("Player/PickBerry");
            harvesting = plant;

            if (butcher == null) butcher = FindAnyObjectByType<ButcherTiming>();
            if (butcher != null)
            {
                var state = butcher.State;
                if (state == ButcherTiming.PlayState.Cutting && (butcherState != ButcherTiming.PlayState.Cutting || Time.time >= nextChop))
                { GameAudio.Play("Player/Butcher"); nextChop = Time.time + ChopEvery * Random.Range(.85f, 1.15f); }
                if (state == ButcherTiming.PlayState.Result && butcherState != ButcherTiming.PlayState.Result) GameAudio.Play("Player/Butcher");
                butcherState = state;
            }
        }
    }
}
