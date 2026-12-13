using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The weapons the player carries, like the hotbar of Fortnite:
/// - A list of weapons with a max number of slots. When it is full, the player must drop one to pick up another.
/// - Keys 1, 2, 3... select a slot, and the mouse wheel selects the next or the previous one.
/// - G drops the weapon in the hand: it appears as a floating pickup in front of the player.
///
/// When the weapon changes, it creates the weapon model twice (first person and third person)
/// and tells the other scripts: Weapon (stats), WeaponArmIK (poses) and CameraModeSwitcher (visibility).
/// </summary>
public class WeaponInventory : MonoBehaviour
{
    [Header("Inventory")]
    [Tooltip("Max number of weapons the player can carry")]
    [SerializeField] private int maxWeapons = 2;
    [Tooltip("Weapon the player has at the start")]
    [SerializeField] private WeaponSO startingWeapon;

    [Header("Weapon Mounts")]
    [Tooltip("Empty object in front of the first person camera: the first person model goes inside it")]
    [SerializeField] private Transform firstPersonMount;
    [Tooltip("Empty child of the player, moved by WeaponArmIK: the third person model goes inside it")]
    [SerializeField] private Transform thirdPersonMount;

    [Header("Drop")]
    [Tooltip("Distance (m) in front of the player where a dropped weapon appears")]
    [SerializeField] private float dropDistance = 1.5f;

    [Header("Input")]
    [Tooltip("Action that drops the weapon in the hand")]
    [SerializeField] private InputAction dropAction = new InputAction("Drop", InputActionType.Button, "<Keyboard>/g");
    [Tooltip("Action that reads the mouse wheel: positive = up (previous weapon), negative = down (next weapon)")]
    [SerializeField] private InputAction scrollAction = new InputAction("Scroll", InputActionType.Value, "<Mouse>/scroll/y");

    // Event: other scripts (the hotbar) subscribe to know when the inventory changes, without checking every frame.
    public event Action InventoryChanged;

    private readonly List<WeaponSO> weapons = new List<WeaponSO>();
    private int currentIndex;

    private Weapon weaponShooter;
    private WeaponArmIK armIK;
    private CameraModeSwitcher cameraModeSwitcher;
    private WeaponModel firstPersonModel;
    private WeaponModel thirdPersonModel;

    public int MaxWeapons => maxWeapons;
    public int WeaponCount => weapons.Count;
    public int CurrentIndex => currentIndex;
    // The weapon in the hand, or null before the first weapon is added.
    public WeaponSO CurrentWeapon => GetWeapon(currentIndex);

    private void Awake()
    {
        weaponShooter = GetComponent<Weapon>();
        armIK = GetComponent<WeaponArmIK>();
        cameraModeSwitcher = GetComponent<CameraModeSwitcher>();
    }

    private void OnEnable()
    {
        dropAction.Enable();
        scrollAction.Enable();
    }

    private void OnDisable()
    {
        dropAction.Disable();
        scrollAction.Disable();
    }

    private void Start()
    {
        if (startingWeapon != null)
        {
            TryAddWeapon(startingWeapon);
        }
    }

    private void Update()
    {
        ReadSlotKeys();
        ReadMouseWheel();

        if (dropAction.WasPressedThisFrame())
        {
            DropCurrentWeapon();
        }
    }

    /// <summary>
    /// The weapon in a slot, or null if the slot is empty.
    /// </summary>
    public WeaponSO GetWeapon(int index)
    {
        return index < weapons.Count ? weapons[index] : null;
    }

    /// <summary>
    /// Called by WeaponPickup. Returns false if the player can not take the weapon:
    /// the inventory is full, or the player already has that weapon.
    /// </summary>
    public bool TryAddWeapon(WeaponSO weapon)
    {
        if (weapons.Contains(weapon))
        {
            return false;
        }

        if (weapons.Count >= maxWeapons)
        {
            Debug.Log("Inventory full: drop a weapon with G to pick up the " + weapon.WeaponName);
            return false;
        }

        // The new weapon goes to the hand, like in most shooters.
        weapons.Add(weapon);
        SelectWeapon(weapons.Count - 1);
        return true;
    }

    private void ReadSlotKeys()
    {
        // Key.Digit1, Key.Digit2... are consecutive values of the Key enum, so Digit1 + i is the key of slot i.
        for (int i = 0; i < maxWeapons && i < 9; i++)
        {
            if (Keyboard.current[Key.Digit1 + i].wasPressedThisFrame)
            {
                SelectWeapon(i);
            }
        }
    }

    private void ReadMouseWheel()
    {
        float scroll = scrollAction.ReadValue<float>();
        if (scroll == 0f || weapons.Count < 2)
        {
            return;
        }

        // Wheel down = next slot, wheel up = previous slot. The % (remainder) goes back to the first slot after the last one.
        int step = scroll < 0f ? 1 : -1;
        int newIndex = (currentIndex + step + weapons.Count) % weapons.Count;
        SelectWeapon(newIndex);
    }

    private void SelectWeapon(int index)
    {
        // Ignore empty slots, and the slot that is already in the hand (unless there is no model yet).
        bool isSameWeapon = index == currentIndex && firstPersonModel != null;
        if (index >= weapons.Count || isSameWeapon)
        {
            return;
        }

        currentIndex = index;
        EquipCurrentWeapon();
        InventoryChanged?.Invoke();
    }

    private void DropCurrentWeapon()
    {
        // The player always keeps at least one weapon.
        if (weapons.Count <= 1)
        {
            return;
        }

        WeaponSO droppedWeapon = weapons[currentIndex];
        Vector3 dropPosition = transform.position + transform.forward * dropDistance;
        Instantiate(droppedWeapon.PickupPrefab, dropPosition, Quaternion.identity);

        weapons.RemoveAt(currentIndex);

        // Select the weapon that is now in the same slot (or the last one).
        currentIndex = Mathf.Min(currentIndex, weapons.Count - 1);
        EquipCurrentWeapon();
        InventoryChanged?.Invoke();
    }

    /// <summary>
    /// Replaces the models in the mounts with the models of the current weapon.
    /// </summary>
    private void EquipCurrentWeapon()
    {
        if (firstPersonModel != null)
        {
            Destroy(firstPersonModel.gameObject);
            Destroy(thirdPersonModel.gameObject);
        }

        WeaponSO weapon = weapons[currentIndex];

        // First person: in front of the camera, at the pose of this weapon, on the FirstPersonWeapon layer (Step 6).
        firstPersonModel = Instantiate(weapon.ModelPrefab, firstPersonMount);
        firstPersonModel.transform.localPosition = weapon.FirstPersonPose.position;
        firstPersonModel.transform.localRotation = Quaternion.Euler(weapon.FirstPersonPose.rotation);
        SetLayer(firstPersonModel.gameObject, firstPersonMount.gameObject.layer);

        // Third person: at position 0 in its mount. WeaponArmIK moves the mount.
        thirdPersonModel = Instantiate(weapon.ModelPrefab, thirdPersonMount);
        // The third person camera is far away: a bigger muzzle flash, so it can be seen (Step 5).
        thirdPersonModel.MuzzleFlash.transform.localScale *= 2f;

        weaponShooter.Equip(weapon, firstPersonModel, thirdPersonModel);
        armIK.SetWeapon(weapon, thirdPersonModel);
        cameraModeSwitcher.RefreshWeaponVisibility();
    }

    private static void SetLayer(GameObject root, int layer)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            child.gameObject.layer = layer;
        }
    }
}
