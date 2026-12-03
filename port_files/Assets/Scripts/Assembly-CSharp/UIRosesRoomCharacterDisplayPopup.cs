using Grumpyface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIRosesRoomCharacterDisplayPopup : MonoBehaviour
{
	public Image headImage;

	public TextMeshProUGUI rankText;

	public TextMeshProUGUI headerText;

	public RectTransform abilitiesParent;

	public UIAbilityDisplay abilityDisplayPrototype;

	public Button confirmButton;

	public UIJoystickButtonGroup buttonGroup;

	private EasyPool<UIAbilityDisplay> abilityDisplayPool;

	private UIJoystickButtonGroup prevButtonGroup;

	public PlayerCharacterDefinition CharacterDefinition { get; private set; }

	private void Awake()
	{
		abilityDisplayPool = new EasyPool<UIAbilityDisplay>(abilityDisplayPrototype, 2, abilitiesParent);
		Refresh();
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
	}

	private void OnEnable()
	{
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
	}

	public void Init(PlayerCharacterDefinition characterDefinition)
	{
		CharacterDefinition = characterDefinition;
		Refresh();
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
	}

	private void Refresh()
	{
		abilityDisplayPool.ReturnAllActiveItems();
		if (CharacterDefinition != null)
		{
			UTLAssetManager.Instance.LoadSpriteForImage(CharacterDefinition.GuiCharacterBoxPortrait, "GUI_SpriteAtlas", headImage);
			rankText.text = string.Format(Localization.Translations.RR_RANK, PlayerInfo.Instance.RosesRoomModeProgress.Characters.Find((RosesRoomModeCharacterData x) => x.uid == CharacterDefinition.Uid).rank);
			headerText.text = string.Format(Localization.Translations.RR_ADDTOPARTY, CharacterDefinition.CharacterName.GetTranslation());
			for (int num = 0; num < CharacterDefinition.RosesRoomData.AddedLoadout.Abilities.Length; num++)
			{
				AbilityDefinition abilityDefinition = CharacterDefinition.GetAbilityDefinition(CharacterDefinition.RosesRoomData.AddedLoadout.Abilities[num]);
				UIAbilityDisplay itemFromPool = abilityDisplayPool.GetItemFromPool();
				itemFromPool.transform.SetParent(abilitiesParent, worldPositionStays: false);
				itemFromPool.Init(abilityDefinition, CharacterDefinition);
			}
		}
		else
		{
			headImage.enabled = false;
		}
	}
}
