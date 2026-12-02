using UnityEngine;

namespace SpaceChico
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class BossSpitProjectile : MonoBehaviour
    {
        public float speed = 11f, lifeTime = 4.0f;
        public int damage = 1;
        public Color slimeColor = new Color(0.2f, 1f, 0.3f, 1f);
        [HideInInspector] public GameObject owner;

        private Rigidbody2D rb;
        private float armTimer = 0.12f;
        private bool done;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 1.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            foreach (var c in GetComponents<Collider2D>()) c.isTrigger = true;
            int projLayer = LayerMask.NameToLayer(Layers.Projectile);
            gameObject.layer = projLayer >= 0 ? projLayer : 0;
            Destroy(gameObject, lifeTime);
        }

        public void Launch(Vector2 velocity) => rb.linearVelocity = velocity;

        void Update()
        {
            if (done) return;
            armTimer -= Time.deltaTime;

            Vector2 v = rb.linearVelocity;
            if (v.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg + 180f);

            var hits = Physics2D.OverlapCircleAll(transform.position, 0.38f);
            for (int i = 0; i < hits.Length; i++)
                if (TryHit(hits[i])) return;

            if (transform.position.y < -12f) Destroy(gameObject);
        }

        void OnTriggerEnter2D(Collider2D other) => TryHit(other);

        bool TryHit(Collider2D other)
        {
            if (done || other == null || other.gameObject == gameObject) return false;
            if (owner != null && other.transform.IsChildOf(owner.transform)) return false;
            if (other.CompareTag(Layers.TagEnemy) || other.gameObject.layer == LayerMask.NameToLayer(Layers.Enemy)) return false;
            if (other.GetComponent<WeakPoint>() != null || other.GetComponentInParent<EnemyBase>() != null) return false;
            if (other.GetComponent<Pickup>() != null || other.GetComponent<BossArenaTrigger>() != null) return false;
            if (other.GetComponent<BossSpitProjectile>() != null || other.GetComponent<LaserBolt>() != null) return false;

            var player = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(damage, new Vector2(Mathf.Sign(rb.linearVelocity.x), 0.6f).normalized, gameObject);
                Splash(10, 3.5f);
                return true;
            }

            if (armTimer > 0f) return false;
            if (!other.isTrigger && (other.CompareTag(Layers.TagGround) || other.gameObject.layer == LayerMask.NameToLayer(Layers.Ground)))
            {
                if (other.GetComponent<PlatformEffector2D>() != null && rb.linearVelocity.y > 0f) return false;
                Splash(8, 2.5f);
                return true;
            }
            return false;
        }

        void Splash(int count, float spd)
        {
            done = true;
            VFX.Burst(transform.position, slimeColor, count, spd, 0.18f, 0.32f);
            Destroy(gameObject);
        }
    }
}
