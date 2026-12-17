using UnityEngine;

public class ThrowStick : MonoBehaviour, IPickable
{
    private Collider[] colliders;
    private bool[] colliderStates;
    private Rigidbody body;
    private bool wasKinematic;
    private bool usedGravity;
    private bool isHeld;

    public Quaternion heldOrientationOffset;

    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider>(true);
        colliderStates = new bool[colliders.Length];
        body = GetComponent<Rigidbody>();
    }

    public void OnPickUp(Transform holdPoint)
    {
        if (isHeld || holdPoint == null) return;
        isHeld = true;

        // Föremålet ska inte knuffa roboten eller fortsätta ge pickup-händelser
        // medan det bärs. Ursprungliga inställningar återställs vid Drop.
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] == null) continue;
            colliderStates[i] = colliders[i].enabled;
            colliders[i].enabled = false;
        }
        if (body != null)
        {
            wasKinematic = body.isKinematic;
            usedGravity = body.useGravity;
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = true;
            body.useGravity = false;
        }
        transform.SetPositionAndRotation(holdPoint.position, holdPoint.rotation * heldOrientationOffset);
        transform.SetParent(holdPoint);
    }

    public void OnDrop()
    {
        if (!isHeld) return;
        transform.SetParent(null);
        for (int i = 0; i < colliders.Length; i++)
            if (colliders[i] != null) colliders[i].enabled = colliderStates[i];
        if (body != null)
        {
            body.isKinematic = wasKinematic;
            body.useGravity = usedGravity;
        }
        isHeld = false;
    }
}
