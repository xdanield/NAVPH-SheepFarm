using UnityEngine;

/// <summary>
/// Bear trap: catches a single zombie, hurts it while holding it in place, then stays shut until it is set again.
/// </summary>
public class ZombieTrap : Interactable
{
    [Header("Damage")]
    [SerializeField] private int snapDamage = 120;
    [SerializeField] private int damagePerSecond = 20;
    [SerializeField] private float holdTime = 4f;
    [SerializeField] private LayerMask enemyLayers;

    [Header("Reset")]
    [SerializeField] private float resetTime = 1.5f;

    [Header("Looks")]
    [SerializeField] private Sprite openSprite;
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private AudioClip snapSound;
    [SerializeField, Range(0f, 1f)] private float snapVolume = 0.6f;

    // How close to the middle a zombie has to walk, otherwise it would be held next to the jaws.
    private const float SnapWidth = 0.15f;

    private readonly Collider2D[] hits = new Collider2D[8];
    private BoxCollider2D area;
    private AudioSource audioSource;
    private ContactFilter2D filter;
    private int groundOrder;
    private Health caught;
    private bool holding;
    private float heldFor;
    private int ticksDone;

    public bool IsSprung { get; private set; }

    public override string ActionName => "Set trap";
    public override float HoldDuration => resetTime;
    public override bool IsAvailable => base.IsAvailable && IsSprung && !holding;

    protected override void Awake()
    {
        base.Awake();
        area = GetComponent<BoxCollider2D>();
        groundOrder = spriteRenderer.sortingOrder;
        filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(enemyLayers);
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        SetSprung(false);
    }

    void Update()
    {
        if (holding) HoldCaught();
        else if (!IsSprung) LookForZombie();
    }

    public override void Interact(PlayerInteractor who) => SetSprung(false);

    public void SetSprung(bool sprung)
    {
        IsSprung = sprung;
        spriteRenderer.sprite = sprung ? closedSprite : openSprite;
    }

    private void LookForZombie()
    {
        Bounds b = area.bounds;
        int count = Physics2D.OverlapBox(b.center, b.size, 0f, filter, hits);
        for (int i = 0; i < count; i++)
        {
            var zombie = hits[i].GetComponentInParent<ZombieAI>();
            if (zombie == null || Mathf.Abs(zombie.transform.position.x - b.center.x) > SnapWidth) continue;
            if (!zombie.TryTrap(holdTime)) continue;

            caught = zombie.GetComponent<Health>();
            holding = true;
            heldFor = 0f;
            ticksDone = 0;
            SetSprung(true);
            spriteRenderer.sortingOrder = 0; // sorted with characters, so the jaws cover the zombie's legs
            if (snapSound != null) audioSource.PlayOneShot(snapSound, snapVolume);
            caught.TakeDamage(snapDamage);
            return;
        }
    }

    private void HoldCaught()
    {
        // Killed by something else meanwhile.
        if (caught == null)
        {
            LetGo();
            return;
        }

        heldFor += Time.deltaTime;
        while (ticksDone < Mathf.FloorToInt(Mathf.Min(heldFor, holdTime)) && !caught.IsDead)
        {
            ticksDone++;
            caught.TakeDamage(damagePerSecond);
        }
        if (heldFor >= holdTime || caught.IsDead) LetGo();
    }

    private void LetGo()
    {
        caught = null;
        holding = false;
        spriteRenderer.sortingOrder = groundOrder;
    }
}
