/// <summary>Det gemensamma anrop som exempelvis arenan använder.</summary>
public interface IRobot
{
    string GetName();
    FoodType GetFavoriteFood();
    void MakeSound();
    void Idle();
    void Walk();
}
