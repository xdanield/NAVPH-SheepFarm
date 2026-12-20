using System;
using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{

    [SerializeField] private int maxHealth = 100;
    
    public int CurrentHealth { get; private set; }
    public int Max => maxHealth;
    public bool IsDead => CurrentHealth <= 0;

    public event Action<int> Damaged;
    public event Action Died;
    public event Action<int> Healed;

    void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void SetCurrent(int health)
    {
        CurrentHealth = Mathf.Clamp(health, 0, maxHealth);
    }

    public bool LastDamageFromPlayer { get; private set; }

    public void TakeDamage(int damage, bool fromPlayer = false)
    {
        if (IsDead || damage <= 0) return;

        LastDamageFromPlayer = fromPlayer;
        CurrentHealth -= damage;
        if (CurrentHealth < 0)
            CurrentHealth = 0;

        Damaged?.Invoke(CurrentHealth);

        int layer = gameObject.layer;
        if (layer == LayerMask.NameToLayer("Enemy") || layer == LayerMask.NameToLayer("Player"))
        {
            StopAllCoroutines();
            StartCoroutine(Shake());
        }

        if (IsDead) Died?.Invoke();
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;

        CurrentHealth += amount;
        if (CurrentHealth > maxHealth)
            CurrentHealth = maxHealth;

        Healed?.Invoke(CurrentHealth);
    }

    public void Revive()
    {
        CurrentHealth = maxHealth;
        Healed?.Invoke(CurrentHealth);
    }

    public void SetMaxHealth(int newMax)
    {
        maxHealth = newMax;
        CurrentHealth = newMax;
    }

    private IEnumerator Shake()
    {
        for (float time = 0f; time < 0.2f; time += Time.unscaledDeltaTime)
        {
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 50f) * 4f);
            yield return null;
        }
        transform.rotation = Quaternion.identity;
    }
}
