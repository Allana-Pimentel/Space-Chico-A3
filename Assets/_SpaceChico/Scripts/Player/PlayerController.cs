using System.Collections;
using UnityEngine;

namespace SpaceChico
{
    public enum PlayerState { Idle, Run, Jump, Fall, Hurt, Dead, Climbing, Celebrate }

    public class PlayerController : MonoBehaviour, IDamageable
    {
        public float moveSpeed = 7.5f;
        public float jumpForce = 13.8f;
        public float jumpCutMultiplier = 0.5f;
        public float fallGravityMultiplier = 2.2f;

        public Transform groundCheck;
        public Vector2 groundCheckSize = new Vector2(0.55f, 0.12f);
        public LayerMask groundLayer;
        public float climbSpeed = 4.5f;
        public GameObject climbHintObject;

        public SpriteRenderer spriteRenderer;
        public Sprite spriteIdle, spriteRunA, spriteRunB, spriteJump, spriteFall, spriteHurt, spriteClimb, spriteCelebrate;
        public float runAnimSpeed = 0.14f;

        public PlayerState State { get; private set; } = PlayerState.Idle;
        public float Facing { get; private set; } = 1f;
        public bool IsGrounded { get; private set; }
        public Vector2 CurrentVelocity => rb != null ? rb.linearVelocity : Vector2.zero;
        public PlayerStats Stats { get; private set; }

        private Rigidbody2D rb;
        private Collider2D mainCollider;
        private float initialGravity, initialScaleX, initialScaleY, runTimer, hurtTimer;
        private bool runFrame;
        private int jumpsRemaining = 2;
        private Vine activeVine;
        private Collider2D ignoredPlatform;
        private Vector3 lastSafePosition;
        private float safePosTimer;
        private float shootCooldownTimer;
        public float shootCooldown = 0.22f;
        private float lastNoAmmoMsgTime = -10f;
        private float shootHoldTimer = 0f;
        private bool isChargingShoot = false;
        public float ShootChargeProgress => Mathf.Clamp01(shootHoldTimer / 1.15f);
        public bool IsFullyCharged => shootHoldTimer >= 1.15f;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private float recoilTimer;
        private bool checkpointLakeReached;
        private bool checkpointArenaReached;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            mainCollider = GetComponent<Collider2D>();
            Stats = GetComponent<PlayerStats>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            initialGravity = rb.gravityScale > 0 ? rb.gravityScale : 3.2f;
            initialScaleX = Mathf.Abs(transform.localScale.x);
            initialScaleY = transform.localScale.y;
            lastSafePosition = transform.position;
        }

        void Start()
        {
            if (groundLayer.value == 0) groundLayer = Layers.GroundMask;
            if (Stats != null) Stats.InvulnerabilityChanged += OnInvulnerabilityChanged;
            lastSafePosition = transform.position;
        }

        void OnDestroy()
        {
            if (Stats != null) Stats.InvulnerabilityChanged -= OnInvulnerabilityChanged;
        }

        void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayRunning) return;
            if (State == PlayerState.Dead || State == PlayerState.Celebrate) return;
            if (transform.position.y < -5.5f) { HandleHazardOrAbyssFall("Chico caiu no abismo!"); return; }

            if (shootCooldownTimer > 0f) shootCooldownTimer -= Time.deltaTime;
            if (recoilTimer > 0f) recoilTimer -= Time.deltaTime;

            HandleShootingInput();

            CheckGrounded();

            if (IsGrounded) coyoteTimer = 0.12f;
            else if (coyoteTimer > 0f) coyoteTimer -= Time.deltaTime;

            if (GameInput.Pressed(GameAction.Jump)) jumpBufferTimer = 0.12f;
            else if (jumpBufferTimer > 0f) jumpBufferTimer -= Time.deltaTime;

            if (!checkpointLakeReached && transform.position.x >= 113.5f && IsGrounded)
            {
                checkpointLakeReached = true;
                lastSafePosition = transform.position;
                AudioManager.Play(Sfx.PowerUp, 0.85f);
                VFX.Burst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.9f, 0.2f), 16, 4f, 0.22f, 0.45f);
                VFX.PopText(transform.position + Vector3.up * 1.4f, "★ CHECKPOINT! ★", new Color(1f, 0.9f, 0.2f), 1.15f);
            }
            else if (!checkpointArenaReached && transform.position.x >= 174.5f && IsGrounded)
            {
                checkpointArenaReached = true;
                lastSafePosition = transform.position;
                VFX.PopText(transform.position + Vector3.up * 1.4f, "⚠ ARENA DO CHEFE!", new Color(1f, 0.45f, 0.3f), 1.15f);
            }

            if (IsGrounded && State != PlayerState.Hurt && State != PlayerState.Dead && transform.position.y >= -1.2f)
            {
                if ((safePosTimer += Time.deltaTime) >= 0.2f)
                {
                    safePosTimer = 0f;
                    Vector2 checkL = (Vector2)transform.position + new Vector2(-0.38f, -0.12f);
                    Vector2 checkR = (Vector2)transform.position + new Vector2(0.38f, -0.12f);
                    if (Physics2D.OverlapPoint(checkL, groundLayer) != null &&
                        Physics2D.OverlapPoint(checkR, groundLayer) != null)
                    {
                        lastSafePosition = transform.position;
                    }
                }
            }

            if (State == PlayerState.Hurt)
            {
                if ((hurtTimer -= Time.deltaTime) <= 0f) State = IsGrounded ? PlayerState.Idle : PlayerState.Fall;
                return;
            }

            if (jumpBufferTimer > 0f)
            {
                if (State == PlayerState.Climbing)
                {
                    jumpBufferTimer = 0f;
                    coyoteTimer = 0f;
                    ExitClimbing();
                    float jumpDir = GameInput.Horizontal;
                    rb.linearVelocity = new Vector2(jumpDir * moveSpeed, jumpForce);
                    State = PlayerState.Jump;
                    AudioManager.Play(Sfx.Jump);
                }
                else if (coyoteTimer > 0f)
                {
                    jumpBufferTimer = 0f;
                    coyoteTimer = 0f;
                    jumpsRemaining = 1;
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                    State = PlayerState.Jump;
                    AudioManager.Play(Sfx.Jump);
                }
                else if (jumpsRemaining > 0 && GameInput.Pressed(GameAction.Jump))
                {
                    jumpBufferTimer = 0f;
                    jumpsRemaining--;
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                    State = PlayerState.Jump;
                    AudioManager.Play(Sfx.Jump);
                    VFX.Burst(transform.position + Vector3.down * 0.35f, new Color(0.2f, 0.95f, 1f), 16, 4.5f, 0.25f, 0.35f);
                    AudioManager.Play(Sfx.PowerUp, 0.8f);
                }
            }
            if (GameInput.Released(GameAction.Jump) && rb.linearVelocity.y > 0f)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);

            if (activeVine != null && State != PlayerState.Climbing && Mathf.Abs(GameInput.Vertical) > 0.1f)
            {
                if (GameInput.Vertical < -0.1f && transform.position.y >= activeVine.topY - 0.2f)
                    transform.position = new Vector3(activeVine.transform.position.x, activeVine.topY - 0.35f, transform.position.z);
                State = PlayerState.Climbing;
            }

            if (State != PlayerState.Climbing)
                State = IsGrounded ? (Mathf.Abs(rb.linearVelocity.x) > 0.2f ? PlayerState.Run : PlayerState.Idle)
                                   : (rb.linearVelocity.y > 0.1f ? PlayerState.Jump : PlayerState.Fall);
            UpdateSprite();

            if (climbHintObject != null)
            {
                bool show = activeVine != null && State != PlayerState.Climbing && State != PlayerState.Dead && State != PlayerState.Hurt;
                if (climbHintObject.activeSelf != show) climbHintObject.SetActive(show);
            }
        }

        void FixedUpdate()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayRunning) return;
            if (State == PlayerState.Dead || State == PlayerState.Celebrate || State == PlayerState.Hurt) return;

            if (State == PlayerState.Climbing) FixedUpdateClimbing();
            else FixedUpdateMovement();
        }

        void CheckGrounded()
        {
            Vector2 pos = groundCheck != null ? (Vector2)groundCheck.position : (Vector2)transform.position + Vector2.down * 0.05f;
            IsGrounded = false;
            foreach (var hit in Physics2D.OverlapBoxAll(pos, groundCheckSize, 0f, groundLayer))
            {
                if (hit != null && hit != ignoredPlatform && rb.linearVelocity.y <= 0.5f && transform.position.y >= hit.bounds.max.y - 0.22f)
                {
                    IsGrounded = true;
                    jumpsRemaining = 2;
                    break;
                }
            }
        }

        void Jump()
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            State = PlayerState.Jump;
            AudioManager.Play(Sfx.Jump);
        }

        public void BounceFromStomp(float force)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
            State = PlayerState.Jump;
            jumpsRemaining = 2;
        }

        void FixedUpdateMovement()
        {
            float h = GameInput.Horizontal;
            if (Mathf.Abs(h) > 0.05f)
            {
                Facing = Mathf.Sign(h);
            }
            float recoilStretchX = recoilTimer > 0f ? 1.07f : 1f;
            float recoilSquashY = recoilTimer > 0f ? 0.94f : 1f;
            transform.localScale = new Vector3(initialScaleX * Facing * recoilStretchX, initialScaleY * recoilSquashY, 1f);

            rb.gravityScale = (rb.linearVelocity.y < 0f) ? initialGravity * fallGravityMultiplier : initialGravity;
            rb.linearVelocity = new Vector2(h * moveSpeed, rb.linearVelocity.y);
        }

        void FixedUpdateClimbing()
        {
            if (activeVine == null) { ExitClimbing(); return; }
            rb.gravityScale = 0f;
            SetPlatformIgnore(activeVine.platformCollider, true);

            float v = GameInput.Vertical;
            float targetX = Mathf.MoveTowards(transform.position.x, activeVine.transform.position.x, Time.fixedDeltaTime * 6f);
            transform.position = new Vector3(targetX, transform.position.y, transform.position.z);
            rb.linearVelocity = new Vector2(0f, v * climbSpeed);

            if (v > 0.1f && transform.position.y >= activeVine.topY - 0.08f)
            {
                transform.position = new Vector3(transform.position.x, activeVine.topY + 0.04f, transform.position.z);
                ExitClimbing();
            }
            else if (v < -0.1f && transform.position.y <= activeVine.bottomY + 0.15f) ExitClimbing();
        }

        void ExitClimbing()
        {
            SetPlatformIgnore(null, false);
            if (spriteRenderer != null) spriteRenderer.flipX = false;
            rb.gravityScale = initialGravity;
            rb.linearVelocity = Vector2.zero;
            jumpsRemaining = 2;
            State = PlayerState.Idle;
        }

        void SetPlatformIgnore(Collider2D col, bool ignore)
        {
            if (mainCollider == null) return;
            if (ignoredPlatform != null) { Physics2D.IgnoreCollision(mainCollider, ignoredPlatform, false); ignoredPlatform = null; }
            if (ignore && col != null) { Physics2D.IgnoreCollision(mainCollider, col, true); ignoredPlatform = col; }
        }

        void UpdateSprite()
        {
            if (spriteRenderer == null) return;
            if (State == PlayerState.Climbing && spriteClimb)
            {
                spriteRenderer.sprite = spriteClimb;
                if (Mathf.Abs(GameInput.Vertical) > 0.1f && (runTimer += Time.deltaTime) >= 0.17f)
                {
                    runTimer = 0f;
                    runFrame = !runFrame;
                }
                spriteRenderer.flipX = runFrame;
                return;
            }

            spriteRenderer.flipX = false;
            if (State == PlayerState.Run)
            {
                if ((runTimer += Time.deltaTime) >= runAnimSpeed) { runTimer = 0f; runFrame = !runFrame; }
                spriteRenderer.sprite = runFrame ? spriteRunB : spriteRunA;
            }
            else if (State == PlayerState.Idle && spriteIdle) spriteRenderer.sprite = spriteIdle;
            else if (State == PlayerState.Jump && spriteJump) spriteRenderer.sprite = spriteJump;
            else if (State == PlayerState.Fall && spriteFall) spriteRenderer.sprite = spriteFall;
            else if (State == PlayerState.Hurt && spriteHurt) spriteRenderer.sprite = spriteHurt;
            else if (State == PlayerState.Celebrate && spriteCelebrate) spriteRenderer.sprite = spriteCelebrate;
        }

        public void TakeDamage(int damage, Vector2 hitDir, GameObject source)
        {
            if (State == PlayerState.Dead || Stats.IsInvulnerable) return;
            Stats.TakeDamage(damage);
            if (Stats.CurrentLife <= 0) return;

            State = PlayerState.Hurt;
            hurtTimer = 0.25f;
            float dirX = Mathf.Abs(hitDir.x) > 0.1f ? Mathf.Sign(hitDir.x) : -Facing;
            rb.gravityScale = initialGravity;
            rb.linearVelocity = new Vector2(dirX * 6.5f, 6.0f);
            AudioManager.Play(Sfx.Hurt);
        }

        void OnInvulnerabilityChanged(bool invuln) { if (invuln) StartCoroutine(FlashInvulnerable()); }

        IEnumerator FlashInvulnerable()
        {
            while (Stats != null && Stats.IsInvulnerable)
            {
                if (spriteRenderer) spriteRenderer.color = new Color(1f, 1f, 1f, 0.35f);
                yield return new WaitForSeconds(0.08f);
                if (spriteRenderer) spriteRenderer.color = Color.white;
                yield return new WaitForSeconds(0.08f);
            }
            if (spriteRenderer) spriteRenderer.color = Color.white;
        }

        public void TriggerCelebrate()
        {
            State = PlayerState.Celebrate;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = false;
                spriteRenderer.color = Color.white;
                if (spriteCelebrate != null) spriteRenderer.sprite = spriteCelebrate;
            }
            transform.localScale = new Vector3(initialScaleX, initialScaleY, 1f);
            StartCoroutine(CelebrateBounceRoutine());
        }

        private IEnumerator CelebrateBounceRoutine()
        {
            Vector3 startPos = transform.position;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }

            for (int hop = 0; hop < 3; hop++)
            {
                AudioManager.Play(Sfx.Jump, 0.75f);
                VFX.Burst(startPos + new Vector3(0f, 1.5f, 0f), new Color(1f, 0.9f, 0.2f), 12, 3.5f, 0.2f, 0.45f);
                VFX.Burst(startPos + new Vector3(0f, 1.5f, 0f), new Color(0.2f, 0.95f, 1f), 10, 3.2f, 0.18f, 0.45f);

                const float hopDur = 0.48f;
                for (float t = 0f; t < hopDur; t += Time.deltaTime)
                {
                    float p = t / hopDur;
                    float yOff = Mathf.Sin(p * Mathf.PI) * 0.85f;
                    float sq = Mathf.Sin(p * Mathf.PI * 2f) * 0.06f;
                    transform.position = startPos + Vector3.up * yOff;
                    transform.localScale = new Vector3(initialScaleX * (1f - sq), initialScaleY * (1f + sq), 1f);
                    if (spriteCelebrate != null && spriteRenderer != null) spriteRenderer.sprite = spriteCelebrate;
                    yield return null;
                }
                transform.position = startPos;
                transform.localScale = new Vector3(initialScaleX, initialScaleY, 1f);
                yield return new WaitForSeconds(0.15f);
            }
        }

        public void HandleHazardOrAbyssFall(string reason)
        {
            if (State == PlayerState.Dead) return;
            if (Stats != null && Stats.IsInvulnerable)
            {
                StartCoroutine(RespawnAtSafePositionRoutine());
                return;
            }

            if (Stats != null)
            {
                Stats.TakeDamage(1);
                if (Stats.CurrentLife <= 0)
                {
                    TriggerDeath(reason);
                    return;
                }
            }

            StartCoroutine(RespawnAtSafePositionRoutine());
        }

        private IEnumerator RespawnAtSafePositionRoutine()
        {
            State = PlayerState.Hurt;
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;

            AudioManager.Play(Sfx.Hurt);
            VFX.Burst(transform.position, new Color(0.9f, 0.2f, 0.3f), 12, 3f, 0.2f, 0.4f);

            yield return new WaitForSeconds(0.15f);

            Vector3 respawnPos = lastSafePosition;
            if (respawnPos.y < -1.5f) respawnPos.y = -0.1f;
            respawnPos.y += 0.25f;

            transform.position = respawnPos;
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = initialGravity;
            jumpsRemaining = 2;
            State = PlayerState.Idle;

            VFX.Burst(transform.position, new Color(0.2f, 0.95f, 1f), 15, 3.5f, 0.25f, 0.4f);
            VFX.PopText(transform.position + Vector3.up * 1.2f, "-1 VIDA", new Color(1f, 0.3f, 0.3f), 1.2f);
        }

        public void TriggerDeath(string reason)
        {
            if (State == PlayerState.Dead) return;
            State = PlayerState.Dead;
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
            if (spriteHurt && spriteRenderer) spriteRenderer.sprite = spriteHurt;
            if (GameManager.Instance != null) GameManager.Instance.TriggerGameOver(reason);
        }

        void HandleShootingInput()
        {
            if (State == PlayerState.Climbing || State == PlayerState.Hurt || State == PlayerState.Dead)
            {
                shootHoldTimer = 0f;
                isChargingShoot = false;
                return;
            }

            if (GameInput.Held(GameAction.Shoot))
            {
                if (Stats != null && Stats.Crystals > 0)
                {
                    shootHoldTimer += Time.deltaTime;
                    isChargingShoot = true;

                    if (shootHoldTimer >= 1.15f && Time.frameCount % 5 == 0)
                    {
                        VFX.Burst(transform.position + new Vector3(Facing * 0.7f, 0.45f, 0f), new Color(0.2f, 1f, 0.8f), 2, 1.2f, 0.08f, 0.15f);
                    }
                }
                else
                {
                    if (GameInput.Pressed(GameAction.Shoot)) ShootRegular();
                    shootHoldTimer = 0f;
                    isChargingShoot = false;
                }
            }
            else if (isChargingShoot)
            {
                if (shootHoldTimer >= 1.15f)
                {
                    ShootSuperPlasma();
                }
                else
                {
                    ShootRegular();
                }
                shootHoldTimer = 0f;
                isChargingShoot = false;
            }
        }

        void ShootRegular()
        {
            if (shootCooldownTimer > 0f) return;

            if (Stats == null || !Stats.TrySpendCrystal(1))
            {
                shootCooldownTimer = 0.45f;
                AudioManager.Play(Sfx.Empty, 0.8f);
                if (Time.time - lastNoAmmoMsgTime > 1.2f)
                {
                    lastNoAmmoMsgTime = Time.time;
                    VFX.PopText(transform.position + Vector3.up * 1.5f, "SEM CRISTAIS!", new Color(1f, 0.35f, 0.35f), 1.0f);
                }
                return;
            }

            shootCooldownTimer = shootCooldown;
            recoilTimer = 0.07f;

            Vector3 spawnPos = transform.position + new Vector3(Facing * 0.85f, 0.50f, 0f);
            LaserBolt.Spawn(spawnPos, Facing, gameObject, false);

            AudioManager.Play(Sfx.Shoot, 0.9f);
            VFX.Burst(spawnPos, new Color(0.2f, 0.95f, 1f), 6, 2.5f, 0.12f, 0.2f);
        }

        void ShootSuperPlasma()
        {
            if (shootCooldownTimer > 0f) return;

            int cost = Mathf.Min(3, Stats != null ? Stats.Crystals : 0);
            if (cost <= 0 || Stats == null || !Stats.TrySpendCrystal(cost))
            {
                ShootRegular();
                return;
            }

            shootCooldownTimer = 0.42f;
            recoilTimer = 0.14f;

            Vector3 spawnPos = transform.position + new Vector3(Facing * 0.95f, 0.50f, 0f);
            LaserBolt.Spawn(spawnPos, Facing, gameObject, true);

            AudioManager.Play(Sfx.PowerActivate, 1.0f);
            CameraFollow.Shake(0.18f, 0.2f);
            VFX.Burst(spawnPos, new Color(0.2f, 1f, 0.8f), 14, 4.5f, 0.18f, 0.35f);
            VFX.PopText(transform.position + Vector3.up * 1.5f, "★ SUPER PLASMA! ★", new Color(0.2f, 1f, 0.85f), 1.1f);
        }

        void Shoot()
        {
            ShootRegular();
        }

        public void RegisterVine(Vine v) => activeVine = v;
        public void UnregisterVine(Vine v) { if (activeVine == v) activeVine = null; }
    }
}
