using UnityEngine;

namespace SpaceChico
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class ShipPart : MonoBehaviour
    {
        public Color glowColor = new Color(0.2f, 0.9f, 1f, 1f);
        public GameObject visualObject;

        private bool collected;
        private Vector3 basePos;

        private void Start()
        {
            basePos = transform.position;
        }

        private void Update()
        {
            if (collected) return;
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 2.8f) * 0.18f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;

            var player = other.GetComponent<PlayerController>();
            if (player == null) player = other.GetComponentInParent<PlayerController>();

            if (player != null)
            {
                collected = true;
                var col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;
                player.TriggerCelebrate();

                if (visualObject != null) visualObject.SetActive(false);
                var sr = GetComponent<SpriteRenderer>();
                if (sr != null) sr.enabled = false;

                AudioManager.Play(Sfx.ShipPart);
                VFX.Burst(transform.position, glowColor, 22, 4.5f, 0.3f, 0.6f);
                VFX.PopText(player.transform.position + Vector3.up * 2.1f, "PROPULSOR RECUPERADO!", new Color(1f, 0.9f, 0.2f), 1.15f);

                ProgressData.BonusMaxLife += 1;
                player.Stats.IncreaseMaxLife(1);
                GameManager.Instance.CompleteLevel();

                Destroy(gameObject, 0.2f);
            }
        }
    }
}
