using System.Collections.Generic;
using UnityEngine;

public class GrabbableSheep : MonoBehaviour
{
    [SerializeField] private Sprite bittenSprite;
    [SerializeField] private Sprite carryingSpriteZombie;
    [SerializeField] private Sprite carryingSpriteZombieSheep;
    [SerializeField] private Vector2 carryOffset = new Vector2(0f, 0.3f);

    private readonly List<ZombieAI> holders = new List<ZombieAI>();
    private SheepMovement movement;
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    public bool IsHeld => holders.Count > 0;
    public bool IsBitten { get; private set; }
    public bool IsCarried { get; private set; }
    public ZombieAI FrontHolder => holders[0];

    void Awake()
    {
        movement = GetComponent<SheepMovement>();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public bool TryGrab(ZombieAI zombie)
    {
        if (IsBitten) return false;

        Bite();
        holders.Add(zombie);
        return true;
    }

    public void Release(ZombieAI zombie)
    {
        if (holders.Remove(zombie))
        {
            UpdateHeldState();
        }
    }

    public void TakeAway()
    {
        ZombieAI[] zombies = holders.ToArray();
        holders.Clear();

        foreach (ZombieAI zombie in zombies)
        {
            Destroy(zombie.gameObject);
        }
        Destroy(gameObject);
    }

    private void Bite()
    {
        IsBitten = true;
        gameObject.tag = "Untagged";
        movement.enabled = false;
        animator.enabled = false;
        spriteRenderer.sprite = bittenSprite;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        FindFirstObjectByType<BittenSheepTracker>().RegisterBittenSheep();
    }

    private ZombieAI FindHelper(ZombieAI biter)
    {
        ZombieAI nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (ZombieAI zombie in FindObjectsByType<ZombieAI>(FindObjectsSortMode.None))
        {
            if (zombie == biter || !zombie.IsFree) continue;

            float distance = Vector2.Distance(transform.position, zombie.transform.position);
            if (distance < nearestDistance)
            {
                nearest = zombie;
                nearestDistance = distance;
            }
        }
        return nearest;
    }

    private void UpdateHeldState()
    {
        foreach (ZombieAI zombie in holders)
        {
            zombie.LetGo();
        }
        holders.Clear();

        IsCarried = false;
        spriteRenderer.sprite = bittenSprite;
    }

    private void PickUp()
    {
        if (holders.Count > 1 &&holders[1].transform.position.x < holders[0].transform.position.x)
        {
            holders.Reverse();
        }

        IsCarried = true;

        if (carryingSpriteZombie == null) return;

        if (holders[0].zombieSheep)
        {
            spriteRenderer.sprite = carryingSpriteZombieSheep;
        }
        else
        {
            spriteRenderer.sprite = carryingSpriteZombie;
        }
        spriteRenderer.flipX = true;
        foreach (ZombieAI zombie in holders)
        {
            zombie.Hide();
        }
    }

    void LateUpdate()
    {
        if (!IsHeld) return;

        if (holders.Count == 1 && !holders[0].zombieSheep)
        {
            ZombieAI helper = FindHelper(holders[0]);
            if (helper == null) return;

            holders.Add(helper);
            helper.Hold(this);
        }

        Vector2 first = holders[0].transform.position;
        Vector2 second = holders.Count > 1 ? (Vector2)holders[1].transform.position : first;
    
        if (!IsCarried)
        {
            if (Vector2.Distance(first, transform.position) > 1f) return;
            if (Vector2.Distance(second, transform.position) > 1f) return;
            PickUp();
        }

        Vector2 offset = carryingSpriteZombie == null ? carryOffset : Vector2.zero;
        float bob = Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.06f;
        transform.position = (first + second) / 2f + offset + Vector2.up * bob;
    }
}
