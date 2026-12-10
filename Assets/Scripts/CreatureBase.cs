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

    public FoodType FavoriteFood => favoriteFood;

    [Tooltip("Stängs av av arenan när den tar över förflyttningen.")]
    public bool isPlayerControlled = true;

    protected IPickable heldItem;
    public bool IsHoldingItem => heldItem != null;

    public abstract string GetName();

    public abstract void MakeSound();

    public abstract void Idle();

    public abstract void Run();

    // Behåll Run för befintliga studentkontroller och animationer.
    // Walk ändrar animationstillstånd; det flyttar inte varelsen.
    public virtual void Walk() => Run();

    public virtual FoodType GetFavoriteFood() => FavoriteFood;

    public virtual void PickUp(IPickable item)
    {
        if (item == null || heldItem != null) return;

        heldItem = item;
        Transform targetPoint = holdPoint != null ? holdPoint : transform;
        item.OnPickUp(targetPoint);
    }

    public virtual void Drop()
    {
        if (heldItem == null) return;

        heldItem.OnDrop();
        heldItem = null;
    }

    public void MoveForward(float amount)
    {
        transform.Translate(Vector3.forward * amount * moveSpeed * Time.deltaTime);
    }

    public void Turn(float amount)
    {
        transform.Rotate(Vector3.up * amount * turnSpeed * Time.deltaTime);
    }

}
