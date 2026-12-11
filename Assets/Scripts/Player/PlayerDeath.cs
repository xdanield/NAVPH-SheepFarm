using UnityEngine;

public class PlayerDeath : MonoBehaviour
{
    private Health health;
    private bool gameOver;
    [SerializeField] private AudioSource hitAudioSource;

    void Awake()
    {
        health = GetComponent<Health>();
    }

    void OnEnable()
    {
        health.Died += OnDied;
        health.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        health.Died -= OnDied;
        health.Damaged -= OnDamaged;
    }

    private void OnDamaged(int currentHealth)
    {
        if (hitAudioSource == null) return;
        hitAudioSource.PlayOneShot(hitAudioSource.clip);
    }

    private void OnDied()
    {
        gameOver = true;
        Time.timeScale = 0f;
    }

    void OnGUI()
    {
        /*GUI.Label(new Rect(10, 30, 400, 20), $"Hearts: {health.CurrentHealth}/{health.Max}");*/

        if (gameOver)
        {
            GUI.Label(new Rect(10, 70, 400, 20), "GAME OVER");
        }
    }
}