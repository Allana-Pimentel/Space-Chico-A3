using System.Collections.Generic;
using UnityEngine;

namespace SpaceChico
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class LaserBolt : MonoBehaviour
    {
        public float speed = 16.5f;
        public int damage = 1;
        public float lifeTime = 1.6f;
        public Color boltColor = new Color(0.15f, 0.95f, 1f, 1f);
        public bool isCharged = false;

        private float dirX = 1f;
        private Rigidbody2D rb;
        private BoxCollider2D boxCol;
        private bool hit;
        private static Sprite cachedSprite;
        private static Sprite cachedChargedSprite;
        private readonly HashSet<Collider2D> piercedColliders = new HashSet<Collider2D>();

        private static Sprite GetOrCreateSprite(bool charged)
        {
            if (charged && cachedChargedSprite != null) return cachedChargedSprite;
            if (!charged && cachedSprite != null) return cachedSprite;

            int w = charged ? 96 : 64;
            int h = charged ? 44 : 24;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color core = Color.white;
            Color glow = charged ? new Color(0.15f, 1f, 0.75f, 1f) : new Color(0.15f, 0.92f, 1f, 1f);
            Color outer = charged ? new Color(0.05f, 0.5f, 1f, 0f) : new Color(0.05f, 0.35f, 0.95f, 0f);

            float cx = w * 0.45f;
            float cy = h * 0.5f;
            float rx = w * 0.48f;
            float ry = h * 0.45f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / rx;
                    float dy = (y - cy) / ry;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    if (d <= 0.35f)
                    {
                        tex.SetPixel(x, y, Color.Lerp(core, glow, d / 0.35f));
                    }
                    else if (d <= 1.0f)
                    {
                        float t = (d - 0.35f) / 0.65f;
                        Color c = Color.Lerp(glow, outer, t);
                        c.a = Mathf.Clamp01(1f - t);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            Sprite res = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 80f);
            if (charged) cachedChargedSprite = res;
            else cachedSprite = res;
            return res;
        }

        public static LaserBolt Spawn(Vector3 position, float direction, GameObject owner, bool charged = false)
        {
            var go = new GameObject(charged ? "SuperPlasmaBolt" : "LaserBolt");
            go.transform.position = position;
            int projLayer = LayerMask.NameToLayer(Layers.Projectile);
            if (projLayer >= 0) go.layer = projLayer;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = charged ? new Vector2(1.35f, 0.75f) : new Vector2(0.75f, 0.36f);

            var rb2d = go.AddComponent<Rigidbody2D>();
            rb2d.bodyType = RigidbodyType2D.Kinematic;
            rb2d.gravityScale = 0f;
            rb2d.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateSprite(charged);
            sr.sortingOrder = 40;

            var bolt = go.AddComponent<LaserBolt>();
            bolt.rb = rb2d;
            bolt.boxCol = col;
            bolt.isCharged = charged;
            bolt.damage = charged ? 3 : 1;
            bolt.speed = charged ? 19.0f : 16.5f;
            bolt.boltColor = charged ? new Color(0.2f, 1f, 0.8f, 1f) : new Color(0.15f, 0.95f, 1f, 1f);
            bolt.Launch(direction);
            return bolt;
        }

        public void Launch(float direction)
        {
            dirX = direction < 0f ? -1f : 1f;
            float scaleMul = isCharged ? 1.55f : 1f;
            transform.localScale = new Vector3(dirX * scaleMul, scaleMul, 1f);
            if (rb != null) rb.linearVelocity = new Vector2(dirX * speed, 0f);
            Destroy(gameObject, lifeTime);
        }

        void Update()
        {
            if (hit) return;
            if (rb == null) transform.position += Vector3.right * (dirX * speed * Time.deltaTime);

            Vector2 size = boxCol != null ? boxCol.size : new Vector2(0.75f, 0.36f);
            var hits = Physics2D.OverlapBoxAll(transform.position, size, 0f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (TryHitCollider(hits[i])) return;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryHitCollider(other);
        }

        private bool TryHitCollider(Collider2D other)
        {
            if (hit || other == null || other.gameObject == gameObject) return false;
            if (isCharged && piercedColliders.Contains(other)) return false;

            if (other.CompareTag(Layers.TagPlayer) || other.gameObject.layer == LayerMask.NameToLayer(Layers.Player)) return false;
            if (other.GetComponentInParent<PlayerController>() != null) return false;

            int otherLayer = other.gameObject.layer;
            if (otherLayer == LayerMask.NameToLayer(Layers.Pickup) ||
                otherLayer == LayerMask.NameToLayer(Layers.Hazard) ||
                otherLayer == LayerMask.NameToLayer(Layers.Projectile)) return false;
            if (other.GetComponent<Pickup>() != null || other.GetComponent<Hazard>() != null || other.GetComponent<Vine>() != null) return false;
            if (other.GetComponent<BossArenaTrigger>() != null) return false;

            var spit = other.GetComponent<BossSpitProjectile>();
            if (spit != null)
            {
                if (isCharged)
                {
                    VFX.Burst(spit.transform.position, Color.green, 8, 2.5f, 0.15f, 0.25f);
                    Destroy(spit.gameObject);
                }
                return false;
            }

            var weak = other.GetComponent<WeakPoint>();
            if (weak != null && weak.parentEnemy != null && !weak.parentEnemy.IsDead)
            {
                HitDamageable(weak.parentEnemy, other);
                return !isCharged;
            }

            var damageable = other.GetComponent<IDamageable>() ?? other.GetComponentInParent<IDamageable>();
            if (damageable != null)
            {
                HitDamageable(damageable, other);
                return !isCharged;
            }

            if (!other.isTrigger && (other.CompareTag(Layers.TagGround) || otherLayer == LayerMask.NameToLayer(Layers.Ground)))
            {
                if (other.GetComponent<PlatformEffector2D>() != null) return false;
                if (other.bounds.max.y <= transform.position.y + 0.05f) return false;

                hit = true;
                VFX.Burst(transform.position, isCharged ? new Color(0.2f, 1f, 0.8f) : new Color(0.3f, 0.85f, 1f), isCharged ? 14 : 8, 3.2f, 0.18f, 0.3f);
                Destroy(gameObject);
                return true;
            }

            return false;
        }

        private void HitDamageable(IDamageable damageable, Collider2D hitCol)
        {
            if (isCharged) piercedColliders.Add(hitCol);
            else hit = true;

            damageable.TakeDamage(damage, new Vector2(dirX, 0f), gameObject);
            AudioManager.Play(isCharged ? Sfx.BossSlam : Sfx.EnemyHit, isCharged ? 1.0f : 0.85f);
            VFX.Burst(transform.position, boltColor, isCharged ? 18 : 12, isCharged ? 5f : 4f, 0.2f, 0.38f);

            if (!isCharged) Destroy(gameObject);
        }
    }
}
