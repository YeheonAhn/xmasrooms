using UnityEngine;

/// <summary>
/// Collectible 3D key. Attach this to the root of a key prefab instance.
/// </summary>
public sealed class KeyItem : MonoBehaviour
{
    public bool IsCollected { get; private set; }

    public void Collect()
    {
        if (IsCollected)
            return;

        IsCollected = true;
        gameObject.SetActive(false);
    }
}
