using UnityEngine;

public enum FoodType
{
    Choose,
    Ananas,
    Avocado,
    Banan,
    Glass,
    Hamburgare,
    Ost,
    Pizza,
    PommesFrites,
    Sallad,
    Sushi,
    Tomat,
    Vattenmelon
};

public abstract class CreatureBase : MonoBehaviour, ICreature
{
    [Header("Movement")]
    [Min(0f)]
    public float moveSpeed = 3.0f;
    [Min(0f)]
    public float turnSpeed = 120.0f;

    [Header("Creature Settings")]
    [SerializeField] private FoodType favoriteFood = FoodType.Choose;
    public Transform holdPoint;

    [Header("Pickup")]
    [Tooltip("Valfri UI-panel som visas när ett föremål kan plockas upp. Använd ett barn till varelsen om panelen ska följa med i prefaben.")]
    [SerializeField] private GameObject pickupPrompt;

    public FoodType FavoriteFood => favoriteFood;

    [Tooltip("Stängs av av arenan när den tar över förflyttningen.")]
    public bool isPlayerControlled = true;

    protected IPickable heldItem;
    private CharacterController movementController;
    private Collider pickupTrigger;

    public bool IsHoldingItem => IsAlive(heldItem);
    public IPickable NearbyPickable { get; private set; }
    public bool CanPickUp => holdPoint != null && !IsHoldingItem && IsAlive(NearbyPickable);

    protected CharacterController MovementController
    {
        get
        {
            if (movementController == null)
                movementController = GetComponent<CharacterController>();
            return movementController;
        }
    }

    public abstract string GetName();

    public abstract void MakeSound();

    public abstract void Idle();

    public abstract void Run();

    // Behåll Run för befintliga studentkontroller och animationer.
    // Walk ändrar animationstillstånd; det flyttar inte varelsen.
    public virtual void Walk() => Run();

    public virtual FoodType GetFavoriteFood() => FavoriteFood;

    protected virtual void OnPickedUp(IPickable item) { }

    protected virtual void OnDropped(IPickable item) { }

    protected virtual void OnPickableInRange(IPickable item) { }

    protected virtual void OnPickableOutOfRange(IPickable item) { }

    protected virtual void OnTriggerEnter(Collider other)
    {
        if (!isActiveAndEnabled || !other.isTrigger) return;

        // Vad har roboten mött? Börja med att undersöka om det är plockbart.
        IPickable item = other.GetComponentInParent<IPickable>();
        if (IsAvailable(item) && !IsAlive(NearbyPickable))
        {
            pickupTrigger = other;
            NearbyPickable = item;
            OnPickableInRange(item);
            UpdatePickupTarget();
        }

        // Här kan fler kontroller läggas till för andra typer av triggerområden.
    }

    protected virtual void OnTriggerStay(Collider other)
    {
        // Samma kontroll medan roboten är kvar. Det gör att ett släppt eller
        // återaktiverat föremål kan upptäckas utan att roboten först går ut.
        if (!IsAlive(NearbyPickable))
            OnTriggerEnter(other);
    }

    protected virtual void OnTriggerExit(Collider other)
    {
        if (other != pickupTrigger) return;
        ClearPickupTarget();
        UpdatePickupTarget();
    }

    private static bool IsAlive(IPickable item) =>
        item != null && (!(item is Object unityObject) || unityObject != null)
        && item.gameObject != null;

    private bool IsAvailable(IPickable item) =>
        IsAlive(item) && item.gameObject.activeInHierarchy
        && (!(item is Behaviour behaviour) || behaviour.isActiveAndEnabled)
        && item != heldItem
        && item.gameObject.GetComponentInParent<CreatureBase>() == null;

    private void ClearPickupTarget()
    {
        IPickable item = NearbyPickable;
        NearbyPickable = null;
        pickupTrigger = null;
        if (IsAlive(item)) OnPickableOutOfRange(item);
    }

    // Grundexemplet antar ett pickup-område åt gången.
    // Städa även om föremålet försvinner utan att skicka OnTriggerExit.
    protected void UpdatePickupTarget()
    {
        if (pickupTrigger == null || !pickupTrigger.enabled || !pickupTrigger.isTrigger
            || !pickupTrigger.gameObject.activeInHierarchy || !IsAvailable(NearbyPickable))
            ClearPickupTarget();

        if (IsSafePrompt())
            pickupPrompt.SetActive(isActiveAndEnabled && isPlayerControlled && CanPickUp);
    }

    private bool IsSafePrompt() => pickupPrompt != null && pickupPrompt != gameObject
        && !transform.IsChildOf(pickupPrompt.transform);

    protected virtual void LateUpdate() => UpdatePickupTarget();

    protected virtual void OnDisable()
    {
        ClearPickupTarget();
        if (IsSafePrompt()) pickupPrompt.SetActive(false);
    }

    public virtual void Interact()
    {
        UpdatePickupTarget();
        if (IsHoldingItem) Drop();
        else if (CanPickUp) PickUp(NearbyPickable);
    }

    public virtual void PickUp(IPickable item)
    {
        if (!IsAvailable(item) || IsHoldingItem) return;
        if (holdPoint == null)
        {
            Debug.LogWarning("Tilldela Hold Point innan varelsen kan plocka upp föremål.", this);
            return;
        }

        heldItem = item;
        item.OnPickUp(holdPoint);
        UpdatePickupTarget();
        OnPickedUp(item);
    }

    public virtual void Drop()
    {
        if (!IsHoldingItem) { heldItem = null; return; }

        IPickable item = heldItem;
        item.OnDrop();
        heldItem = null;
        UpdatePickupTarget();
        OnDropped(item);
    }

    public void MoveForward(float amount)
    {
        Vector3 movement = transform.forward * (amount * moveSpeed * Time.deltaTime);
        if (MovementController != null) MovementController.Move(movement);
        else transform.position += movement;
    }

    public void Turn(float amount)
    {
        transform.Rotate(Vector3.up * amount * turnSpeed * Time.deltaTime);
    }

}
