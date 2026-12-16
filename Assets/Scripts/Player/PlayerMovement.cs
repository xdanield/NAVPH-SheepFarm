using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float speed = 5f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private InputAction moveAction;
    private Vector2 moveInput;
    private Animator animator;
    [SerializeField] private AudioSource walkingAudioSource;
    private PlayerInteractor interactor;
    private PlayerBuffs buffs;
    public Vector2 facingDirection = Vector2.down;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        moveAction = InputSystem.actions.FindAction("Move");
        animator = GetComponent<Animator>();
        interactor = GetComponent<PlayerInteractor>();
        buffs = GetComponent<PlayerBuffs>();
    }

    void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>();

        // Pocas zberu (drzanie E) hrac stoji.
        if (interactor != null && interactor.IsBusy)
        {
            moveInput = Vector2.zero;
        }

        if (moveInput != Vector2.zero)
        {
            facingDirection = moveInput.normalized;
        }

        if (moveInput.x != 0f && Time.timeScale > 0f)
        {
            spriteRenderer.flipX = moveInput.x < 0f;
        }

        if (moveInput != Vector2.zero && Time.timeScale > 0f)
        {
            animator.SetBool("IsMoving", true);
            if (!walkingAudioSource.isPlaying)
            {
                walkingAudioSource.Play();
            }
        }
        else
        {
            animator.SetBool("IsMoving", false);
            if (walkingAudioSource.isPlaying)
            {
                walkingAudioSource.Stop();
            }
        }
    }

    void OnDisable()
    {
        if (walkingAudioSource != null) walkingAudioSource.Stop();
    }

    void FixedUpdate()
    {
        float multiplier = buffs != null ? buffs.SpeedMultiplier : 1f;
        rb.linearVelocity = moveInput * speed * multiplier;
    }
}