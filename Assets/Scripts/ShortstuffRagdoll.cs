using UnityEngine;

public class ShortstuffRagdoll : MonoBehaviour
{
    // REFERENCES
    [SerializeField] private Rigidbody2D torso;
    [SerializeField] private Rigidbody2D[] bodyParts;

    // SETUP
    private void Start()
    {
        Debug.Log("Ragdoll is ready!");
    }
}