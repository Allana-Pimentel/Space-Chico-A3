using UnityEngine;

namespace SpaceChico
{
    public enum PickupType
    {
        Crystal = 0,
        NeonFruit = 2
    }

    [RequireComponent(typeof(Collider2D))]
    public class Pickup : MonoBehaviour
    {
        public PickupType type = PickupType.Crystal;
        public int value = 1;
        public Color burstColor = Color.cyan;

        private bool collected;
        private Vector3 basePos;
        private float bobPhase;

        private void Start()
        {
            basePos = transform.position;
            bobPhase = transform.position.x * 0.8f;
        }

        private void Update()
        {
            if (collected) return;
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 3.2f + bobPhase) * 0.13f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;

            var player = other.GetComponent<PlayerController>();
            if (player == null) player = other.GetComponentInParent<PlayerController>();

            if (player != null)
            {
                collected = true;
                if (type == PickupType.NeonFruit)
                {
                    player.Stats.Heal(value > 0 ? value : 1);
                    AudioManager.Play(Sfx.Pickup);
                    VFX.PopText(transform.position, "+1 VIDA", new Color(0.2f, 1f, 0.4f), 1.0f);
                }
                else
                {
                    player.Stats.AddCrystals(1);
                    AudioManager.Play(Sfx.Crystal);
                    VFX.PopText(transform.position, "+1 TIRO", burstColor, 0.9f);
                }

                VFX.Burst(transform.position, burstColor, 10, 3f, 0.2f, 0.35f);
                Destroy(gameObject);
            }
        }
    }
}
