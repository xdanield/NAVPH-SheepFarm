using UnityEngine;

public class PlayerDeath : MonoBehaviour
{
    private Health health;
    [SerializeField] private AudioSource hitAudioSource;
    [SerializeField] private GameObject gameOverScreen;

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
        Time.timeScale = 0f;
        for (Transform t = gameOverScreen.transform; t != null; t = t.parent)
            t.gameObject.SetActive(true);
    }
}