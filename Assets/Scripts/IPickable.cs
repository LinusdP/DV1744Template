using UnityEngine;

public interface IPickable
{
    GameObject gameObject { get; }
    void OnPickUp(Transform holdPoint);
    void OnDrop();
}