using System.Collections;
using UnityEngine;

/// <summary>
/// Trigger na okraji lokacie (napr. cesta hore cez utes na farme). Ked do neho vojde hrac,
/// obrazovka stmavne, hrac sa presunie na arrival v cielovej lokacii a obrazovka sa znova rozjasni.
///
/// Arrival musi byt mimo triggra vychodu v cielovej lokacii, inak by hraca hned poslalo spat.
/// Nastavuje to generator mapy (ExploreExit na farme, FarmExit v Explore).
///
/// Ciel sa hlada podla mena (targetName + arrivalPath), lebo farma a Explore su samostatne prefaby
/// a prefab nemoze odkazovat na objekt v inom prefabe. Priame odkazy (target, arrival) maju prednost, ak su vyplnene.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LocationExit : MonoBehaviour
{
    [Tooltip("Nazov cielovej lokacie (Location.displayName), napr. \"The Wilds\".")]
    [SerializeField] private string targetName;
    [Tooltip("Cesta k bodu prichodu pod cielovou lokaciou, napr. \"Points/ArrivalFromFarm\".")]
    [SerializeField] private string arrivalPath;
    [Tooltip("Volitelne: priamy odkaz na cielovu lokaciu (ma prednost pred targetName).")]
    [SerializeField] private Location target;
    [Tooltip("Volitelne: kde sa hrac objavi v cielovej lokacii (ma prednost pred arrivalPath).")]
    [SerializeField] private Transform arrival;
    [Tooltip("Ako dlho trva stmavnutie (a potom rozjasnenie), sekundy.")]
    [SerializeField, Min(0f)] private float fadeTime = 0.35f;

    /// <summary>Prave prebieha presun (hrac sa neda ovladat).</summary>
    public static bool Traveling { get; private set; }
    private DayNightCycle cycle;

    void Start()
    {
        cycle = FindFirstObjectByType<DayNightCycle>();
    }

    public void OnTriggerEnter2D(Collider2D other)
    {
        if (cycle.Phase == DayPhase.Night) return;
        if (Traveling || !Resolve()) return;
        var player = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (!player.CompareTag("Player")) return;
        StartCoroutine(Travel(player, target, arrival));
    }

    /// <summary>Doplni target a arrival podla mena. False, ak ciel v scene nie je (napr. Explore este nie je postavene).</summary>
    private bool Resolve()
    {
        if (target == null && !string.IsNullOrEmpty(targetName)) target = Location.Find(targetName);
        if (arrival == null && target != null && !string.IsNullOrEmpty(arrivalPath)) arrival = target.transform.Find(arrivalPath);
        return target != null && arrival != null;
    }

    private IEnumerator Travel(GameObject player, Location dest, Transform arriveAt)
    {
        Traveling = true;
        var movement = player.GetComponent<PlayerMovement>();
        var rb = player.GetComponent<Rigidbody2D>();
        var animator = player.GetComponent<Animator>();

        // Hrac pocas presunu stoji.
        if (movement != null) movement.enabled = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (animator != null && animator.runtimeAnimatorController != null) animator.SetBool("IsMoving", false);

        var fader = ScreenFader.Instance;
        yield return fader.Fade(1f, fadeTime);

        Vector3 pos = arriveAt.position;
        pos.z = player.transform.position.z;
        if (rb != null) rb.position = pos;
        player.transform.position = pos;
        Physics2D.SyncTransforms();
        dest.Enter(); // kamera dostane hranice novej lokacie a v LateUpdate skoci na hraca

        yield return null;
        yield return fader.Fade(0f, fadeTime);

        if (movement != null) movement.enabled = true;
        fader.ShowTitle(dest.DisplayName);
        Traveling = false;
    }

    /// <summary>The player falls asleep on the spot and wakes up in front of the house.</summary>
    public Coroutine PassOut(GameObject player) => StartCoroutine(PassOutRoutine(player));

    private IEnumerator PassOutRoutine(GameObject player)
    {
        var farm = Location.Find("Farm");
        var wakeAt = farm.transform.Find("Points/PlayerStart");
        if (wakeAt == null) wakeAt = farm.transform.Find("Points/ArrivalFromExplore");

        Traveling = true;
        var rb = player.GetComponent<Rigidbody2D>();
        var animator = player.GetComponent<Animator>();
        var interactor = player.GetComponent<PlayerInteractor>();
        var controls = new Behaviour[]
        {
            player.GetComponent<PlayerMovement>(), interactor,
            player.GetComponent<PlayerAttack>(), player.GetComponent<PlayerItemUser>()
        };
        foreach (var c in controls) if (c != null) c.enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false; // the collider turns with the sprite and would push her out of trees
        animator.SetBool("IsMoving", false);

        float side = player.GetComponent<SpriteRenderer>().flipX ? 90f : -90f;
        var fader = ScreenFader.Instance;

        for (float t = 0f; t < 0.9f; t += Time.deltaTime)
        {
            player.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 7f) * 5f);
            yield return null;
        }
        yield return Tilt(player.transform, 0f, side, 0.5f);

        var snore = new Color(0.75f, 0.85f, 1f);
        Vector3 head = player.transform.position + new Vector3(side < 0f ? 1.4f : -1.4f, 0.3f);
        for (int i = 1; i <= 3; i++)
        {
            if (i == 2) StartCoroutine(fader.Fade(1f, 1.4f));
            interactor.ShowPopup(head, "Z" + new string('z', i - 1), null, snore, 1.6f);
            yield return new WaitForSeconds(0.6f);
        }
        yield return new WaitForSeconds(1f);

        Vector3 pos = wakeAt.position;
        pos.z = player.transform.position.z;
        player.transform.position = pos;
        farm.Enter();
        yield return null;
        yield return fader.Fade(0f, 1.2f);
        yield return Tilt(player.transform, side, 0f, 0.6f);

        player.transform.rotation = Quaternion.identity;
        rb.simulated = true;
        rb.position = pos;
        foreach (var c in controls) if (c != null) c.enabled = true;
        Traveling = false;
    }

    private static IEnumerator Tilt(Transform who, float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            who.rotation = Quaternion.Euler(0f, 0f, Mathf.SmoothStep(from, to, t / duration));
            yield return null;
        }
        who.rotation = Quaternion.Euler(0f, 0f, to);
    }

    void OnDrawGizmos()
    {
        if (arrival == null) return; // v editore len pri priamom odkaze (meno sa hlada az v hre)
        Gizmos.color = new Color(1f, 0.85f, 0.3f);
        Gizmos.DrawWireSphere(arrival.position, 0.4f);
    }
}
