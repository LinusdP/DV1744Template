using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController), typeof(PlayerInput))]
public class MyRobotController : RobotBase
{
    [Header("Identity")]
    [FormerlySerializedAs("creatureName")]
    [SerializeField] private string robotName = "Mini";

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [Tooltip("Namnet på Animator Controllerns bool-parameter.")]
    [SerializeField] private string movementParameter = "isMoving";

    [Header("Sound")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip sound = null;
    [Range(0f, 1f)]
    [SerializeField] private float soundVolume = 0.7f;
    [Tooltip("Valfri effekt som spelas efter en lyckad pickup.")]
    [SerializeField] private SoundEffect pickupSound;

    [Header("Character Controller")]
    [Tooltip("Negativ acceleration (nedåt). Character Controller lägger inte på gravitation automatiskt.")]
    [SerializeField] private float gravity = -20f;

    [Header("Extra reactions")]
    [Tooltip("Körs en gång när roboten börjar röra sig, inte varje bildruta.")]
    [SerializeField] private UnityEvent onStartedMoving = new UnityEvent();
    [SerializeField] private UnityEvent onStoppedMoving = new UnityEvent();
    [SerializeField] private UnityEvent onMakeSound = new UnityEvent();

    private bool isMoving;
    private PlayerInput playerInput;
    private InputAction moveAction;
    private InputAction makeSoundAction;
    private InputAction interactAction;
    private float verticalSpeed;

    public Animator Animator => animator;
    public string MovementParameter => movementParameter;
    public AudioSource AudioSource => audioSource;
    public AudioClip Sound => sound;

    private void Reset()
    {
        FindLocalComponents();
    }

    private void Awake()
    {
        FindLocalComponents();
        playerInput = GetComponent<PlayerInput>();
        ResolveInputActions();
    }

    private void OnEnable()
    {
        ResolveInputActions();
        if (makeSoundAction != null)
            makeSoundAction.performed += OnMakeSoundPerformed;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (makeSoundAction != null)
            makeSoundAction.performed -= OnMakeSoundPerformed;
        verticalSpeed = 0f;
    }

    private void FindLocalComponents()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (audioSource == null) audioSource = GetComponentInChildren<AudioSource>(true);
    }

    private void ResolveInputActions()
    {
        if (playerInput == null) playerInput = GetComponent<PlayerInput>();
        moveAction = playerInput != null && playerInput.actions != null
            ? playerInput.actions.FindAction("Player/Move", false)
            : null;
        makeSoundAction = playerInput != null && playerInput.actions != null
            ? playerInput.actions.FindAction("Player/MakeSound", false)
            : null;
        interactAction = playerInput != null && playerInput.actions != null
            ? playerInput.actions.FindAction("Player/Interact", false)
            : null;
    }

    private void Update()
    {
        UpdatePickupTarget();
        if (isPlayerControlled && interactAction != null && interactAction.WasPressedThisFrame())
            Interact();

        Vector2 input = isPlayerControlled && moveAction != null
            ? moveAction.ReadValue<Vector2>()
            : Vector2.zero;

        if (Mathf.Abs(input.x) > 0.001f) Turn(input.x);

        CharacterController controller = MovementController;
        if (controller != null)
        {
            if (controller.isGrounded && verticalSpeed < 0f)
                verticalSpeed = -2f;
            verticalSpeed += gravity * Time.deltaTime;

            Vector3 movement = transform.forward * (input.y * moveSpeed);
            movement.y = verticalSpeed;
            controller.Move(movement * Time.deltaTime);
        }

        SetMoving(input.sqrMagnitude > 0.001f);
    }

    private void OnMakeSoundPerformed(InputAction.CallbackContext context)
    {
        if (isPlayerControlled) MakeSound();
    }

    public override string GetName() => robotName?.Trim() ?? string.Empty;

    public override void Idle() => SetMoving(false);

    public override void Run() => SetMoving(true);

    private void SetMoving(bool moving)
    {
        if (animator != null && !string.IsNullOrWhiteSpace(movementParameter))
            animator.SetBool(movementParameter, moving);

        // Inmatningen kan anropa samma metod flera gånger utan att starta om reaktioner.
        if (isMoving == moving) return;
        isMoving = moving;
        if (moving) onStartedMoving.Invoke();
        else onStoppedMoving.Invoke();
    }

    public override void MakeSound()
    {
        if (audioSource != null && sound != null)
            audioSource.PlayOneShot(sound, soundVolume);
        onMakeSound.Invoke();
    }

    protected override void OnPickedUp(IPickable item)
    {
        if (pickupSound != null) pickupSound.Play();
    }
}
