using Grumpyface;
using UnityEngine;
using UnityEngine.UI;

public class UIGeorgeScreenBlueprintsPanelSlot : MonoBehaviour
{
	public Animator animator;

	public UIJoystickButton joystickButton;

	public Button button;

	public Image icon;

	public Image checkmark;

	public Material grayscaleMat;

	public ItemData BlueprintItem { get; private set; }

	private void Start()
	{
		Refresh();
	}

	public void Init(ItemData blueprintItem)
	{
		BlueprintItem = blueprintItem;
		Refresh();
	}

	private void Refresh()
	{
		if (BlueprintItem != null)
		{
			BlueprintDefinition obj = (BlueprintDefinition)BlueprintItem.itemDef;
			UTLAssetManager.Instance.LoadSpriteForImage(BlueprintItem.itemDef.guiSpriteAsset, "GUI_SpriteAtlas", icon);
			icon.enabled = true;
			icon.color = Color.white;
			if (icon.sprite != null && (icon.sprite.texture == null || icon.sprite.texture.width <= 4))
			{
				Sprite rescued = UTLAndroidPort.AndroidTouchAndInputBridge.LoadRestoredSprite(icon.sprite.name);
				if (rescued != null) icon.sprite = rescued;
			}
			if (obj.IsMultiUse || BlueprintItem.itemCount > 0)
			{
				icon.material = null;
				checkmark.enabled = false;
				animator.enabled = true;
			}
			else
			{
				if (grayscaleMat != null) UTLAssetManager.FixMaterialShaderPublic(grayscaleMat);
				icon.material = grayscaleMat;
				checkmark.enabled = true;
				animator.enabled = false;
			}
		}
		else
		{
			icon.enabled = false;
			checkmark.enabled = false;
			animator.enabled = false;
		}
	}
}
