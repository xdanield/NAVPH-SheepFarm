using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Hracova strana interakcie. Kazdy frame vyberie najblizsi Interactable v dosahu
/// (s prednostou toho, ku ktoremu je hrac otoceny) a riesi drzanie klavesu Interact (E).
///
/// Kym hrac drzi E nad surovinou, stoji na mieste a je otoceny k nej (IsBusy).
/// Ak ma Animator bool parameter "IsGathering", nastavuje sa pocas zberu (animacia zberu).
/// </summary>
[RequireComponent(typeof(Inventory))]
public class PlayerInteractor : MonoBehaviour
{
    [Tooltip("Dosah od noh hraca k okraju objektu (units). 1 = jedno policko.")]
    [SerializeField] private float range = 0.9f;
    [Tooltip("O kolko blizsie sa javi objekt, ku ktoremu je hrac otoceny.")]
    [SerializeField] private float facingBonus = 0.35f;
    [Tooltip("Stred noh hraca vzhladom na pivot (pivot je na spodku sprite).")]
    [SerializeField] private Vector2 feetOffset = new Vector2(0f, 0.15f);

    private const string GatherAnimParam = "IsGathering";

    private Inventory inventory;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private AudioSource audioSource;
    private InteractionUI ui;
    private bool hasGatherParam;

    private Interactable target;
    private Interactable[] targetActions = new Interactable[0];
    private Interactable holding;
    private string releaseKey;
    private float holdTime;
    private bool waitForRelease;
    private Vector2 facing = Vector2.down;

    public Inventory Inventory => inventory;
    public InventoryUI InventoryUI { get; private set; }
    public Interactable Target => target;
    public Interactable[] TargetActions => targetActions;
    /// <summary>0..1 kym hrac drzi E, inak 0.</summary>
    public float HoldProgress => holding != null && holding.HoldDuration > 0f ? Mathf.Clamp01(holdTime / holding.HoldDuration) : 0f;
    /// <summary>Hrac prave zbiera (PlayerMovement ho vtedy nepusti chodit).</summary>
    public bool IsBusy => holdTime > 0f;

    void Start()
    {
        inventory = GetComponent<Inventory>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        ui = GetComponent<InteractionUI>();
        InventoryUI = GetComponent<InventoryUI>();

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        hasGatherParam = animator != null && animator.runtimeAnimatorController != null &&
                         animator.parameters.Any(p => p.name == GatherAnimParam && p.type == AnimatorControllerParameterType.Bool);
    }

    void OnDisable()
    {
        CancelHold();
        target = null;
        targetActions = new Interactable[0];
    }

    void Update()
    {
        // Otvoreny inventar = hra stoji, nic nezbierame.
        if (InventoryUI.IsOpen || Time.timeScale == 0f)
        {
            CancelHold();
            return;
        }

        if (rb != null && rb.linearVelocity.sqrMagnitude > 0.01f) facing = rb.linearVelocity.normalized;

        var best = FindTarget();
        if (GetObject(best) != GetObject(target))
        {
            CancelHold();
            target = best;
            if (target != null)
            {
                targetActions = target.GetComponents<Interactable>();
            }
            else
            {
                targetActions = new Interactable[0];
            }
        }

        if (waitForRelease && !IsKeyPressed(releaseKey))
        {
            waitForRelease = false;
        }

        Interactable pressed = FindPressedAction();
        if (pressed == null || waitForRelease)
        {
            CancelHold();
            return;
        }

        if (pressed != holding)
        {
            CancelHold();
            holding = pressed;
        }

        if (holding.HoldDuration <= 0f)
        {
            waitForRelease = true;
            releaseKey = holding.InputActionName;
            holding.Interact(this);
            holding = null;
            return;
        }

        holdTime += Time.deltaTime;
        FaceTowards(target.transform.position);
        SetGatherAnim(true);
        holding.OnHoldProgress(this, HoldProgress);

        if (holdTime >= holding.HoldDuration)
        {
            var done = holding;
            holdTime = 0f;
            holding = null;
            waitForRelease = true; // dalsi zber az po novom stlaceni E
            releaseKey = done.InputActionName;
            SetGatherAnim(false);
            done.Interact(this);
        }
    }

    public string GetKeyLabel(Interactable action)
    {
        InputAction input = InputSystem.actions != null ? InputSystem.actions.FindAction(action.InputActionName) : null;
        if (input != null)
        {
            string label = input.GetBindingDisplayString(InputBinding.MaskByGroup("Keyboard&Mouse"));
            if (!string.IsNullOrEmpty(label))
            {
                return label;
            }
        }
        return "E";
    }

    private Interactable FindPressedAction()
    {
        foreach (Interactable action in targetActions)
        {
            if (action == null || !action.IsAvailable) continue;
            if (action.BlockedReason(this) != null) continue;

            if (IsKeyPressed(action.InputActionName))
            {
                return action;
            }
        }
        return null;
    }

    private bool IsKeyPressed(string actionName)
    {
        InputAction input = InputSystem.actions != null ? InputSystem.actions.FindAction(actionName) : null;
        if (input != null) return input.IsPressed();
        return actionName == "Interact" && Keyboard.current != null && Keyboard.current.eKey.isPressed;
    }

    private GameObject GetObject(Interactable interactable)
    {
        if (interactable == null) return null;
        return interactable.gameObject;
    }

    private Interactable FindTarget()
    {
        Vector2 feet = (Vector2)transform.position + feetOffset;
        Interactable best = null;
        float bestScore = float.MaxValue;

        foreach (var candidate in Interactable.Active)
        {
            if (candidate == null || !candidate.IsAvailable) continue;
            float distance = candidate.DistanceFrom(feet);
            if (distance > range) continue;

            float score = distance;
            Vector2 toTarget = (Vector2)candidate.transform.position - feet;
            if (toTarget.sqrMagnitude > 0.0001f && Vector2.Dot(toTarget.normalized, facing) > 0.5f) score -= facingBonus;
            if (GetObject(candidate) == GetObject(target)) score -= 0.1f; // aby napoveda neskakala medzi dvoma objektmi

            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }
        return best;
    }

    private void CancelHold()
    {
        if (holdTime > 0f && holding != null) holding.OnHoldCancel(this);
        holdTime = 0f;
        holding = null;
        SetGatherAnim(false);
    }

    private void FaceTowards(Vector3 worldPosition)
    {
        float dx = worldPosition.x - transform.position.x;
        if (spriteRenderer != null && Mathf.Abs(dx) > 0.05f) spriteRenderer.flipX = dx < 0f;
    }

    private void SetGatherAnim(bool value)
    {
        if (hasGatherParam) animator.SetBool(GatherAnimParam, value);
    }

    // ------------------------------------------------------------ spatna vazba (volaju to Interactable objekty)

    public void PlaySound(AudioClip clip, float volume = 0.5f)
    {
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip, volume);
    }

    public void ShowPopup(Vector3 worldPosition, string text, Sprite icon, Color color, float duration = 0f)
    {
        if (ui != null) ui.ShowPopup(worldPosition, text, icon, color, duration);
    }
}
