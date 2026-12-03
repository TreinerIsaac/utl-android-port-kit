using Grumpyface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AbilityDisplayPopup : MonoBehaviour
{
	public Image baseImage;

	public Image iconImage;

	public Image starImage;

	public Image headImage;

	public TextMeshProUGUI abilityNameText;

	public TextMeshProUGUI abilityDescriptionText;

	public Button confirmButton;

	[Header("Sprites")]
	public Sprite yellowStarSprite;

	public Sprite purpleStarSprite;

	public UIJoystickButtonGroup buttonGroup;

	private UIJoystickButtonGroup prevButtonGroup;

	public PlayerCharacterDefinition CharacterDefinition { get; private set; }

	public IAbilityDefinition AbilityDefinition { get; private set; }

	private void Awake()
	{
		Refresh();
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
	}

	private void OnEnable()
	{
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
	}

	public void Init(PlayerCharacterDefinition characterDefinition, IAbilityDefinition abilityDefinition)
	{
		CharacterDefinition = characterDefinition;
		AbilityDefinition = abilityDefinition;
		Refresh();
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
	}

	private void Refresh()
	{
		if (CharacterDefinition != null)
		{
			starImage.enabled = true;
			if (AbilityDefinition is AbilityDefinition)
			{
				UTLAssetManager.Instance.LoadSpriteForImage(CharacterDefinition.GuiAbilityBacking, "GUI_SpriteAtlas", baseImage);
				starImage.sprite = yellowStarSprite;
			}
			else
			{
				starImage.sprite = purpleStarSprite;
				baseImage.enabled = false;
			}
			UTLAssetManager.Instance.LoadSpriteForImage(CharacterDefinition.GuiCharacterBoxPortrait, "GUI_SpriteAtlas", headImage);
		}
		else
		{
			baseImage.enabled = false;
			starImage.enabled = false;
			headImage.enabled = false;
		}
		if (AbilityDefinition != null)
		{
			UTLAssetManager.Instance.LoadSpriteForImage(AbilityDefinition.AbilityIcon, "GUI_SpriteAtlas", iconImage);
			if (AbilityDefinition is TeamAbilityDefinition)
			{
				abilityNameText.text = Localization.Translations.LEVEL_UP_RM_TEAMWORK_ABILITY + ": " + AbilityDefinition.AbilityName.GetTranslation();
			}
			else
			{
				abilityNameText.text = AbilityDefinition.AbilityName.GetTranslation();
			}
			UTLParseHelper.SetAbilityDescriptionText(CharacterDefinition, AbilityDefinition, abilityDescriptionText);
		}
		else
		{
			iconImage.enabled = false;
			abilityNameText.text = "n/a";
			abilityDescriptionText.text = "n/a";
		}
	}
}
