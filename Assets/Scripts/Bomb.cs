using System;
using System.Collections;
using UnityEngine;

public class Bomb : MonoBehaviour
{
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;

    [Range(0.5f, 10f)]
    [SerializeField] private float fuseTime = 4f;

    [Range(0.5f, 10f)]
    [SerializeField] private float explosionRadius = 3f;

    [Range(1f, 30f)]
    [SerializeField] private float explosionForce = 12f;

    [SerializeField] private Color flashColor = Color.white;

    [Range(0.05f, 1f)]
    [SerializeField] private float slowFlashInterval = 0.4f;

    [Range(0.05f, 1f)]
    [SerializeField] private float fastFlashInterval = 0.15f;

    [Range(0.01f, 0.5f)]
    [SerializeField] private float imminentFlashInterval = 0.05f;

    [SerializeField] private AudioClip fuseBeep;
    [SerializeField] private AudioClip explosionSound;

    private Color originalColor;
    private bool hasExploded;

    public event Action<Bomb> Exploded;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    private void Start()
    {
        StartCoroutine(FlashFuse());
        Invoke(nameof(Detonate), fuseTime);
    }

    // THROWING
    public void Launch(Vector2 impulse, float spinDegreesPerSecond)
    {
        if (rb == null || hasExploded) return;

        rb.AddForce(impulse, ForceMode2D.Impulse);
        rb.angularVelocity = spinDegreesPerSecond;
    }

    // FUSE FLASHING
    private IEnumerator FlashFuse()
    {
        float elapsedTime = 0f;

        while (elapsedTime < fuseTime && !hasExploded)
        {
            float progress = elapsedTime / fuseTime;

            float flashInterval = slowFlashInterval;

            if (progress >= 0.9f)
            {
                flashInterval = imminentFlashInterval;
            }
            else if (progress >= 0.5f)
            {
                flashInterval = fastFlashInterval;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = flashColor;
            }

            if (audioSource != null && fuseBeep != null)
            {
                audioSource.PlayOneShot(fuseBeep);
            }

            yield return new WaitForSeconds(flashInterval);

            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }

            yield return new WaitForSeconds(flashInterval);

            elapsedTime += flashInterval * 2f;
        }
    }

    // MANUAL OR AUTOMATIC DETONATION
    public void Detonate()
    {
        if (hasExploded) return;

        hasExploded = true;

        CancelInvoke(nameof(Detonate));
        StopAllCoroutines();

        Explode();
    }

    // EXPLOSION
    private void Explode()
    {
        Exploded?.Invoke(this);

        if (explosionSound != null)
        {
            AudioSource.PlayClipAtPoint(
                explosionSound,
                transform.position
            );
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            explosionRadius
        );

        foreach (Collider2D hit in hits)
        {
            Destructible destructible = hit.GetComponent<Destructible>();

            if (destructible != null)
            {
                destructible.DestroyObject();
            }

            Rigidbody2D targetRb = hit.attachedRigidbody;

            if (targetRb == null) continue;
            if (targetRb.bodyType != RigidbodyType2D.Dynamic) continue;

            Vector2 direction =
                targetRb.worldCenterOfMass - (Vector2)transform.position;

            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector2.up;
            }

            Vector2 impulse = direction.normalized * explosionForce;

            PlayerController player =
                targetRb.GetComponent<PlayerController>();

            if (player != null)
            {
                player.ReceiveExplosion(transform.position, impulse);
            }
            else
            {
                targetRb.AddForce(impulse, ForceMode2D.Impulse);
            }
        }

        Destroy(gameObject);
    }

    // GIZMOS
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            explosionRadius
        );
    }
}