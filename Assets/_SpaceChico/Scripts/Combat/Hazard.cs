using UnityEngine;

namespace SpaceChico
{
    [RequireComponent(typeof(Collider2D))]
    public class Hazard : MonoBehaviour
    {
        public int damage = 1;
        public float tickRate = 0.8f;
        public bool instantRespawn = false;

        private float nextDamageTime;

        private void Awake()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && (sr.sprite == null || sr.sprite.name == "")) sr.enabled = false;
        }

        private void Reset()
        {
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
            gameObject.layer = LayerMask.NameToLayer(Layers.Hazard);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            var player = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                var col = GetComponent<Collider2D>();
                float hazardTop = col != null ? col.bounds.max.y : transform.position.y;

                if (player.IsGrounded && player.transform.position.y >= -1.2f) return;
                if (other.bounds.min.y >= hazardTop - 0.1f) return;

                if (Time.time < nextDamageTime) return;
                nextDamageTime = Time.time + tickRate;

                player.HandleHazardOrAbyssFall("Chico caiu no ácido!");
                return;
            }

            if (Time.time < nextDamageTime) return;
            var damageable = other.GetComponent<IDamageable>();
            if (damageable != null && (other.CompareTag(Layers.TagPlayer) || other.gameObject.layer == LayerMask.NameToLayer(Layers.Player)))
            {
                nextDamageTime = Time.time + tickRate;
                Vector2 dir = (other.transform.position - transform.position).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
                damageable.TakeDamage(damage, dir, gameObject);
            }
        }
    }
}
