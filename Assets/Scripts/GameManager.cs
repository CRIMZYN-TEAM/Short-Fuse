using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [SerializeField] private PlayerController player;
    [SerializeField] private ScreenManager screenManager;
    [SerializeField] private Transform respawnPoint;

    private ScreenBounds respawnScreen;

    private bool respawning;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        respawnScreen = screenManager.CurrentScreen;
    }

    public void PlayerDied()
    {
        if (respawning || screenManager.IsTransitioning)
        {
            return;
        }

        respawning = true;

        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        yield return null;

        Vector2 position = respawnPoint.position;

        player.Respawn(position);

        screenManager.ResetScreen(respawnScreen, position);

        Debug.Log("Player respawn!");

        respawning = false;
    }
}