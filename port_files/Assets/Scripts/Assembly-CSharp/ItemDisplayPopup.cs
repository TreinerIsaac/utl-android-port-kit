using Grumpyface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemDisplayPopup : MonoBehaviour
{
	public Image iconImage;

	public TextMeshProUGUI itemNameText;

	public TextMeshProUGUI itemDescriptionText;

	public Button confirmButton;

	public UIJoystickButtonGroup buttonGroup;

	private UIJoystickButtonGroup prevButtonGroup;

	public ItemDefinition ItemDefinition { get; private set; }

	private void Awake()
	{
		Refresh();
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
	}

	private void OnEnable()
	{
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
	}

	public void Init(ItemDefinition itemDefinition)
	{
		ItemDefinition = itemDefinition;
		Refresh();
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
	}

	private void Refresh()
	{
		if (ItemDefinition != null)
		{
			if (ItemDefinition is BadgeDefinition badgeDefinition)
			{
				UTLAssetManager.Instance.LoadSpriteForImage(badgeDefinition.guiSpriteAsset, "GUI_SpriteAtlas", iconImage);
				itemDescriptionText.text = UTLParseHelper.GetBadgeDescriptionText(badgeDefinition);
			}
			else
			{
				UTLAssetManager.Instance.LoadSpriteForImage(ItemDefinition.guiSpriteAsset, "GUI_SpriteAtlas", iconImage);
				itemDescriptionText.text = ItemDefinition.itemDescription.GetTranslation();
			}
			itemNameText.text = ItemDefinition.itemName.GetTranslation();
		}
		else
		{
			iconImage.enabled = false;
			itemNameText.text = "n/a";
			itemDescriptionText.text = "n/a";
		}
	}
}
