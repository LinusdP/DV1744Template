using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class MyCreatureController : CreatureBase
{
    [Header("Identity")]
    [SerializeField] private string creatureName = "Fido";

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [Tooltip("Namnet på Animator Controllerns bool-parameter.")]
    [SerializeField] private string movementParameter = "isDriving";

    [Header("Sound")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip sound = null;
    [Range(0f, 1f)]
    [SerializeField] private float soundVolume = 0.7f;

    [Header("Extra reactions")]
    [Tooltip("Körs en gång när varelsen börjar röra sig, inte varje bildruta.")]
    [SerializeField] private UnityEvent onStartedMoving = new UnityEvent();
    [SerializeField] private UnityEvent onStoppedMoving = new UnityEvent();
    [SerializeField] private UnityEvent onMakeSound = new UnityEvent();

    private bool isMoving;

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
    }

    private void FindLocalComponents()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (audioSource == null) audioSource = GetComponentInChildren<AudioSource>(true);
    }

    private void Update()
    {
        // Automatisk styrning kan fortfarande anropa Walk, Idle och MakeSound.
        if (!isPlayerControlled) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            Idle();
            return;
        }

        float moveInput = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                        - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
        float turnInput = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                        - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);

        if (moveInput != 0f) MoveForward(moveInput);
        if (turnInput != 0f) Turn(turnInput);
        SetMoving(moveInput != 0f || turnInput != 0f);
        if (keyboard.spaceKey.wasPressedThisFrame) MakeSound();
    }

    public override string GetName() => creatureName?.Trim() ?? string.Empty;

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
}
