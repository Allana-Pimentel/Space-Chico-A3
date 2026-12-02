using System;
using System.Collections;
using UnityEngine;

namespace SpaceChico
{
    public class BossSwamp : EnemyBase
    {
        public float arenaMinX = 86f, arenaMaxX = 114f;
        public Transform playerTransform;
        public float moveSpeedPhase1 = 3.0f, moveSpeedPhase2 = 4.4f;
        public float leapHorizontalSpeed = 6.0f, leapJumpForce = 12.5f;
        public GameObject spitProjectilePrefab;
        public Transform spitMouthPoint;
        public float spitCooldownPhase1 = 2.2f, spitCooldownPhase2 = 1.5f;
        public Sprite spriteIdle, spriteAttack, spriteHurt, spriteSpit;
        public WeakPoint weakPoint;
        public GameObject shipPartPrefab, arenaBarrier;
        public Transform shipPartSpawnPoint;

        public event Action<int, int> HealthChanged;
        public event Action Phase2Started;
        public event Action BossDefeated;
        public bool IsPhase2 => isPhase2;

        private const int BossMaxHealth = 12;
        private const int BossStompDamage = 4;
        private const float ActivationRange = 16f;

        private bool active, isPhase2, animFrame;
        private float actionTimer = 1.8f, animTimer, spitAnimTimer;
        private float floorY = -1.0f;
        private Vector3 baseScale;

        protected override void Awake()
        {
            maxHealth = BossMaxHealth;
            currentHealth = BossMaxHealth;
            contactDamage = 1;
            base.Awake();
            currentHealth = BossMaxHealth;
            baseScale = transform.localScale;

            if (arenaMinX < 150f)
            {
                arenaMinX = 178f;
                arenaMaxX = 212f;
            }

            if (rb != null)
            {
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.freezeRotation = true;
            }

            if (weakPoint == null) weakPoint = GetComponentInChildren<WeakPoint>();
            if (weakPoint != null) { weakPoint.stompDamage = BossStompDamage; weakPoint.bounceForce = 14.5f; }
        }

        void Start()
        {
            if (playerTransform == null && GameManager.Instance != null && GameManager.Instance.player != null)
                playerTransform = GameManager.Instance.player.transform;
            if (spriteIdle && spriteRenderer) spriteRenderer.sprite = spriteIdle;

            if (arenaBarrier == null)
            {
                var barrier = GameObject.Find("ArenaBarrier");
                if (barrier != null) arenaBarrier = barrier;
            }

            if (arenaBarrier != null)
                arenaMinX = Mathf.Max(arenaMinX, arenaBarrier.transform.position.x + 1.2f);
            if (arenaMinX < 150f)
            {
                arenaMinX = 178f;
                arenaMaxX = 212f;
            }

            var hit = Physics2D.Raycast(transform.position + Vector3.up * 2f, Vector2.down, 12f, Layers.GroundMask);
            if (hit.collider != null) floorY = hit.point.y;
        }

        public void ActivateBoss()
        {
            if (active || isDead) return;
            active = true;
            actionTimer = 1.5f;
            var bar = FindAnyObjectByType<BossHealthBarUI>(FindObjectsInactive.Include);
            if (bar != null) bar.Show();
            HealthChanged?.Invoke(currentHealth, maxHealth);
            AudioManager.Play(Sfx.BossRoar);
        }

        protected override void Update()
        {
            base.Update();
            if (isDead) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayRunning)
            {
                if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }
            if (playerTransform == null && GameManager.Instance?.player != null)
                playerTransform = GameManager.Instance.player.transform;

            if (!active)
            {
                if (playerTransform != null && Mathf.Abs(playerTransform.position.x - transform.position.x) < ActivationRange) ActivateBoss();
                return;
            }
            if (playerTransform == null) return;

            float dx = playerTransform.position.x - transform.position.x;
            float dirX = Mathf.Abs(dx) > 0.4f ? Mathf.Sign(dx) : -1f;
            if (spriteRenderer) spriteRenderer.flipX = dirX < 0f;

            bool grounded = transform.position.y <= floorY + 0.15f && Mathf.Abs(rb.linearVelocity.y) < 0.5f;
            if (grounded || Mathf.Abs(rb.linearVelocity.x) < 0.1f)
                rb.linearVelocity = new Vector2(dirX * (isPhase2 ? moveSpeedPhase2 : moveSpeedPhase1), rb.linearVelocity.y);

            if (spitAnimTimer > 0f)
            {
                spitAnimTimer -= Time.deltaTime;
                if (spriteRenderer && spriteAttack) spriteRenderer.sprite = spriteAttack;
            }
            else if ((animTimer += Time.deltaTime) >= (isPhase2 ? 0.16f : 0.24f))
            {
                animTimer = 0f;
                animFrame = !animFrame;
                if (spriteRenderer && spriteIdle && spriteAttack) spriteRenderer.sprite = animFrame ? spriteAttack : spriteIdle;
            }
            float sq = Mathf.Sin(Time.time * 10f) * 0.08f;
            transform.localScale = new Vector3(baseScale.x * (1f + sq), baseScale.y * (1f - sq), 1f);

            if ((actionTimer -= Time.deltaTime) <= 0f)
            {
                actionTimer = isPhase2 ? spitCooldownPhase2 : spitCooldownPhase1;
                if (grounded && UnityEngine.Random.value > 0.5f)
                {
                    rb.linearVelocity = new Vector2(dirX * leapHorizontalSpeed, leapJumpForce);
                    AudioManager.Play(Sfx.Jump);
                }
                else if (spitProjectilePrefab != null)
                {
                    Spit(dirX, dx);
                }
            }
        }

        void Spit(float dirX, float dx)
        {
            spitAnimTimer = 0.38f;
            if (spriteRenderer && spriteAttack) spriteRenderer.sprite = spriteAttack;

            Vector3 mouth = spitMouthPoint != null
                ? new Vector3(transform.position.x + dirX * Mathf.Abs(spitMouthPoint.localPosition.x) * 1.6f,
                              transform.position.y + spitMouthPoint.localPosition.y + 0.3f, 0f)
                : transform.position + new Vector3(dirX * 1.6f, 1.6f, 0f);

            var go = Instantiate(spitProjectilePrefab, mouth, Quaternion.identity);
            var proj = go.GetComponent<BossSpitProjectile>();
            if (proj != null)
            {
                proj.owner = gameObject;
                float dist = Mathf.Clamp(Mathf.Abs(dx), 2f, 16f);
                float speedX = Mathf.Clamp(dist * 0.9f + 3.5f, 6f, 13f);
                float vy = isPhase2 ? 5.5f : 4.8f;
                proj.Launch(new Vector2(dirX * speedX, vy));
            }
            AudioManager.Play(Sfx.BossSpit);
        }

        protected override void FixedUpdate()
        {
            base.FixedUpdate();
            if (isDead || rb == null) return;

            Vector2 p = rb.position;
            bool changed = false;
            if (p.x < arenaMinX || p.x > arenaMaxX)
            {
                p.x = Mathf.Clamp(p.x, arenaMinX, arenaMaxX);
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                changed = true;
            }
            if (p.y < floorY - 0.05f)
            {
                p.y = floorY;
                if (rb.linearVelocity.y < 0f) rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
                changed = true;
            }
            if (changed) rb.position = p;
        }

        public override void TakeDamage(int damage, Vector2 hitDirection, GameObject damageSource)
        {
            if (isDead || !active) return;
            if (playerTransform != null && Mathf.Abs(playerTransform.position.x - transform.position.x) > 22f) return;

            currentHealth = Mathf.Max(0, currentHealth - damage);
            FlashHit();
            Color dmgCol = damage >= 2 ? new Color(1f, 0.88f, 0.2f) : new Color(0.25f, 0.95f, 1f);
            VFX.PopText(transform.position + Vector3.up * 2.6f, $"-{damage}", dmgCol, damage >= 2 ? 1.2f : 0.95f);
            HealthChanged?.Invoke(currentHealth, maxHealth);

            if (!isPhase2 && currentHealth <= maxHealth / 3 && currentHealth > 0)
            {
                isPhase2 = true;
                originalColor = new Color(1f, 0.75f, 0.6f);
                Phase2Started?.Invoke();
                AudioManager.Play(Sfx.BossRoar);
            }
            if (currentHealth <= 0) Die();
        }

        public override void Die()
        {
            if (isDead) return;
            isDead = true;
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            foreach (var s in FindObjectsByType<BossSpitProjectile>(FindObjectsSortMode.None)) Destroy(s.gameObject);
            StartCoroutine(DefeatSequence());
        }

        IEnumerator DefeatSequence()
        {
            if (spriteHurt && spriteRenderer) spriteRenderer.sprite = spriteHurt;
            transform.localScale = baseScale;
            AudioManager.Play(Sfx.EnemyDie);
            yield return new WaitForSeconds(0.7f);
            BossDefeated?.Invoke();
            if (arenaBarrier) arenaBarrier.SetActive(false);
            if (shipPartPrefab)
            {
                Instantiate(shipPartPrefab, shipPartSpawnPoint ? shipPartSpawnPoint.position : transform.position + Vector3.up * 1.2f, Quaternion.identity);
                AudioManager.Play(Sfx.ShipPart);
            }
            float t = 0f;
            Color c0 = spriteRenderer ? spriteRenderer.color : Color.white;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                if (spriteRenderer) spriteRenderer.color = new Color(c0.r, c0.g, c0.b, Mathf.Lerp(c0.a, 0f, t / 0.6f));
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
