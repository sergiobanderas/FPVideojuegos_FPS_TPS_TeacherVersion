using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the weapon slots at the bottom right of the screen, like the Fortnite hotbar:
/// one box per slot with the key number and the weapon name, and the selected slot highlighted.
///
/// It creates the boxes from a template (a hidden slot), as many as WeaponInventory.MaxWeapons,
/// and it updates them only when the inventory tells us that something changed (InventoryChanged event).
/// </summary>
public class WeaponHotbar : MonoBehaviour
{
    [Tooltip("The player's inventory")]
    [SerializeField] private WeaponInventory inventory;
    [Tooltip("Hidden slot used as a template: an Image with a Text child")]
    [SerializeField] private Image slotTemplate;

    [Header("Colours")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.75f, 0.3f, 0.9f);
    [SerializeField] private Color normalColor = new Color(0f, 0f, 0f, 0.5f);
    [SerializeField] private Color emptyColor = new Color(0f, 0f, 0f, 0.25f);

    private readonly List<Image> slotImages = new List<Image>();
    private readonly List<Text> slotTexts = new List<Text>();

    private void Awake()
    {
        // One copy of the template per slot. The Horizontal Layout Group of this object puts them in a row.
        for (int i = 0; i < inventory.MaxWeapons; i++)
        {
            Image slot = Instantiate(slotTemplate, transform);
            slot.gameObject.SetActive(true);
            slotImages.Add(slot);
            slotTexts.Add(slot.GetComponentInChildren<Text>());
        }

        slotTemplate.gameObject.SetActive(false);
    }

    // Subscribe in OnEnable and unsubscribe in OnDisable: a destroyed object must not keep receiving events.
    private void OnEnable()
    {
        inventory.InventoryChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        inventory.InventoryChanged -= Refresh;
    }

    private void Refresh()
    {
        for (int i = 0; i < slotImages.Count; i++)
        {
            WeaponSO weapon = inventory.GetWeapon(i);
            bool isSelected = weapon != null && i == inventory.CurrentIndex;

            // "1  Pistol", or only "2" when the slot is empty.
            slotTexts[i].text = weapon != null ? (i + 1) + "  " + weapon.WeaponName : (i + 1).ToString();

            if (isSelected)
            {
                slotImages[i].color = selectedColor;
            }
            else
            {
                slotImages[i].color = weapon != null ? normalColor : emptyColor;
            }
        }
    }
}
