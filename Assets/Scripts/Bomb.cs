using UnityEngine;

public class Bomb : MonoBehaviour
{
    // BOMB SETTINGS

    [Range(0.5f, 10f)]
    [SerializeField] private float fuseTime = 4f;

    [Range(0.5f, 10f)]
    [SerializeField] private float explosionRadius = 3f;

    [Range(1f, 30f)]
    [SerializeField] private float explosionForce = 12f;


    // SETUP

    private void Start()
    {
        Invoke(nameof(Explode), fuseTime);
    }


    // EXPLOSION

    private void Explode()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            explosionRadius
        );

        foreach (Collider2D hit in hits)
        {
            Rigidbody2D targetRb = hit.attachedRigidbody;

            if (targetRb == null)
            {
                continue;
            }

            if (targetRb.bodyType != RigidbodyType2D.Dynamic)
            {
                continue;
            }

            Vector2 direction = (
                targetRb.worldCenterOfMass -
                (Vector2)transform.position
            ).normalized;

            targetRb.AddForce(
                direction * explosionForce,
                ForceMode2D.Impulse
            );
        }

        Destroy(gameObject);
    }
}