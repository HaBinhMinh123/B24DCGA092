using MineDemo.Interaction;
using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.World;
using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class HuntableAnimal : MonoBehaviour, IInteractable
    {
        public enum State { Idle, Graze, Wander, Alert, Flee, Hurt, Dead, Charge, Recover, Cast }

        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private SpriteRenderer shadow;
        [SerializeField] private Collider2D body;
        [SerializeField] private string displayName = "Thỏ";
        [SerializeField] private ResourceDefinition meat;
        [SerializeField] private ButcherTiming butcher;
        [Header("Design doc: rabbit HP 15, speed 2.5")]
        [SerializeField, Min(1)] private float maxHealth = 15;
        [SerializeField, Min(.1f)] private float walkSpeed = .9f;
        [SerializeField, Min(.1f)] private float fleeSpeed = 2.5f;
        [SerializeField, Min(.1f)] private float detectRadius = 3.2f;
        [SerializeField, Min(.1f)] private float calmRadius = 7.5f;
        [SerializeField, Min(.1f)] private float wanderRadius = 3.5f;
        [SerializeField, Min(.05f)] private float bodyRadius = .22f;
        [Header("Butchering: base cutting time in seconds (knife level shortens it)")]
        [SerializeField, Min(.1f)] private float butcherSeconds = 5;
        [Tooltip("Meat for a Normal, Good and Perfect cut.")]
        [SerializeField] private int[] meatPerGrade = { 1, 2, 3 };
        [Header("Aggressive (wild boar): telegraph, charge, recover")]
        [SerializeField] private bool aggressive;
        [SerializeField, Min(.1f)] private float telegraphSeconds = .7f;
        [SerializeField, Min(.1f)] private float chargeSpeed = 3.5f;
        [SerializeField, Min(.1f)] private float chargeSeconds = 1.1f;
        [SerializeField, Min(.1f)] private float recoverSeconds = 1.4f;
        [SerializeField, Min(0)] private float chargeDamage = 12;
        [SerializeField, Min(.1f)] private float chargeReach = .8f;
        [SerializeField, Range(0, 1)] private float fleeBelowHealth = .25f;
        [Header("Animator state actions (<Action>_<Left|Right>); empty Hurt/Die = no clip")]
        [SerializeField] private string walkAction = "Walk";
        [SerializeField] private string hurtAction = "Hurt";
        [SerializeField] private string dieAction = "Die";
        [SerializeField] private string grazeAction = "Eat";
        [Tooltip("Alert pose and the fleeing / charging run (birds: Idle and Fly).")]
        [SerializeField] private string alertAction = "Alert", runAction = "Run";
        [Tooltip("Played when a charge connects (wolf / skeleton warrior: Attack); empty = keep running.")]
        [SerializeField] private string attackAction = "";
        [Header("Loot besides meat; hostile monsters can pay coins and leave no carcass")]
        [SerializeField] private ResourceDefinition pelt;
        [SerializeField, Min(0)] private int peltCount = 1;
        [SerializeField, Min(0)] private int coinReward;
        [SerializeField] private bool butcherable = true;
        [SerializeField, Min(.5f)] private float corpseSeconds = 4;
        [Header("Ranged (bone mage): Alert, Cast, Shoot a bolt at the Player, recover")]
        [SerializeField] private bool ranged;
        [SerializeField] private GameObject boltVisual;
        [SerializeField, Min(.1f)] private float castSeconds = .75f;
        [SerializeField, Min(.5f)] private float boltSpeed = 6;
        [SerializeField, Min(0)] private float boltDamage = 10;
        [SerializeField, Min(1)] private float attackRange = 7;
        [SerializeField] private Vector2 castOffset = new Vector2(.6f, .8f);
        [SerializeField] private MineDemo.VFX.DamageHitFlash hitFlash;

        private Vector2 home, wanderTarget, chargeDirection;
        private float stateTimer, fleeTimer;
        private bool facingRight = true, chargeHit;
        private string playing;
        private Transform player;
        private readonly Collider2D[] blockers = new Collider2D[6];

        public State Current { get; private set; } = State.Idle;
        public float Health { get; private set; }
        public bool IsDead => Current == State.Dead;
        public bool Butchered { get; private set; }
        public string DisplayName => displayName;
        public ResourceDefinition Meat => meat;
        public float ButcherSeconds => butcherSeconds;
        public bool Aggressive => aggressive;
        public float MaxHealth => maxHealth;
        public float DetectRadius => detectRadius;
        public float EffectiveDetectRadius => detectRadius * HuntCrouch.Alertness;
        public float ChargeDamage => chargeDamage;
        public float LastHitDamage { get; private set; }
        public int PlayerHits { get; private set; }
        private bool CanCharge => aggressive && !ranged && Health > maxHealth * fleeBelowHealth;
        private bool CanShoot(float playerDistance) => ranged && Health > maxHealth * fleeBelowHealth && playerDistance <= attackRange;
        private string lastAttack;
        private CreatureBalance balance;
        private bool returningHome;
        private float localHitPauseUntil;
        public bool IsBear => balance != null && balance.id == "BrownBear";
        public int KillXp => balance != null ? balance.xp : CharacterLevel.XpForKill(maxHealth);
        public int CutXp => balance != null ? balance.cutXp : CharacterLevel.XpButcher;
        public bool BearRequirementsMet
        {
            get
            {
                if (!IsBear) return true;
                var game = GameSession.Instance;
                if (game == null) return false;
                bool owns = true, broken = false;
                for (int i = 0; i < 3; i++)
                {
                    var weapon = game.Inventory.GetWeaponSlot(i)?.Resource;
                    owns &= weapon != null && weapon.Tool == CarriedInventory.WeaponSlotTools[i];
                    broken |= weapon != null && game.Wear.IsBroken(weapon);
                }
                return EarlyGameRules.CanHuntBear(game.Level.Level, game.Upgrades.GetLevel(UpgradeKind.Bow),
                    game.Upgrades.GetLevel(UpgradeKind.Sword), game.Upgrades.GetLevel(UpgradeKind.Knife), owns, broken);
            }
        }
        public int RecommendedTier => balance != null ? balance.tier : 0;
        public static int HeldWeaponTier
        {
            get
            {
                var game = GameSession.Instance; if (game == null) return 1;
                var kind = game.Inventory.HeldTool switch { HandTool.Bow => UpgradeKind.Bow, HandTool.Sword => UpgradeKind.Sword, HandTool.Knife => UpgradeKind.Knife, _ => (UpgradeKind?)null };
                return kind.HasValue ? game.Upgrades.GetLevel(kind.Value) : 1;
            }
        }
        public float GearDamageFactor => EarlyGameRules.TierDamageFactor(HeldWeaponTier, RecommendedTier);
        static readonly string[] Roman = { "", "I", "II", "III", "IV", "V" };
        public string CombatRequirementHint => GearDamageFactor < 1
            ? $"Vũ khí cấp {Roman[Mathf.Clamp(HeldWeaponTier, 0, 5)]}: chỉ {GearDamageFactor * 100:0}% sát thương · nên cấp {Roman[Mathf.Clamp(RecommendedTier, 0, 5)]}" : "";
        public bool Ranged => ranged;
        public bool Butcherable => butcherable;
        public ResourceDefinition Pelt => pelt;
        public int CoinReward => coinReward;
        public int BoltsFired { get; private set; }
        public int MeatFor(CutTiming.Grade grade)
        {
            int index = grade == CutTiming.Grade.Perfect ? 2 : grade == CutTiming.Grade.Good ? 1 : 0;
            return meatPerGrade != null && meatPerGrade.Length > index ? Mathf.Max(1, meatPerGrade[index]) : index + 1;
        }
        public static bool KnifeInHand => HuntingBow.Held == HandTool.Knife;
        public string InteractionPrompt => !IsDead || Butchered || !butcherable ? null
            : !KnifeInHand ? "Cầm dao (phím 2 hoặc Q/E) để xẻ thịt " + displayName.ToLowerInvariant()
            : HuntingBow.HeldBroken ? "Dao đã hỏng · sửa ở thợ rèn để xẻ thịt" : "[F] Xẻ thịt " + displayName.ToLowerInvariant();

        public string SpawnKey { get; private set; }
        private void Awake() => SpawnKey = HuntRespawn.Key(name, transform.position);

        private void Start()
        {
            balance = EarlyGameBalance.Creature(name);
            if (balance != null)
            {
                maxHealth = balance.hp; chargeDamage = boltDamage = balance.damage;
                walkSpeed = balance.walk; fleeSpeed = balance.run; detectRadius = balance.detect;
                telegraphSeconds = balance.warning; recoverSeconds = balance.recover;
                meatPerGrade = balance.yield;
                if (!butcherable) coinReward = 0;
            }
            home = transform.position;
            Health = maxHealth;
            if(hitFlash==null&&visual!=null && !visual.TryGetComponent(out hitFlash))hitFlash=visual.gameObject.AddComponent<MineDemo.VFX.DamageHitFlash>();
            if (butcher == null) butcher = FindAnyObjectByType<ButcherTiming>();
            var movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null) player = movement.transform;
            Enter(Random.value < .5f ? State.Idle : State.Graze);
        }

        private void Update()
        {
            Sort();
            if (IsDead) return;
            if (BoarDodgeLesson.Freezes(this)) return;
            if(Time.unscaledTime<localHitPauseUntil)return;
            stateTimer -= Time.deltaTime;
            float playerDistance = player != null ? Vector2.Distance(player.position, transform.position) : float.MaxValue;
            if (IsBear && (returningHome || Vector2.Distance(transform.position, home) > 12))
            {
                if(!returningHome)Enter(State.Idle);
                returningHome = true;
                Step(home - (Vector2)transform.position, walkSpeed * 2);
                if (Vector2.Distance(transform.position, home) < .5f) { returningHome = false; Health = maxHealth; Enter(State.Idle); }
                return;
            }
            if ((Current == State.Idle || Current == State.Graze || Current == State.Wander) && playerDistance < EffectiveDetectRadius) Enter(State.Alert);
            switch (Current)
            {
                case State.Idle:
                case State.Graze:
                    if (stateTimer <= 0) Enter(Random.value < .55f ? State.Wander : Random.value < .5f ? State.Idle : State.Graze);
                    break;
                case State.Wander:
                    if (!Step(wanderTarget - (Vector2)transform.position, walkSpeed) || stateTimer <= 0 ||
                        Vector2.Distance(transform.position, wanderTarget) < .1f) Enter(State.Idle);
                    break;
                case State.Alert:
                    if (stateTimer <= 0) Enter(CanShoot(playerDistance) ? State.Cast : CanCharge ? State.Charge : State.Flee);
                    break;
                case State.Hurt:
                    if (stateTimer <= 0) Enter(CanCharge || CanShoot(playerDistance) ? State.Alert : State.Flee);
                    break;
                case State.Charge:
                    if (BoarDodgeLesson.Hold(this, player, chargeDirection, chargeSpeed, chargeReach)) { stateTimer += Time.deltaTime; Play(alertAction); break; }
                    if (!chargeHit && playerDistance < chargeReach)
                    {
                        if (BoarDodgeLesson.Shielded(this)) { chargeHit = true; Enter(State.Recover); break; }
                        HitPlayer(); lastAttack = string.IsNullOrEmpty(attackAction) ? null : attackAction; Enter(State.Recover); break;
                    }
                    if (!Step(chargeDirection, chargeSpeed) || stateTimer <= 0) { BoarDodgeLesson.ChargeOver(this); Enter(State.Recover); }
                    break;
                case State.Recover:
                    if (stateTimer <= 0) Enter(playerDistance < EffectiveDetectRadius * 1.3f || CanShoot(playerDistance) ? (CanCharge || CanShoot(playerDistance) ? State.Alert : State.Flee) : State.Idle);
                    break;
                case State.Cast:
                    if (player != null) Face(player.position.x - transform.position.x);
                    if (stateTimer <= 0) { Shoot(); Enter(State.Recover); }
                    break;
                case State.Flee:
                    fleeTimer -= Time.deltaTime;
                    Vector2 away = player != null ? (Vector2)(transform.position - player.position) : Vector2.right;
                    if (!Step(away, fleeSpeed)) Step(Vector2.Perpendicular(away) * (facingRight ? 1 : -1), fleeSpeed);
                    if (playerDistance > calmRadius && fleeTimer <= 0) { home = transform.position; Enter(State.Idle); }
                    break;
            }
        }

        private void Enter(State next)
        {
            Current = next;
            switch (next)
            {
                case State.Idle: stateTimer = Random.Range(1.2f, 3f); Play("Idle"); break;
                case State.Graze: stateTimer = Random.Range(1.5f, 3.5f); Play(grazeAction); break;
                case State.Wander:
                    wanderTarget = home + Random.insideUnitCircle * wanderRadius;
                    stateTimer = 4;
                    Face(wanderTarget.x - transform.position.x);
                    Play(walkAction);
                    break;
                case State.Alert:
                    stateTimer = aggressive ? telegraphSeconds : .5f;
                    if (player != null) Face(player.position.x - transform.position.x);
                    Play(alertAction);
                    if(aggressive&&player!=null)MineDemo.VFX.ActionFeedback.Telegraph(transform.position,player.position-transform.position,telegraphSeconds,player,this);
                    break;
                case State.Hurt: stateTimer = .4f; Play(string.IsNullOrEmpty(hurtAction) ? alertAction : hurtAction); break;
                case State.Flee: fleeTimer = 1.5f; Play(runAction); break;
                case State.Dead: BoarDodgeLesson.Gone(this); Die(); break;
                case State.Charge:
                    stateTimer = chargeSeconds; chargeHit = false;
                    chargeDirection = player != null ? ((Vector2)(player.position - transform.position)).normalized : (facingRight ? Vector2.right : Vector2.left);
                    if (chargeDirection.sqrMagnitude < .01f) chargeDirection = facingRight ? Vector2.right : Vector2.left;
                    Face(chargeDirection.x);
                    Play(runAction);
                    break;
                case State.Recover:
                    stateTimer = recoverSeconds; Play(string.IsNullOrEmpty(lastAttack) ? "Idle" : lastAttack); lastAttack = null; break;
                case State.Cast:
                    stateTimer = castSeconds;
                    if (player != null) Face(player.position.x - transform.position.x);
                    Play("Cast");
                    break;
            }
        }

        private bool Step(Vector2 direction, float speed)
        {
            if (direction.sqrMagnitude < .0001f) return false;
            direction.Normalize();
            Vector2 position = transform.position;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                var dir = attempt == 0 ? direction : (Vector2)(Quaternion.Euler(0, 0, attempt == 1 ? 40 : -40) * direction);
                var next = position + dir * speed * Time.deltaTime;
                if (!Free(next)) continue;
                if (Mathf.Abs(dir.x) > .05f) Face(dir.x);
                transform.position = new Vector3(next.x, next.y, transform.position.z);
                Play(speed > walkSpeed + .01f ? runAction : walkAction);
                return true;
            }
            return false;
        }

        private bool Free(Vector2 point)
        {
            if (WalkableSurface2D.FindAt(point) == null) return false;
            var filter = new ContactFilter2D { useTriggers = false };
            int n = Physics2D.OverlapCircle(point, bodyRadius, filter, blockers);
            for (int i = 0; i < n; i++)
                if (blockers[i] != body && !(player != null && blockers[i].transform.IsChildOf(player))) return false;
            return true;
        }

        private void HitPlayer()
        {
            chargeHit = true;
            PlayerHits++;
            var game = GameSession.EnsureInstance(); var character = game.Character;
            LastHitDamage = chargeDamage * (1 - GearStats.DamageReduction(game.Inventory));
            character.SetHealth(character.Health - LastHitDamage);
            if (player != null) HuntingVfx.Play(v => v.animalHit, (Vector2)player.position + Vector2.up * .6f, HuntingVfx.OrderAt(player.position, 4));
        }

        private void Shoot()
        {
            lastAttack = "Shoot";
            if (player == null) return;
            BoltsFired++;
            var from = (Vector2)transform.position + new Vector2(facingRight ? castOffset.x : -castOffset.x, castOffset.y);
            var to = (Vector2)player.position + Vector2.up * .6f;
            HuntingVfx.Play(v => v.magicCast, from, HuntingVfx.OrderAt(transform.position, 2));
            var bolt = new GameObject("Arcane Bolt");
            bolt.transform.position = from;
            bolt.AddComponent<EnemyBolt>().Launch(to - from, boltSpeed, attackRange + 2, boltDamage, player, boltVisual);
        }

        public void StopChargeForLesson() { if (Current == State.Charge) { chargeHit = true; Enter(State.Recover); } }
        public void Relocate(Vector2 at) { transform.position = at; home = wanderTarget = at; }
        private void OnDisable() => BoarDodgeLesson.Gone(this);

        private void Die()
        {
            if (!string.IsNullOrEmpty(dieAction)) { Play(dieAction); return; }
            Play("Idle");
            if (animator != null) animator.speed = 0;
            if (visual != null) visual.transform.localRotation = Quaternion.Euler(0, 0, facingRight ? 90 : -90);
        }

        private void Face(float dx)
        {
            if (Mathf.Abs(dx) < .01f) return;
            bool right = dx > 0;
            if (right == facingRight) return;
            facingRight = right;
            if (playing != null) Play(playing.Substring(0, playing.LastIndexOf('_')));
        }

        private void Play(string action)
        {
            string state = action + (facingRight ? "_Right" : "_Left");
            if (state == playing || animator == null) return;
            playing = state;
            animator.Play(state, 0, 0);
        }

        private void Sort()
        {
            if (visual == null) return;
            visual.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 100f);
            if (shadow != null) shadow.sortingOrder = visual.sortingOrder - 1;
        }

        public bool ReceiveHit(float damage, Vector2 direction, Vector2? point = null)
        {
            if (IsDead || damage <= 0 || float.IsNaN(damage) || float.IsInfinity(damage)) return false;
            if (IsBear && returningHome) { CreatureHealthBar.For(this).Hit(); return false; }
            damage *= GearDamageFactor;
            if (IsBear) damage *= .85f;
            Health = Mathf.Max(0, Health - damage);
            localHitPauseUntil=Time.unscaledTime+(IsBear ? .015f : .045f);
            MineDemo.VFX.ActionFeedback.Pop(Mathf.CeilToInt(damage).ToString(),transform.position+Vector3.up*1.3f,
                Health<=0?new Color(1,.8f,.25f):Color.white,Health<=0 ? .85f : .55f);
            CreatureHealthBar.For(this).Hit();
            if (hitFlash != null) hitFlash.PlayHitFlash();
            Face(-direction.x);
            Vector2 centre = (Vector2)transform.position + new Vector2(0, body is CircleCollider2D c ? c.offset.y + .1f : .4f);
            HuntingVfx.Play(v => v.animalHit, point ?? centre, HuntingVfx.OrderAt(transform.position, 4));
            if (Health <= 0)
            {
                Current = State.Dead;
                Die();
                HuntingVfx.Play(v => butcherable ? v.deathPuff : v.boneBreak, butcherable ? (Vector2)transform.position : centre, HuntingVfx.OrderAt(transform.position, 3), 0,
                    butcherable ? Mathf.Clamp(bodyRadius / .4f, .5f, 1f) : 1f);
                CharacterLevel.Award(KillXp);
                HuntTrip.Killed(this, visual != null ? visual.sprite : null);
                HuntRespawn.Killed(this);
                if (butcherable && coinReward > 0)
                {
                    var game = GameSession.EnsureInstance();
                    if (game.CanCreditCoins(coinReward)) game.CreditCoins(coinReward);
                }
                if (!butcherable) { DropMonsterLoot(); Destroy(gameObject, corpseSeconds); return true; }
                int layer = LayerMask.NameToLayer("Interactable");
                if (layer >= 0) gameObject.layer = layer;
                return true;
            }
            if (!IsBear) Enter(State.Hurt);
            else if (Current == State.Idle || Current == State.Graze || Current == State.Wander) Enter(State.Alert);
            return true;
        }

        private void DropMonsterLoot()
        {
            var game = GameSession.EnsureInstance();
            bool mage = balance != null ? balance.id == "BoneMage" : ranged;
            void Drop(string id, int count)
            {
                var item = game.Configuration.FindResource(id);
                if (item == null) { Debug.LogError("Missing monster loot item: " + id, this); return; }
                var drop = new GameObject(item.DisplayName);
                drop.transform.position = transform.position + (Vector3)(Random.insideUnitCircle * .35f);
                float size = item.Sprite != null ? Mathf.Max(.01f, Mathf.Max(item.Sprite.bounds.size.x, item.Sprite.bounds.size.y)) : 1;
                drop.transform.localScale = Vector3.one * (.45f / size);
                drop.AddComponent<ResourcePickup>().Initialize(item, count);
            }
            Drop(mage ? "arcane_dust" : "bone_fragment", mage ? 2 : 3);
            if (Random.value < (mage ? .2f : .1f)) Drop("ancient_seal", 1);
        }

        public void OnActionEnd()
        {
            if (aggressive) return;
            if (Current == State.Alert || Current == State.Hurt) Enter(State.Flee);
        }

        public void Interact(GameObject interactor)
        {
            if (!IsDead || Butchered || !butcherable || butcher == null || interactor == null) return;
            var input = interactor.GetComponent<PlayerInputController>();
            if (input == null || input.GameplayBlocked || !KnifeInHand || HuntingBow.HeldBroken) return;
            butcher.Begin(this, input);
        }

        public int CompleteButcher(int amount, out int dropped)
        {
            dropped = 0;
            if (!IsDead || Butchered || (meat == null && pelt == null)) return 0;
            Butchered = true;
            int added = 0;
            if (meat != null) { added = Give(meat, amount, out dropped); }
            if (pelt != null) { int n = meat != null ? peltCount : amount; int got = Give(pelt, n, out int left); if (meat == null) { added = got; dropped = left; } }
            Destroy(gameObject);
            return added;
        }

        private int Give(ResourceDefinition item, int amount, out int dropped)
        {
            int added = GameSession.EnsureInstance().Inventory.Add(item, amount);
            MineDemo.UI.ScreenFeedback.ItemReceived(item, added);
            dropped = amount - added;
            if (dropped > 0)
            {
                var drop = new GameObject(item.DisplayName + " Resource");
                drop.transform.position = transform.position + (Vector3)(Random.insideUnitCircle * .3f);
                drop.transform.localScale = Vector3.one * .45f;
                drop.AddComponent<ResourcePickup>().Initialize(item, dropped);
            }
            return added;
        }
    }
}
