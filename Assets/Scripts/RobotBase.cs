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

/// <summary>Gemensamma anrop för robotar. Styrning och reaktioner byggs i studentens skript.</summary>
public abstract class RobotBase : MonoBehaviour, IRobot
{
    [SerializeField] private string robotName = "";
    [SerializeField] private FoodType favoriteFood = FoodType.Choose;

    public FoodType FavoriteFood => favoriteFood;

    public virtual string GetName() => robotName.Trim();
    public virtual FoodType GetFavoriteFood() => FavoriteFood;

    public abstract void MakeSound();
    public abstract void Idle();
    public abstract void Run();
    public virtual void Walk() => Run();
}
