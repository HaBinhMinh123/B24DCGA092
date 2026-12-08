using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class HuntingBow : MonoBehaviour
    {
        [SerializeField] private PlayerInputController input;
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Sprite arrowSprite;
        [SerializeField] private Material arrowMaterial;
        [SerializeField, Min(1)] private float damage = 10;
        [Tooltip("Rest after a shot before the bow can be drawn again (the user, 2026-12-08: 1.8 s).")]
        [SerializeField, Min(.05f)] private float cooldown = 1.8f;
        [Header("Draw: hold right mouse, release to shoot")]
        [SerializeField, Min(.1f)] private float chargeSeconds = 1.2f;
        [SerializeField, Min(.5f)] private float minRange = 3.5f;
        [SerializeField, Min(1)] private float maxRange = 14;
        [SerializeField, Min(1)] private float minArrowSpeed = 9;
        [SerializeField, Min(1)] private float maxArrowSpeed = 16;
        [SerializeField] private Vector2 muzzleOffset = new Vector2(0, .55f);
        [Header("Draw bar above the Player (world space)")]
        [SerializeField] private Sprite barSprite;
        [SerializeField] private Vector2 barOffset = new Vector2(0, 1.9f);
        [SerializeField, Min(.1f)] private float barWidth = .9f;
        [Header("Normal attack: left click with a knife or sword, towards the walking direction")]
        [SerializeField, Min(.05f)] private float tapSeconds = .2f;
        [Tooltip("Walking speed while the bow is drawn (share of normal).")]
        [SerializeField, Range(0, 1)] private float drawSpeed = .1f;
        [SerializeField, Min(0)] private float meleeDamage = 5;
        [SerializeField, Min(.1f)] private float meleeReach = .8f;
        [SerializeField, Min(.1f)] private float meleeRadius = .75f;
        [SerializeField, Min(.05f)] private float meleeCooldown = .45f;
        [Tooltip("The Player stands still for the swing (knife or sword): no walking while the blade is out.")]
        [SerializeField, Min(0)] private float meleeRootSeconds = .4f;
        private float rootedUntil;
        public bool Swinging => Time.time < rootedUntil;
        private System.Collections.IEnumerator Root()
        {
            if (movement == null) movement = GetComponent<PlayerMovement>();
            if (movement == null) yield break;
            movement.SetSpeedFactor(transform, 0);
            while (Time.time < rootedUntil) yield return null;
            movement.SetSpeedFactor(transform, 1);
        }
        private void OnDisable() { if (movement != null) movement.SetSpeedFactor(transform, 1); rootedUntil = 0; }
        private float nextShot, nextMelee, pressStarted;
        private bool pressing, heldLastFrame, leftLastFrame;
        private PlayerMovement movement;
        private Transform bar, barFill;
        private readonly Collider2D[] meleeHits = new Collider2D[12];
        private readonly System.Collections.Generic.HashSet<HuntableAnimal> struck = new System.Collections.Generic.HashSet<HuntableAnimal>();

        public float Damage => damage;
        public float MeleeDamage => meleeDamage;
        public static float HitNow
        {
            get
            {
                if (HeldBroken) return 0;
                var bow = FindAnyObjectByType<HuntingBow>();
                float arrow = bow != null ? bow.damage : 10, blade = bow != null ? bow.swordDamage : 9;
                return Held == HandTool.Bow ? arrow * Upgrade(UpgradeKind.Bow) * Strength() : Held == HandTool.Sword ? blade * Upgrade(UpgradeKind.Sword) * Strength() : 0;
            }
        }
        public bool Ready => Time.time >= nextShot;
        public float CooldownSeconds => cooldown;
        public float Reload01 => Ready ? 1 : Mathf.Clamp01(1 - (nextShot - Time.time) / Mathf.Max(.01f, cooldown));
        public int EarlyReleases { get; private set; }
        public bool MeleeReady => Time.time >= nextMelee;
        [Header("Sword (knife uses the melee values above)")]
        [SerializeField, Min(0)] private float swordDamage = 9;
        [SerializeField, Min(.1f)] private float swordReach = 1.1f;
        [SerializeField, Min(.1f)] private float swordRadius = .9f;
        public static HandTool Held => GameSession.Instance != null ? GameSession.Instance.Inventory.HeldTool : HandTool.None;
        public static bool HoldingBow => Held == HandTool.Bow;
        public static ResourceDefinition HeldWeapon => GameSession.Instance != null ? GameSession.Instance.Inventory.HeldItem?.Resource : null;
        public static bool HeldBroken => GameSession.Instance != null && GameSession.Instance.Wear.IsBroken(HeldWeapon);
        public const string ArrowId = "hunting_arrow";
        public static int Arrows => GameSession.Instance != null ? GameSession.Instance.Inventory.GetQuantity(ArrowId) : 0;
        public static bool HasArrow => UnlimitedArrowsForChecks || Arrows > 0;
        public static bool UnlimitedArrowsForChecks;
        public int NoArrowAttempts { get; private set; }
        private float noArrowShown = -10;
        public int BrokenAttempts { get; private set; }
        public float LastArrowDamage { get; private set; }
        private static float Upgrade(UpgradeKind kind) => GameSession.Instance != null ? GameSession.Instance.Upgrades.DamageMultiplier(kind) : 1f;
        private static float Strength() => GameSession.Instance != null && GameSession.Instance.Level != null ? GameSession.Instance.Level.DamageMultiplier : 1f;
        public static bool HoldingBlade => Held == HandTool.Sword;
        public bool Charging => pressing && HoldingBow && !HeldBroken && HasArrow && Time.time - pressStarted >= tapSeconds;
        public float Charge01 => Charging ? Mathf.Clamp01((Time.time - pressStarted) / chargeSeconds) : 0;
        public float RangeFor(float charge) => Mathf.Lerp(minRange, maxRange, Mathf.Clamp01(charge));
        public float LastRange { get; private set; }
        public int MeleeSwings { get; private set; }
        public Vector2 LastMeleeDirection { get; private set; } = Vector2.down;
        public int Shots { get; private set; }
        public Vector2 LastShotDirection { get; private set; } = Vector2.down;
        public int LastMeleeHits { get; private set; }
        public float LastMeleeDamage { get; private set; }

        private void Update()
        {
            var mouse = Mouse.current;
            if (input == null || input.GameplayBlocked || PlayerInputController.ActionsHeld || mouse == null) { StopCharge(); return; }
            bool left = mouse.leftButton.isPressed, leftNow = left && !leftLastFrame;
            leftLastFrame = left;
            if (leftNow && HoldingBlade && !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())) Melee(MoveDirection);
            var button = mouse.rightButton;
            bool held = button.isPressed, pressedNow = held && !heldLastFrame;
            heldLastFrame = held;
            if (!pressing && pressedNow && !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                pressing = true; pressStarted = Mathf.Max(Time.time, nextShot);
                if (HoldingBow && !HeldBroken && !HasArrow) { NoArrowAttempts++; SayNoArrows(); }
            }
            if (pressing && !button.isPressed)
            {
                bool tap = !Charging && Time.time - pressStarted < tapSeconds;
                float charge = Charge01;
                if (HoldingBow && Time.time < pressStarted)
                {
                    EarlyReleases++;
                    MineDemo.VFX.ActionFeedback.Pop("Cung chưa sẵn sàng", (Vector2)transform.position + barOffset + new Vector2(0, .3f), new Color(.85f, .85f, .9f), .6f);
                }
                StopCharge();
                var cam = aimCamera != null ? aimCamera : Camera.main;
                if (cam != null)
                {
                    var aim = (Vector2)cam.ScreenToWorldPoint(mouse.position.ReadValue()) - Muzzle;
                    if (HoldingBow && !tap) Fire(aim, charge);
                }
            }
            SlowWhileDrawing();
            ShowBar();
        }

        private void StopCharge() { pressing = false; SlowWhileDrawing(); ShowBar(); }

        private void SlowWhileDrawing()
        {
            if (movement == null) movement = GetComponent<PlayerMovement>();
            if (movement != null) movement.SetSpeedFactor(this, Charging ? drawSpeed : 1);
        }

        private Vector2 MoveDirection
        {
            get
            {
                if (movement == null) movement = GetComponent<PlayerMovement>();
                if (movement == null) return Vector2.right;
                var moving = movement.MovementInput;
                return moving.sqrMagnitude > .01f ? moving.normalized : movement.FacingDirection;
            }
        }

        public bool Melee(Vector2 direction)
        {
            if (!isActiveAndEnabled || !MeleeReady || !HoldingBlade || (input != null && input.GameplayBlocked) || PlayerInputController.ActionsHeld) return false;
            if (HeldBroken) { BrokenAttempts++; return false; }
            if (!PlayerStamina.TrySpend(PlayerStamina.Action.Swing)) return false;
            GameSession.Instance.Wear.Use(HeldWeapon);
            nextMelee = Time.time + meleeCooldown;
            MeleeSwings++;
            bool wasRooted = Swinging;
            rootedUntil = Time.time + meleeRootSeconds;
            if (!wasRooted && meleeRootSeconds > 0) StartCoroutine(Root());
            bool sword = Held == HandTool.Sword;
            float dmg = (sword ? swordDamage * Upgrade(UpgradeKind.Sword) : meleeDamage) * Strength(), reach = sword ? swordReach : meleeReach, radius = sword ? swordRadius : meleeRadius;
            LastMeleeDamage = dmg;
            var dir = direction.sqrMagnitude > .0001f ? direction.normalized : Vector2.right;
            LastMeleeDirection = dir;
            var center = Muzzle + dir * reach - new Vector2(0, .25f);
            int n = Physics2D.OverlapCircle(center, radius, new ContactFilter2D { useTriggers = true }, meleeHits);
            int hits = 0;
            struck.Clear();
            for (int i = 0; i < n; i++)
            {
                var animal = meleeHits[i].GetComponentInParent<HuntableAnimal>();
                if (animal != null && !animal.IsDead && struck.Add(animal) && animal.ReceiveHit(dmg, dir)) hits++;
            }
            LastMeleeHits = hits;
            if (HuntingVfx.Instance != null) HuntingVfx.Slash(sword, center + new Vector2(0, .25f), dir, transform.position);
            else ShowSwing(center, dir);
            return true;
        }

        private void ShowSwing(Vector2 at, Vector2 dir)
        {
            if (barSprite == null) return;
            var swing = new GameObject("Melee Swing").AddComponent<SpriteRenderer>();
            swing.sprite = barSprite; swing.color = new Color(1, .97f, .85f, .75f); swing.sortingOrder = 30005;
            if (arrowMaterial != null) swing.sharedMaterial = arrowMaterial;
            swing.transform.position = at - Vector2.Perpendicular(dir) * .45f;
            swing.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90);
            swing.transform.localScale = new Vector3(.9f, .08f, 1);
            Destroy(swing.gameObject, .12f);
        }

        private Vector2 Muzzle => (Vector2)transform.position + muzzleOffset;
        private Vector2 BowHand(Vector2 direction) => (Vector2)transform.position + new Vector2(0, .85f) + direction.normalized * .4f;

        public bool Fire(Vector2 direction, float charge = 1)
        {
            if (!isActiveAndEnabled || !Ready || !HoldingBow || direction.sqrMagnitude < .0001f || (input != null && input.GameplayBlocked) || PlayerInputController.ActionsHeld) return false;
            if (HeldBroken) { BrokenAttempts++; return false; }
            if (!HasArrow) { NoArrowAttempts++; SayNoArrows(); return false; }
            if (!PlayerStamina.TrySpend(PlayerStamina.Action.Shoot)) return false;
            GameSession.Instance.Wear.Use(HeldWeapon);
            TakeArrow();
            nextShot = Time.time + cooldown;
            charge = Mathf.Clamp01(charge);
            LastRange = RangeFor(charge);
            Shots++; LastShotDirection = direction.normalized;
            var arrowPrefab = HuntingVfx.Instance != null ? HuntingVfx.Instance.arrow : null;
            var arrow = arrowPrefab != null ? Instantiate(arrowPrefab) : new GameObject("Arrow");
            arrow.name = "Arrow"; arrow.transform.position = Muzzle + direction.normalized * .4f;
            if (arrowPrefab == null) { var sr = arrow.AddComponent<SpriteRenderer>(); sr.sprite = arrowSprite; if (arrowMaterial != null) sr.sharedMaterial = arrowMaterial; }
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            HuntingVfx.Play(v => v.bowRelease, BowHand(direction), HuntingVfx.OrderAt(transform.position, 8), angle);
            LastArrowDamage = damage * Upgrade(UpgradeKind.Bow) * Strength();
            arrow.AddComponent<HuntingArrow>().Launch(direction.normalized, Mathf.Lerp(minArrowSpeed, maxArrowSpeed, charge), LastRange, LastArrowDamage, transform);
            return true;
        }

        private void TakeArrow()
        {
            if (UnlimitedArrowsForChecks && Arrows == 0) return;
            var game = GameSession.Instance; var arrow = game.Configuration.FindResource(ArrowId);
            if (arrow == null || !game.Inventory.TryRemove(arrow, 1)) return;
            int left = Arrows;
            if (left == 0) MineDemo.VFX.ActionFeedback.Pop("Mũi tên cuối cùng!", (Vector2)transform.position + barOffset + new Vector2(0, .3f), new Color(1, .55f, .4f), 1.2f);
            else if (left <= 3) MineDemo.VFX.ActionFeedback.Pop($"Còn {left} mũi tên", (Vector2)transform.position + barOffset + new Vector2(0, .3f), new Color(1, .82f, .45f), .9f);
        }

        private void SayNoArrows()
        {
            if (Time.time - noArrowShown < 1.5f) return;
            noArrowShown = Time.time;
            MineDemo.VFX.ActionFeedback.Pop("Hết tên! Mua tên ở thợ rèn (10 vàng)", (Vector2)transform.position + barOffset + new Vector2(0, .3f), new Color(1, .45f, .38f), 1.6f);
            MineDemo.Audio.GameAudio.Play("Player/Unequip", transform.position, -1, .7f);
        }

        private bool chargeReadyShown;
        private void ShowBar()
        {
            if (barSprite == null) return;
            if (bar == null)
            {
                bar = new GameObject("Bow Draw Bar").transform; bar.SetParent(transform, false);
                Part("Frame", new Color(.16f, .11f, .08f), -barWidth / 2 - .05f, barWidth + .1f, .18f, 30010);
                Part("Track", new Color(.32f, .24f, .17f), -barWidth / 2, barWidth, .09f, 30011);
                barFill = Part("Fill", new Color(.98f, .78f, .3f), -barWidth / 2, 0, .09f, 30012);
            }
            bool resting = !Charging && !Ready && HoldingBow && !HeldBroken;
            bar.gameObject.SetActive(Charging || resting);
            if (resting)
            {
                bar.localPosition = barOffset; chargeReadyShown = false;
                barFill.localScale = new Vector3(barWidth * Reload01, barFill.localScale.y, 1);
                barFill.GetComponent<SpriteRenderer>().color = new Color(.62f, .66f, .72f);
                return;
            }
            if (!Charging) {chargeReadyShown=false;return;}
            bar.localPosition = barOffset;
            barFill.localScale = new Vector3(barWidth * Charge01, barFill.localScale.y, 1);
            barFill.GetComponent<SpriteRenderer>().color=Charge01>=.99f?new Color(.55f,1,.6f):new Color(.98f,.78f,.3f);
            if(Charge01>=.99f&&!chargeReadyShown)
            {chargeReadyShown=true;MineDemo.VFX.ActionFeedback.Pop("Đủ tầm",bar.position+Vector3.up*.25f,new Color(.55f,1,.6f),.5f);}
        }

        private Transform Part(string name, Color color, float x, float width, float height, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(bar, false); sr.transform.localPosition = new Vector3(x, 0, 0); sr.transform.localScale = new Vector3(width, height, 1);
            sr.sprite = barSprite; sr.color = color; sr.sortingOrder = order;
            if (arrowMaterial != null) sr.sharedMaterial = arrowMaterial;
            return sr.transform;
        }
    }
}
