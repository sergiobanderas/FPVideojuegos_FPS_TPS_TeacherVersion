using UnityEngine;

/// <summary>
/// A weapon lying in the level. When the player walks over it, it goes to the player's inventory.
///
/// It needs a collider with "Is Trigger" checked: a trigger does not block anything, it only tells us
/// (OnTriggerEnter) when another collider goes inside it. The player's CharacterController is a collider too.
/// </summary>
[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
    [Tooltip("The weapon this pickup gives to the player")]
    [SerializeField] private WeaponSO weapon;
    [Tooltip("Seconds after appearing before it can be picked up (so a dropped weapon is not picked up again at once)")]
    [SerializeField] private float pickupDelay = 1f;

    private float spawnTime;

    private void Start()
    {
        spawnTime = Time.time;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time < spawnTime + pickupDelay)
        {
            return;
        }

        // Only the player has a WeaponInventory. TryAddWeapon says no when the inventory is full,
        // or when the player already has this weapon: then the pickup stays in the level.
        if (other.TryGetComponent(out WeaponInventory inventory) && inventory.TryAddWeapon(weapon))
        {
            Destroy(gameObject);
        }
    }
}
