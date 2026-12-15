using System.Collections;
using UnityEngine;

public class Bomb : MonoBehaviour
{
    // REFERENCES

    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;


    // BOMB SETTINGS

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


    // SETUP

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();

        originalColor = spriteRenderer.color;
    }

    private void Start()
    {
        StartCoroutine(FlashFuse());

        Invoke(nameof(Explode), fuseTime);
    }


    // FUSE

    private IEnumerator FlashFuse()
    {
        float elapsedTime = 0f;

        while (elapsedTime < fuseTime)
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

            spriteRenderer.color = flashColor;

            audioSource.PlayOneShot(fuseBeep);

            yield return new WaitForSeconds(flashInterval);

            spriteRenderer.color = originalColor;

            yield return new WaitForSeconds(flashInterval);

            elapsedTime += flashInterval * 2f;
        }
    }


    // EXPLOSION

    private void Explode()
    {
        AudioSource.PlayClipAtPoint(
            explosionSound,
            Camera.main.transform.position
        );

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            explosionRadius
        );

        foreach (Collider2D hit in hits)
        {
            // CHECK FOR DESTRUCTIBLE OBJECTS

            Destructible destructible = hit.GetComponent<Destructible>();

            if (destructible != null)
            {
                destructible.DestroyObject();
            }


            // APPLY EXPLOSION FORCE

            Rigidbody2D targetRb = hit.attachedRigidbody;

            if (targetRb == null)
            {
                continue;
            }

            if (targetRb.bodyType != RigidbodyType2D.Dynamic)
            {
                continue;
            }

            // Calculate explosion direction
            Vector2 direction = targetRB.worldCenterOfMass -
                (Vector2)transform.position;

            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector2.up;
            }

            Vector2 impulse = direction.normalized * explosionForce;

            // Check whether this Rigidbody2D belongs to the player
            PlayerController player = targetRB.GetComponent<PlayerController>();

            if (player != null)
            {
                player.ReceiveExplosion(transform.position, impulse);
            }
            else
            {
                // Ordinary physics objects still receive an impulse
                targetRB.AddForce(impulse, ForceMode2D.Impulse);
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