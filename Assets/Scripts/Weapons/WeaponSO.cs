using UnityEngine;

/// <summary>
/// A position and a rotation of the weapon, relative to something (the camera, or the shoulder).
/// </summary>
[System.Serializable]
public struct WeaponHoldPose
{
    [Tooltip("Position (m)")]
    public Vector3 position;
    [Tooltip("Rotation (degrees)")]
    public Vector3 rotation;

    public WeaponHoldPose(Vector3 position, Vector3 rotation)
    {
        this.position = position;
        this.rotation = rotation;
    }
}

/// <summary>
/// The data of one weapon: stats, models and poses.
///
/// A ScriptableObject is an asset (a file in the Project window) that only stores data.
/// We create one per weapon (Pistol, MachineGun, Sniper) with Create > FPS TPS > Weapon,
/// and every script that needs the weapon data reads it from there. To make a new weapon
/// we do not write code: we create a new asset and fill in the values.
/// </summary>
[CreateAssetMenu(fileName = "NewWeapon", menuName = "FPS TPS/Weapon")]
public class WeaponSO : ScriptableObject
{
    [Header("Info")]
    [Tooltip("Name shown in the weapon hotbar")]
    [SerializeField] private string weaponName = "Weapon";

    [Header("Stats")]
    [Tooltip("Damage done to an enemy with each shot")]
    [SerializeField] private int damage = 1;
    [Tooltip("Shots per second")]
    [SerializeField] private float fireRate = 4f;
    [Tooltip("Automatic: keeps shooting while the button is held. Not automatic: one shot per click")]
    [SerializeField] private bool isAutomatic;
    [Tooltip("Max distance (m) a shot can reach")]
    [SerializeField] private float range = 100f;

    [Header("Zoom")]
    [Tooltip("Can the player zoom with this weapon (right mouse button held)?")]
    [SerializeField] private bool canZoom = true;
    [Tooltip("Camera field of view (degrees) when zoomed. The normal one is 40: a smaller value zooms in more")]
    [SerializeField] private float zoomFieldOfView = 30f;
    [Tooltip("Mouse sensitivity multiplier when zoomed: 1 = normal, 0.3 = much slower, for precise aiming")]
    [Range(0.05f, 1f)]
    [SerializeField] private float zoomSensitivity = 0.7f;
    [Tooltip("Scope: when zoomed, look through the weapon scope (vignette, first person view)")]
    [SerializeField] private bool useScope;

    [Header("Prefabs")]
    [Tooltip("Model held by the player (used in first and third person)")]
    [SerializeField] private WeaponModel modelPrefab;
    [Tooltip("Floating pickup created in the level when the player drops this weapon")]
    [SerializeField] private WeaponPickup pickupPrefab;

    [Header("First Person")]
    [Tooltip("Position and rotation of the weapon relative to the first person camera")]
    [SerializeField] private WeaponHoldPose firstPersonPose;

    [Header("Third Person")]
    [Tooltip("Pose when shooting, relative to the right shoulder and where the player aims")]
    [SerializeField] private WeaponHoldPose aimPose;
    [Tooltip("Pose when not shooting (guard), relative to the right shoulder and the body")]
    [SerializeField] private WeaponHoldPose guardPose;

    // Read-only properties: other scripts can read the data, but not change it.
    public string WeaponName => weaponName;
    public int Damage => damage;
    public float FireRate => fireRate;
    public bool IsAutomatic => isAutomatic;
    public float Range => range;
    public bool CanZoom => canZoom;
    public float ZoomFieldOfView => zoomFieldOfView;
    public float ZoomSensitivity => zoomSensitivity;
    public bool UseScope => useScope;
    public WeaponModel ModelPrefab => modelPrefab;
    public WeaponPickup PickupPrefab => pickupPrefab;
    public WeaponHoldPose FirstPersonPose => firstPersonPose;
    public WeaponHoldPose AimPose => aimPose;
    public WeaponHoldPose GuardPose => guardPose;
}
