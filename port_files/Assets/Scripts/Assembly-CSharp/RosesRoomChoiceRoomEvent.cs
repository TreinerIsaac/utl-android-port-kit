using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Grumpyface;
using UnityEngine;

public class RosesRoomChoiceRoomEvent : RoomEvent
{
	public enum ChoiceType
	{
		Any = 0,
		Abilities = 1,
		Characters = 2,
		Badges = 3
	}

	private static int numRemainingChoiceEvents;

	private static readonly Vector3[] choicePositions1 = new Vector3[1]
	{
		new Vector3(0f, 0.041f, 1.74f)
	};

	private static readonly Vector3[] choicePositions2 = new Vector3[2]
	{
		new Vector3(-2.92f, 0.041f, 0.14f),
		new Vector3(2.92f, 0.041f, 0.14f)
	};

	private static readonly Vector3[] choicePositions3 = new Vector3[3]
	{
		new Vector3(-5.84f, 0.041f, 0.14f),
		new Vector3(0f, 0.041f, 1.74f),
		new Vector3(5.84f, 0.041f, 0.14f)
	};

	private static readonly BundleAsset enterSound = new BundleAsset("sfx_common", "sfx_stage_rosesroom_enterchoiceroom");

	private static readonly BundleAsset highlightChoiceSound = new BundleAsset("sfx_common", "sfx_menus_generalbutton_press");

	private static readonly BundleAsset selectChoiceSound = new BundleAsset("sfx_common", "sfx_menus_charscreen_upgradeunlock");

	private const int defaultChoiceCount = 3;

	[Header("Settings")]
	public ChoiceType choiceType;

	public float positionInfluenceAmount = 1f;

	public float zoomFactor = 1.1f;

	public float partySpacing = 3f;

	public float partyPositionZ = -7.5f;

	public WeightedInt[] possibleChoiceCounts = new WeightedInt[3]
	{
		new WeightedInt(1, 0),
		new WeightedInt(2, 0),
		new WeightedInt(3, 100)
	};

	[Header("Prefabs")]
	public GameObject abilityDisplayPrefab;

	public GameObject abilityDisplayPopupPrefab;

	public GameObject characterDisplayPrefab;

	public GameObject characterDisplayPopupPrefab;

	public GameObject itemDisplayPrefab;

	public GameObject itemDisplayPopupPrefab;

	[Header("Ability Options")]
	public bool includeUpgradeAbilities;

	public bool includeTeamAbilities;

	public float postAbilityChoiceDelay = 1f;

	[Header("Badge Options")]
	public float postBadgeChoiceDelay = 1f;

	private Transform[] displayPositions;

	private ChoiceType finalChoiceType;

	private UIJoystickButtonGroup buttonGroup;

	private readonly List<TargetCursor> cursors = new List<TargetCursor>();

	private readonly List<AbilityDisplay> abilityDisplays = new List<AbilityDisplay>();

	private AbilityDisplayPopup abilityDisplayPopup;

	private AbilityDisplay selectedAbilityDisplay;

	private PlayerCharacterDefinition selectedAbilityCharacter;

	private IAbilityDefinition selectedAbility;

	private readonly List<PlayerCharacter> playerCharacters = new List<PlayerCharacter>();

	private readonly List<CharacterDisplay> characterDisplays = new List<CharacterDisplay>();

	private UIRosesRoomCharacterDisplayPopup characterDisplayPopup;

	private CharacterDisplay selectedCharacterDisplay;

	private PlayerCharacter selectedCharacter;

	private List<CharacterDisplay> selectedCharacterDisplays = new List<CharacterDisplay>();

	private List<PlayerCharacter> selectedCharacters = new List<PlayerCharacter>();

	private List<Coroutine> addToPartyRoutines = new List<Coroutine>();

	private readonly List<ItemDisplay> itemDisplays = new List<ItemDisplay>();

	private ItemDisplayPopup itemDisplayPopup;

	private ItemDisplay selectedItemDisplay;

	private ItemDefinition selectedItem;

	public override bool AllowCharacterScreen => true;

	protected override void Start()
	{
		base.Start();
		if (Application.isPlaying && !base.IsComplete)
		{
			numRemainingChoiceEvents++;
			AddPossibleCharactersAsync();
		}
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		if (Application.isPlaying)
		{
			EventMessenger.Instance.RemoveListener<InputChangedEvent>(HandleInputChangedEvent);
			if (buttonGroup != null)
			{
				buttonGroup.RemoveAllButtons();
			}
			for (int i = 0; i < abilityDisplays.Count; i++)
			{
				abilityDisplays[i].PointerDownDisplay -= AbilityDisplay_PointerDownDisplay;
			}
			for (int j = 0; j < playerCharacters.Count; j++)
			{
				playerCharacters[j].PointerDownCharacter -= Pc_PointerDownCharacter;
			}
			numRemainingChoiceEvents = 0;
		}
	}

	private void Update()
	{
		if (!InputHelper.IsController)
		{
			return;
		}
		switch (finalChoiceType)
		{
		case ChoiceType.Abilities:
			if (abilityDisplayPopup != null && UIJoystickButtonGroup.selectedGroup == abilityDisplayPopup.buttonGroup && InputHelper.GetControllerButtonDown("Back"))
			{
				abilityDisplayPopup.gameObject.SetActive(value: false);
				selectedAbilityDisplay = null;
			}
			break;
		case ChoiceType.Characters:
			if (characterDisplayPopup != null && UIJoystickButtonGroup.selectedGroup == characterDisplayPopup.buttonGroup && InputHelper.GetControllerButtonDown("Back"))
			{
				characterDisplayPopup.gameObject.SetActive(value: false);
				selectedCharacterDisplay = null;
			}
			break;
		case ChoiceType.Badges:
			if (itemDisplayPopup != null && UIJoystickButtonGroup.selectedGroup == itemDisplayPopup.buttonGroup && InputHelper.GetControllerButtonDown("Back"))
			{
				itemDisplayPopup.gameObject.SetActive(value: false);
				selectedItemDisplay = null;
			}
			break;
		}
	}

	protected override bool OnPreCheck(RoomWaypoint waypoint)
	{
		if (choiceType == ChoiceType.Characters && PlayerInfo.Instance.Party.Count == 4)
		{
			return false;
		}
		return base.OnPreCheck(waypoint);
	}

	protected override void OnInit()
	{
		base.OnInit();
		finalChoiceType = choiceType;
		if (finalChoiceType == ChoiceType.Any)
		{
			List<ChoiceType> list = new List<ChoiceType>
			{
				ChoiceType.Abilities,
				ChoiceType.Characters,
				ChoiceType.Badges
			};
			while (finalChoiceType == ChoiceType.Any)
			{
				int index = Random.Range(0, list.Count);
				finalChoiceType = list[index];
				list.RemoveAt(index);
				if (finalChoiceType == ChoiceType.Characters && PlayerInfo.Instance.Party.Count == 4)
				{
					finalChoiceType = ChoiceType.Any;
				}
			}
		}
		switch (finalChoiceType)
		{
		case ChoiceType.Abilities:
			InitForAbilities();
			break;
		case ChoiceType.Characters:
			InitForCharacters();
			break;
		case ChoiceType.Badges:
			InitForBadges();
			break;
		}
	}

	public override IEnumerator Enter()
	{
		UpdatePartyPositions();
		UTLAssetManager.Instance.PlayAudioEvent(enterSound);
		Transform prevFollowTarget = GameCamera.Instance.FollowTarget;
		Vector3 prevFollowOffset = GameCamera.Instance.FollowOffset;
		Room curRoom = GameController.Instance.curRoom;
		RoomWaypoint curRoomWaypoint = GameController.Instance.curRoomWaypoint;
		Vector3 followOffset = ((curRoomWaypoint != null && curRoomWaypoint.cameraOffsetOverride.isEnabled) ? curRoomWaypoint.cameraOffsetOverride.value : (curRoom.roomData.cameraOffsetOverride.isEnabled ? curRoom.roomData.cameraOffsetOverride.value : curRoom.roomMap.defaultCameraOffset));
		GameCamera.Instance.SetFollowTarget(curRoom.transform, followOffset);
		EventMessenger.Instance.Raise(new CameraZoomEvent(zoomFactor));
		for (int i = 0; i < displayPositions.Length; i++)
		{
			EventMessenger.Instance.Raise(new AddCameraInfluenceEvent(new CameraInfluence(displayPositions[i], positionInfluenceAmount)));
		}
		buttonGroup = base.gameObject.AddComponent<UIJoystickDynamicButtonGroup>();
		buttonGroup.selectorPrefab = ObjectPool.instance.GetPrefab("WorldSelector");
		switch (finalChoiceType)
		{
		case ChoiceType.Abilities:
			yield return StartCoroutine(EnterForAbilities());
			break;
		case ChoiceType.Characters:
			yield return StartCoroutine(EnterForCharacters());
			break;
		case ChoiceType.Badges:
			yield return StartCoroutine(EnterForBadges());
			break;
		}
		EventMessenger.Instance.Raise(new RemoveAllCameraInfluenceEvent());
		EventMessenger.Instance.Raise(new ResetCameraZoomEvent());
		yield return null;
		yield return new WaitUntil(() => GameCamera.Instance.IsAtTargetPosition);
		numRemainingChoiceEvents--;
		GameCamera.Instance.SetFollowTarget(prevFollowTarget, prevFollowOffset);
	}

	private void UpdatePartyPositions()
	{
		List<BaseCharacter> list = gameController.party.FindAll((BaseCharacter x) => !x.IsDead);
		Vector3 position = new Vector3(partySpacing * 0.5f * (float)(list.Count - 1) * ((gameController.curRoomWaypoint.side == Direction.East) ? (-1f) : 1f), 0f, partyPositionZ);
		Vector3 vector = new Vector3(partySpacing * ((gameController.curRoomWaypoint.side == Direction.East) ? 1f : (-1f)), 0f, 0f);
		for (int num = 0; num < list.Count; num++)
		{
			list[num].RunTo(base.Room.transform.TransformPoint(position));
			position += vector;
		}
	}

	private void SetUpDisplayPositions(int numChoices)
	{
		if (displayPositions != null)
		{
			for (int num = displayPositions.Length - 1; num >= 0; num--)
			{
				if (displayPositions[num] != null)
				{
					Object.Destroy(displayPositions[num].gameObject);
				}
			}
			displayPositions = null;
		}
		displayPositions = new Transform[numChoices];
		Vector3[] array = numChoices switch
		{
			2 => choicePositions2, 
			3 => choicePositions3, 
			_ => choicePositions1, 
		};
		for (int i = 0; i < numChoices; i++)
		{
			Transform transform = new GameObject("ChoicePosition" + (i + 1)).transform;
			transform.SetParent(base.Room.transform, worldPositionStays: true);
			transform.localPosition = array[i];
			displayPositions[i] = transform;
		}
	}

	private void HandleConfirmClick()
	{
		switch (finalChoiceType)
		{
		case ChoiceType.Abilities:
			HandleConfirmClickForAbilities();
			break;
		case ChoiceType.Characters:
			HandleConfirmClickForCharacters();
			break;
		case ChoiceType.Badges:
			HandleConfirmClickForBadges();
			break;
		}
	}

	private void InitForAbilities()
	{
		List<IAbilityDefinition> list = new List<IAbilityDefinition>();
		List<PlayerCharacterDefinition> list2 = new List<PlayerCharacterDefinition>();
		for (int i = 0; i < PlayerInfo.Instance.Characters.Count; i++)
		{
			PlayerCharacter2 playerCharacter = PlayerInfo.Instance.Characters[i];
			PlayerCharacterDefinition charDef = playerCharacter.PlayerCharacterDefinition;
			for (int j = 0; j < charDef.Abilities.Length; j++)
			{
				AbilityDefinition abilityDefinition = charDef.Abilities[j];
				if (abilityDefinition.AbilityCategory != AbilityCategory.Temporary && abilityDefinition.AbilityCategory != AbilityCategory.Replacement && abilityDefinition.AbilityCategory != AbilityCategory.Supplemental && (abilityDefinition.AbilityCategory != AbilityCategory.Upgrade || includeUpgradeAbilities) && !playerCharacter.HasAbilityUnlock(abilityDefinition.Uid))
				{
					list.Add(abilityDefinition);
					list2.Add(charDef);
				}
			}
			if (includeTeamAbilities)
			{
				List<TeamAbilityDefinition> allRecords = GameResources.Instance.teamAbilityDatabase.GetAllRecords((TeamAbilityDefinition x) => x.CharacterUid == charDef.Uid && !PlayerInfo.Instance.HasUnlockedTeamAbility(x.Uid) && RosesRoomGameManager.Instance.TeamAbilityPool.IsItemAvailable(x.Uid));
				if (allRecords.Count > 0)
				{
					list.AddRange(allRecords);
					list2.Add(charDef, allRecords.Count);
				}
			}
		}
		SetUpDisplayPositions(Mathf.Min(list.Count, GetWeightedChoiceCount()));
		while (list.Count > displayPositions.Length)
		{
			int index = Random.Range(0, list.Count);
			list.RemoveAt(index);
			list2.RemoveAt(index);
		}
		abilityDisplays.Clear();
		int num = Mathf.Min(list.Count, displayPositions.Length);
		for (int num2 = 0; num2 < num; num2++)
		{
			AbilityDisplay component = Object.Instantiate(abilityDisplayPrefab).GetComponent<AbilityDisplay>();
			component.transform.position = displayPositions[num2].position;
			component.Init(list2[num2], list[num2]);
			abilityDisplays.Add(component);
		}
		abilityDisplayPopup = Object.Instantiate(abilityDisplayPopupPrefab).GetComponent<AbilityDisplayPopup>();
		abilityDisplayPopup.transform.SetParent(GUICanvas.Instance.transform, worldPositionStays: false);
		abilityDisplayPopup.confirmButton.onClick.AddListener(HandleConfirmClick);
		abilityDisplayPopup.gameObject.SetActive(value: false);
	}

	private IEnumerator EnterForAbilities()
	{
		selectedAbilityDisplay = null;
		selectedAbility = null;
		UIJoystickButton uIJoystickButton = null;
		for (int i = 0; i < abilityDisplays.Count; i++)
		{
			AbilityDisplay abilityDisplay = abilityDisplays[i];
			UIJoystickButton joystickButton = abilityDisplay.JoystickButton;
			if (joystickButton != null)
			{
				buttonGroup.AddButton(joystickButton);
				abilityDisplay.PointerDownDisplay += AbilityDisplay_PointerDownDisplay;
				if (i == 0)
				{
					uIJoystickButton = joystickButton;
				}
			}
		}
		if (buttonGroup.buttons.Count > 0)
		{
			EventMessenger.Instance.AddListener<InputChangedEvent>(HandleInputChangedEvent);
			HandleInputChangedEvent(InputHelper.InputChanged);
			UIJoystickButtonGroup prevButtonGroup = UIJoystickButtonGroup.NextSelectedGroup;
			buttonGroup.ButtonSelectedActive += AbilityButtonGroup_ButtonSelectedActive;
			UIJoystickButtonGroup.selectedGroup = buttonGroup;
			buttonGroup.SelectedButton = ((uIJoystickButton != null) ? uIJoystickButton : buttonGroup.buttons[0]);
			yield return new WaitUntil(() => selectedAbilityCharacter != null && selectedAbility != null);
			EventMessenger.Instance.RemoveListener<InputChangedEvent>(HandleInputChangedEvent);
			UIJoystickButtonGroup.selectedGroup = prevButtonGroup;
		}
		while (cursors.Count > 0)
		{
			ObjectPool.PoolObject(cursors.Pop().gameObject);
		}
		while (buttonGroup.buttons.Count > 0)
		{
			UIJoystickButton lastItem = buttonGroup.buttons.GetLastItem();
			lastItem.GetComponent<AbilityDisplay>().PointerDownDisplay -= AbilityDisplay_PointerDownDisplay;
			buttonGroup.RemoveButton(lastItem);
		}
		buttonGroup.ButtonSelectedActive -= AbilityButtonGroup_ButtonSelectedActive;
		Object.Destroy(buttonGroup);
		buttonGroup = null;
		Object.Destroy(abilityDisplayPopup.gameObject);
		for (int num = abilityDisplays.Count - 1; num >= 0; num--)
		{
			if (abilityDisplays[num] != selectedAbilityDisplay)
			{
				AbilityDisplay abilityDisplay2 = abilityDisplays[num];
				ObjectPool.GetObject("RosesRoom_Item_Reward_Poof", abilityDisplay2.transform.position);
				Object.Destroy(abilityDisplay2.gameObject);
				abilityDisplays.RemoveAt(num);
			}
		}
		yield return new WaitForSeconds(postAbilityChoiceDelay);
		while (abilityDisplays.Count > 0)
		{
			Object.Destroy(abilityDisplays.Pop().gameObject);
		}
		if (!(selectedAbilityCharacter != null) || selectedAbility == null)
		{
			yield break;
		}
		PlayerCharacter2 playerCharacter = PlayerInfo.Instance.GetCharacter(selectedAbilityCharacter.Uid);
		if (selectedAbility is TeamAbilityDefinition teamAbilityDefinition)
		{
			PlayerInfo.Instance.UnlockTeamAbility(teamAbilityDefinition.Uid);
			NewUICanvas.Instance.abilityUnlock.Init(playerCharacter, teamAbilityDefinition);
			NewUICanvas.Instance.abilityUnlock.gameObject.SetActive(value: true);
			yield return new WaitWhile(() => NewUICanvas.Instance.abilityUnlock.gameObject.activeSelf);
			yield break;
		}
		AbilityDefinition abilityDefinition = (AbilityDefinition)selectedAbility;
		List<AbilityDefinition> abilitiesToUnlock = new List<AbilityDefinition> { abilityDefinition };
		for (int num2 = 0; num2 < playerCharacter.PlayerCharacterDefinition.Abilities.Length; num2++)
		{
			AbilityDefinition abilityDefinition2 = playerCharacter.PlayerCharacterDefinition.Abilities[num2];
			if (abilityDefinition2.AbilityCategory == AbilityCategory.Supplemental && abilityDefinition2.SupplementalForAbilityUid == abilityDefinition.Uid)
			{
				abilitiesToUnlock.Add(abilityDefinition2);
			}
		}
		while (abilitiesToUnlock.Count > 0)
		{
			AbilityDefinition abilityDefinition3 = abilitiesToUnlock.Shift();
			playerCharacter.UnlockAbility(abilityDefinition3.Uid);
			if (abilityDefinition3.AbilityCategory == AbilityCategory.Upgrade)
			{
				bool flag = false;
				List<CharacterUpgradeDefinition> allUpgrades = playerCharacter.PlayerCharacterDefinition.GetAllUpgrades();
				for (int num3 = 0; num3 < allUpgrades.Count; num3++)
				{
					CharacterUpgradeDefinition characterUpgradeDefinition = allUpgrades[num3];
					for (int num4 = 0; num4 < characterUpgradeDefinition.tiers.Length; num4++)
					{
						for (int num5 = 0; num5 < characterUpgradeDefinition.tiers[num4].onAcquiredEffects.Length; num5++)
						{
							if (characterUpgradeDefinition.tiers[num4].onAcquiredEffects[num5].ItemEffectType == ItemEffectType.UnlockAbility && characterUpgradeDefinition.tiers[num4].onAcquiredEffects[num5].ItemEffectData.intValue1 == abilityDefinition3.Uid)
							{
								playerCharacter.AddUpgrade(characterUpgradeDefinition, skipApplyingEffect: true);
								flag = true;
								break;
							}
						}
						if (flag)
						{
							break;
						}
					}
					if (flag)
					{
						break;
					}
				}
			}
			NewUICanvas.Instance.abilityUnlock.Init(playerCharacter, abilityDefinition3);
			NewUICanvas.Instance.abilityUnlock.gameObject.SetActive(value: true);
			yield return new WaitWhile(() => NewUICanvas.Instance.abilityUnlock.gameObject.activeSelf);
		}
	}

	private void AbilityDisplay_PointerDownDisplay(AbilityDisplay abilityDisplay)
	{
		buttonGroup.SelectedButton = abilityDisplay.JoystickButton;
		if (InputHelper.IsPointer)
		{
			AbilityButtonGroup_ButtonSelectedActive(buttonGroup.SelectedButton);
		}
	}

	private void AbilityButtonGroup_ButtonSelectedActive(UIJoystickButton button)
	{
		if (button == null)
		{
			return;
		}
		AbilityDisplay component = button.GetComponent<AbilityDisplay>();
		if (!(component == selectedAbilityDisplay))
		{
			if (selectedAbilityDisplay != null)
			{
				abilityDisplayPopup.gameObject.SetActive(value: false);
				selectedAbilityDisplay = null;
			}
			selectedAbilityDisplay = component;
			abilityDisplayPopup.Init(component.CharacterDefinition, component.AbilityDefinition);
			abilityDisplayPopup.gameObject.SetActive(value: true);
			UTLAssetManager.Instance.PlayAudioEvent(highlightChoiceSound);
		}
	}

	private void HandleConfirmClickForAbilities()
	{
		selectedAbilityCharacter = abilityDisplayPopup.CharacterDefinition;
		selectedAbility = abilityDisplayPopup.AbilityDefinition;
		abilityDisplayPopup.gameObject.SetActive(value: false);
		UTLAssetManager.Instance.PlayAudioEvent(selectChoiceSound);
	}

	private void HandleInputChangedForAbilities(InputChangedEvent evt)
	{
		for (int i = 0; i < abilityDisplays.Count; i++)
		{
			TargetCursor targetCursor = ObjectPool.GetObject<TargetCursor>("TargetCursor");
			targetCursor.SetCharacter(abilityDisplays[i], GUICanvas.Instance.canvas);
			cursors.Add(targetCursor);
		}
		abilityDisplayPopup.transform.SetAsLastSibling();
	}

	private async Task AddPossibleCharactersAsync()
	{
		if (choiceType == ChoiceType.Abilities || choiceType == ChoiceType.Badges)
		{
			return;
		}
		List<RosesRoomModeCharacterData> possibleCharacters = new List<RosesRoomModeCharacterData>(PlayerInfo.Instance.RosesRoomModeProgress.Characters);
		int i;
		for (i = 0; i < PlayerInfo.Instance.Characters.Count; i++)
		{
			int num = possibleCharacters.FindIndex((RosesRoomModeCharacterData x) => x.uid == PlayerInfo.Instance.Characters[i].CharacterDefinition.Uid);
			if (num > -1)
			{
				possibleCharacters.RemoveAt(num);
			}
		}
		int bonusChoices = (RosesRoomGameManager.Instance != null) ? RosesRoomGameManager.Instance.NumBonusCharacterChoices : 0;
		int maxNeeded = Mathf.Max(3, 1 + bonusChoices);
		while (possibleCharacters.Count > maxNeeded)
		{
			int removeIdx = Random.Range(0, possibleCharacters.Count);
			possibleCharacters.RemoveAt(removeIdx);
		}
		for (int i2 = 0; i2 < possibleCharacters.Count; i2++)
		{
			RosesRoomModeCharacterData rrCharacterData = possibleCharacters[i2];
			PlayerCharacter playerCharacter = await GameController.Instance.GetPlayerCharacterAsync(rrCharacterData.uid);
			playerCharacter.gameObject.SetActive(value: false);
			playerCharacter.LoadCostume(playerCharacter.PlayerCharacterDefinition.GetCostume(rrCharacterData.costumeUid));
			playerCharacters.Add(playerCharacter);
		}
	}

	private void InitForCharacters()
	{
		int i;
		for (i = 0; i < PlayerInfo.Instance.Party.Count; i++)
		{
			int num = playerCharacters.FindIndex((PlayerCharacter x) => x.characterUid == PlayerInfo.Instance.Party[i].CharacterDefinition.Uid);
			if (num > -1)
			{
				playerCharacters.RemoveAt(num);
			}
		}
		SetUpDisplayPositions(Mathf.Max(1 + RosesRoomGameManager.Instance.NumBonusCharacterChoices, Mathf.Min(playerCharacters.Count, GetWeightedChoiceCount())));
		while (playerCharacters.Count > displayPositions.Length)
		{
			int index = Random.Range(0, playerCharacters.Count);
			playerCharacters.RemoveAt(index);
		}
		for (int num2 = 0; num2 < playerCharacters.Count; num2++)
		{
			CharacterDisplay component = Object.Instantiate(characterDisplayPrefab).GetComponent<CharacterDisplay>();
			component.transform.position = displayPositions[num2].position;
			component.Init(playerCharacters[num2]);
			characterDisplays.Add(component);
			playerCharacters[num2].gameObject.SetActive(value: true);
		}
		characterDisplayPopup = Object.Instantiate(characterDisplayPopupPrefab).GetComponent<UIRosesRoomCharacterDisplayPopup>();
		characterDisplayPopup.transform.SetParent(GUICanvas.Instance.transform, worldPositionStays: false);
		characterDisplayPopup.confirmButton.onClick.AddListener(HandleConfirmClick);
		characterDisplayPopup.gameObject.SetActive(value: false);
	}

	private IEnumerator EnterForCharacters()
	{
		selectedCharacterDisplay = null;
		selectedCharacter = null;
		selectedCharacterDisplays.Clear();
		selectedCharacters.Clear();
		addToPartyRoutines.Clear();
		UIJoystickButton uIJoystickButton = null;
		for (int i = 0; i < playerCharacters.Count; i++)
		{
			PlayerCharacter playerCharacter = playerCharacters[i];
			UIJoystickButton joystickButton = playerCharacter.JoystickButton;
			if (joystickButton != null)
			{
				joystickButton.ignoreGroupSelector = false;
				joystickButton.overrideGroupSelectorOffset = true;
				joystickButton.groupSelectorOffset = new Vector3(0f, 3.25f, -0.25f);
				buttonGroup.AddButton(joystickButton);
				playerCharacter.PointerDownCharacter += Pc_PointerDownCharacter;
				if (i == 0)
				{
					uIJoystickButton = joystickButton;
				}
			}
		}
		if (buttonGroup.buttons.Count > 0)
		{
			int choicesRemaining = 1 + RosesRoomGameManager.Instance.NumBonusCharacterChoices;
			EventMessenger.Instance.AddListener<InputChangedEvent>(HandleInputChangedEvent);
			HandleInputChangedEvent(InputHelper.InputChanged);
			UIJoystickButtonGroup prevButtonGroup = UIJoystickButtonGroup.NextSelectedGroup;
			buttonGroup.ButtonSelectedActive += CharacterButtonGroup_ButtonSelectedActive;
			UIJoystickButtonGroup.selectedGroup = buttonGroup;
			buttonGroup.SelectedButton = ((uIJoystickButton != null) ? uIJoystickButton : buttonGroup.buttons[0]);
			while (choicesRemaining > 0 && buttonGroup.buttons.Count > 0)
			{
				yield return new WaitUntil(() => selectedCharacter != null);
				selectedCharacterDisplays.Add(selectedCharacterDisplay);
				selectedCharacters.Add(selectedCharacter);
				playerCharacters.Remove(selectedCharacter);
				RosesRoomGameManager.Instance.UseBonusCharacterChoice();
				choicesRemaining--;
				int num = characterDisplays.FindIndex((CharacterDisplay x) => x.Character == selectedCharacter);
				if (num > -1)
				{
					Object.Destroy(characterDisplays[num].gameObject);
					characterDisplays.RemoveAt(num);
				}
				HandleInputChangedEvent(InputHelper.InputChanged);
				UIJoystickButton uIJoystickButton2 = buttonGroup.buttons.Find((UIJoystickButton x) => x == selectedCharacter.JoystickButton);
				uIJoystickButton2.GetComponent<PlayerCharacter>().PointerDownCharacter -= Pc_PointerDownCharacter;
				uIJoystickButton2.ignoreGroupSelector = true;
				uIJoystickButton2.overrideGroupSelectorOffset = false;
				uIJoystickButton2.groupSelectorOffset = Vector3.zero;
				buttonGroup.RemoveButton(uIJoystickButton2);
				buttonGroup.SelectedIndex = 0;
				addToPartyRoutines.Add(StartCoroutine(AddCharacterToParty(selectedCharacter)));
				selectedCharacterDisplay = null;
				selectedCharacter = null;
			}
			EventMessenger.Instance.RemoveListener<InputChangedEvent>(HandleInputChangedEvent);
			UIJoystickButtonGroup.selectedGroup = prevButtonGroup;
		}
		for (int num2 = playerCharacters.Count - 1; num2 >= 0; num2--)
		{
			if (numRemainingChoiceEvents == 1)
			{
				gameController.UnloadPlayerCharacter(playerCharacters[num2].PlayerCharacterDefinition.Uid);
			}
			else
			{
				playerCharacters[num2].gameObject.SetActive(value: false);
			}
			playerCharacters.RemoveAt(num2);
		}
		while (cursors.Count > 0)
		{
			ObjectPool.PoolObject(cursors.Pop().gameObject);
		}
		while (buttonGroup.buttons.Count > 0)
		{
			UIJoystickButton lastItem = buttonGroup.buttons.GetLastItem();
			lastItem.GetComponent<PlayerCharacter>().PointerDownCharacter -= Pc_PointerDownCharacter;
			lastItem.ignoreGroupSelector = true;
			lastItem.overrideGroupSelectorOffset = false;
			lastItem.groupSelectorOffset = Vector3.zero;
			buttonGroup.RemoveButton(lastItem);
		}
		buttonGroup.ButtonSelectedActive -= CharacterButtonGroup_ButtonSelectedActive;
		Object.Destroy(buttonGroup);
		buttonGroup = null;
		Object.Destroy(characterDisplayPopup.gameObject);
		while (characterDisplays.Count > 0)
		{
			CharacterDisplay characterDisplay = characterDisplays.Pop();
			if (!selectedCharacterDisplays.Contains(characterDisplay))
			{
				ObjectPool.GetObject("RosesRoom_Item_Reward_Poof", characterDisplay.transform.position);
			}
			Object.Destroy(characterDisplay.gameObject);
		}
		yield return new WaitWhile(() => addToPartyRoutines.Count > 0);
	}

	private IEnumerator AddCharacterToParty(PlayerCharacter playerCharacter)
	{
		RosesRoomModeCharacterData rosesRoomModeCharacterData = PlayerInfo.Instance.PrimaryPlayerData.rosesRoomModeProgress.chars.Find((RosesRoomModeCharacterData x) => x.uid == playerCharacter.PlayerCharacterDefinition.Uid);
		PlayerCharacterData playerCharacterData = new PlayerCharacterData(new CharacterData
		{
			uid = playerCharacter.PlayerCharacterDefinition.Uid,
			xp = rosesRoomModeCharacterData.rp,
			level = rosesRoomModeCharacterData.rank,
			currentHitPoints = playerCharacter.PlayerCharacterDefinition.MaxHitPointsStat,
			abilityUnlocks = new List<int>(playerCharacter.PlayerCharacterDefinition.RosesRoomData.AddedLoadout.Abilities)
		});
		playerCharacterData.upgrades = new List<CharacterUpgradeData>(playerCharacter.PlayerCharacterDefinition.RosesRoomData.AddedLoadout.Upgrades);
		playerCharacterData.badgeSlots = playerCharacter.PlayerCharacterDefinition.RosesRoomData.AddedLoadout.BadgeSlots;
		if (playerCharacterData.badgeSlots.slot1 > -1)
		{
			PlayerInfo.Instance.Inventory.AddItem(playerCharacterData.badgeSlots.slot1, 1);
		}
		if (playerCharacterData.badgeSlots.slot2 > -1)
		{
			PlayerInfo.Instance.Inventory.AddItem(playerCharacterData.badgeSlots.slot2, 1);
		}
		playerCharacterData.costumeUid = rosesRoomModeCharacterData.costumeUid;
		playerCharacterData.costumePerkUid = rosesRoomModeCharacterData.costumePerkUid;
		playerCharacterData.costumePerk2Uid = rosesRoomModeCharacterData.costumePerk2Uid;
		PlayerInfo.Instance.AddCharacter(playerCharacterData);
		PlayerInfo.Instance.AddToParty(playerCharacter.PlayerCharacterDefinition.Uid, lockInParty: false, resetPositions: false);
		UTLAssetManager.Instance.PlayAudioEvent(playerCharacter.PlayerCharacterDefinition.RosesRoomData.CharacterChosenVO);
		PlayerCharacter2 lastItem = PlayerInfo.Instance.Party.GetLastItem();
		lastItem.Stats.MaxHealthStat.BaseValue = playerCharacter.PlayerCharacterDefinition.RosesRoomData.AddedLoadout.MaxHitPointsStat;
		lastItem.Stats.AttackStat.BaseValue = playerCharacter.PlayerCharacterDefinition.RosesRoomData.AddedLoadout.AttackStat;
		lastItem.Stats.DefenseStat.BaseValue = playerCharacter.PlayerCharacterDefinition.RosesRoomData.AddedLoadout.DefenseStat;
		lastItem.Stats.LuckStat.BaseValue = playerCharacter.PlayerCharacterDefinition.RosesRoomData.AddedLoadout.LuckStat;
		lastItem.Stats.MaxArmorStat.BaseValue = playerCharacter.PlayerCharacterDefinition.RosesRoomData.AddedLoadout.MaxArmorPacks * GameModeManager.Instance.ActiveGameSettings.armorAmountPerArmorPack;
		for (int num = 1; num < lastItem.Level; num++)
		{
			CharacterLevelData characterLevelData = lastItem.LevelTable.LevelDatas[num];
			lastItem.Stats.MaxHealthStat.BaseValue += characterLevelData.HitPointsBonus;
			lastItem.Stats.AttackStat.BaseValue += characterLevelData.AttackBonus;
			lastItem.Stats.DefenseStat.BaseValue += characterLevelData.DefenseBonus;
			lastItem.Stats.LuckStat.BaseValue += characterLevelData.LuckBonus;
		}
		RosesRoomModeDefinition mode = RosesRoomGameManager.Instance.Mode;
		for (int num2 = 0; num2 < PlayerInfo.Instance.RosesRoomModeProgress.Rewards.Length; num2++)
		{
			RosesRoomRankReward rewardById = mode.RankTable.GetRewardById(PlayerInfo.Instance.RosesRoomModeProgress.Rewards[num2]);
			if (rewardById == null)
			{
				continue;
			}
			if (rewardById.Type == RosesRoomRankRewardType.PartyStatBonus)
			{
				switch ((CharacterStatType)rewardById.IntValue1)
				{
				case CharacterStatType.HitPoints:
					lastItem.Stats.MaxHealthStat.BaseValue += (int)rewardById.FloatValue1;
					break;
				case CharacterStatType.Attack:
					lastItem.Stats.AttackStat.BaseValue += (int)rewardById.FloatValue1;
					break;
				case CharacterStatType.Defense:
					lastItem.Stats.DefenseStat.BaseValue += (int)rewardById.FloatValue1;
					break;
				case CharacterStatType.Luck:
					lastItem.Stats.LuckStat.BaseValue += (int)rewardById.FloatValue1;
					break;
				}
			}
			else if (rewardById.Type == RosesRoomRankRewardType.BadgeSlotUnlock && !rewardById.BoolValue1)
			{
				lastItem.BadgeSlots.UnlockSlot(2);
			}
		}
		lastItem.CurrentHitPoints = lastItem.MaxHitPoints;
		playerCharacter.characterAnimator.Play(playerCharacter.healedOutOfBattleAnim, clearQueue: true);
		playerCharacter.characterAnimator.AddToQueue(playerCharacter.GetIdleAnimation());
		yield return new WaitWhile(() => playerCharacter.characterAnimator.IsPlaying(playerCharacter.healedOutOfBattleAnim));
		UpdatePartyPositions();
		addToPartyRoutines.Shift();
	}

	private void Pc_PointerDownCharacter(BaseCharacter character)
	{
		buttonGroup.SelectedButton = character.JoystickButton;
		if (InputHelper.IsPointer)
		{
			CharacterButtonGroup_ButtonSelectedActive(buttonGroup.SelectedButton);
		}
	}

	private void CharacterButtonGroup_ButtonSelectedActive(UIJoystickButton button)
	{
		if (button == null)
		{
			return;
		}
		BaseCharacter character = button.GetComponent<BaseCharacter>();
		if (!(selectedCharacterDisplay != null) || !(character == selectedCharacterDisplay.Character))
		{
			if (selectedCharacterDisplay != null)
			{
				characterDisplayPopup.gameObject.SetActive(value: false);
				selectedCharacterDisplay = null;
			}
			selectedCharacterDisplay = characterDisplays.Find((CharacterDisplay x) => x.Character == character);
			characterDisplayPopup.Init(selectedCharacterDisplay.Character.PlayerCharacterDefinition);
			characterDisplayPopup.gameObject.SetActive(value: true);
			UTLAssetManager.Instance.PlayAudioEvent(highlightChoiceSound);
		}
	}

	private void HandleConfirmClickForCharacters()
	{
		selectedCharacter = selectedCharacterDisplay.Character;
		characterDisplayPopup.gameObject.SetActive(value: false);
		UTLAssetManager.Instance.PlayAudioEvent(selectChoiceSound);
	}

	private void HandleInputChangedForCharacters(InputChangedEvent evt)
	{
		for (int i = 0; i < playerCharacters.Count; i++)
		{
			TargetCursor targetCursor = ObjectPool.GetObject<TargetCursor>("TargetCursor");
			targetCursor.SetCharacter(playerCharacters[i], GUICanvas.Instance.canvas);
			cursors.Add(targetCursor);
		}
		characterDisplayPopup.transform.SetAsLastSibling();
	}

	private void InitForBadges()
	{
		List<ItemDefinition> list = GameResources.Instance.itemDatabase.GetAllBadges().FindAll((ItemDefinition x) => !PlayerInfo.Instance.Inventory.HasItem(x.Uid) && RosesRoomGameManager.Instance.BadgePool.IsItemAvailable(x.Uid));
		SetUpDisplayPositions(Mathf.Min(list.Count, GetWeightedChoiceCount()));
		while (list.Count > displayPositions.Length)
		{
			int index = Random.Range(0, list.Count);
			list.RemoveAt(index);
		}
		itemDisplays.Clear();
		int num = Mathf.Min(list.Count, displayPositions.Length);
		for (int num2 = 0; num2 < num; num2++)
		{
			ItemDisplay component = Object.Instantiate(itemDisplayPrefab).GetComponent<ItemDisplay>();
			component.transform.position = displayPositions[num2].position;
			component.Init(list[num2]);
			itemDisplays.Add(component);
		}
		itemDisplayPopup = Object.Instantiate(itemDisplayPopupPrefab).GetComponent<ItemDisplayPopup>();
		itemDisplayPopup.transform.SetParent(GUICanvas.Instance.transform, worldPositionStays: false);
		itemDisplayPopup.confirmButton.onClick.AddListener(HandleConfirmClick);
		itemDisplayPopup.gameObject.SetActive(value: false);
	}

	private IEnumerator EnterForBadges()
	{
		selectedItemDisplay = null;
		selectedItem = null;
		UIJoystickButton uIJoystickButton = null;
		for (int i = 0; i < itemDisplays.Count; i++)
		{
			ItemDisplay itemDisplay = itemDisplays[i];
			UIJoystickButton joystickButton = itemDisplay.JoystickButton;
			if (joystickButton != null)
			{
				buttonGroup.AddButton(joystickButton);
				itemDisplay.PointerDownDisplay += ItemDisplay_PointerDownDisplay;
				if (i == 0)
				{
					uIJoystickButton = joystickButton;
				}
			}
		}
		if (buttonGroup.buttons.Count > 0)
		{
			EventMessenger.Instance.AddListener<InputChangedEvent>(HandleInputChangedEvent);
			HandleInputChangedEvent(InputHelper.InputChanged);
			UIJoystickButtonGroup prevButtonGroup = UIJoystickButtonGroup.NextSelectedGroup;
			buttonGroup.ButtonSelectedActive += BadgeButtonGroup_ButtonSelectedActive;
			UIJoystickButtonGroup.selectedGroup = buttonGroup;
			buttonGroup.SelectedButton = ((uIJoystickButton != null) ? uIJoystickButton : buttonGroup.buttons[0]);
			yield return new WaitUntil(() => selectedItem != null);
			EventMessenger.Instance.RemoveListener<InputChangedEvent>(HandleInputChangedEvent);
			UIJoystickButtonGroup.selectedGroup = prevButtonGroup;
		}
		while (cursors.Count > 0)
		{
			ObjectPool.PoolObject(cursors.Pop().gameObject);
		}
		while (buttonGroup.buttons.Count > 0)
		{
			UIJoystickButton lastItem = buttonGroup.buttons.GetLastItem();
			lastItem.GetComponent<ItemDisplay>().PointerDownDisplay -= ItemDisplay_PointerDownDisplay;
			buttonGroup.RemoveButton(lastItem);
		}
		buttonGroup.ButtonSelectedActive -= BadgeButtonGroup_ButtonSelectedActive;
		Object.Destroy(buttonGroup);
		buttonGroup = null;
		Object.Destroy(itemDisplayPopup.gameObject);
		for (int num = itemDisplays.Count - 1; num >= 0; num--)
		{
			if (itemDisplays[num] != selectedItemDisplay)
			{
				ItemDisplay itemDisplay2 = itemDisplays[num];
				ObjectPool.GetObject("RosesRoom_Item_Reward_Poof", itemDisplay2.transform.position);
				Object.Destroy(itemDisplay2.gameObject);
				itemDisplays.RemoveAt(num);
			}
		}
		yield return new WaitForSeconds(postBadgeChoiceDelay);
		while (itemDisplays.Count > 0)
		{
			Object.Destroy(itemDisplays.Pop().gameObject);
		}
		if (!(selectedItem != null))
		{
			yield break;
		}
		PlayerInfo.Instance.Inventory.AddItem(selectedItem, 1);
		UIRosesRoomQuickEquip quickEquip = null;
		yield return LoadPopup().AsIEnumerator();
		if (quickEquip != null)
		{
			quickEquip.Init((BadgeDefinition)selectedItem);
			quickEquip.transform.SetParent(NewUICanvas.Instance.transform, worldPositionStays: false);
			quickEquip.transform.SetAsFirstSibling();
			quickEquip.gameObject.SetActive(value: true);
			yield return new WaitWhile(() => quickEquip.gameObject.activeSelf);
			Object.Destroy(quickEquip.gameObject);
		}
		async Task LoadPopup()
		{
			quickEquip = (await UTLAssetManager.Instance.GetPrefabInstantiatedAsync(new BundleAsset("stage_common", "UIRosesRoomQuickEquip"))).GetComponent<UIRosesRoomQuickEquip>();
			quickEquip.gameObject.SetActive(value: false);
		}
	}

	private void ItemDisplay_PointerDownDisplay(ItemDisplay itemDisplay)
	{
		buttonGroup.SelectedButton = itemDisplay.JoystickButton;
		if (InputHelper.IsPointer)
		{
			BadgeButtonGroup_ButtonSelectedActive(buttonGroup.SelectedButton);
		}
	}

	private void BadgeButtonGroup_ButtonSelectedActive(UIJoystickButton button)
	{
		if (button == null)
		{
			return;
		}
		ItemDisplay component = button.GetComponent<ItemDisplay>();
		if (!(component == selectedItemDisplay))
		{
			if (selectedItemDisplay != null)
			{
				itemDisplayPopup.gameObject.SetActive(value: false);
				selectedItemDisplay = null;
			}
			selectedItemDisplay = component;
			itemDisplayPopup.Init(component.ItemDefinition);
			itemDisplayPopup.gameObject.SetActive(value: true);
			UTLAssetManager.Instance.PlayAudioEvent(highlightChoiceSound);
		}
	}

	private void HandleConfirmClickForBadges()
	{
		selectedItem = itemDisplayPopup.ItemDefinition;
		itemDisplayPopup.gameObject.SetActive(value: false);
		UTLAssetManager.Instance.PlayAudioEvent(selectChoiceSound);
	}

	private void HandleInputChangedForBadges(InputChangedEvent evt)
	{
		for (int i = 0; i < itemDisplays.Count; i++)
		{
			TargetCursor targetCursor = ObjectPool.GetObject<TargetCursor>("TargetCursor");
			targetCursor.SetCharacter(itemDisplays[i], GUICanvas.Instance.canvas);
			cursors.Add(targetCursor);
		}
		itemDisplayPopup.transform.SetAsLastSibling();
	}

	private int GetWeightedChoiceCount()
	{
		int num = 0;
		for (int i = 0; i < possibleChoiceCounts.Length; i++)
		{
			num += possibleChoiceCounts[i].weight;
		}
		float num2 = Random.Range(0, num);
		float num3 = 0f;
		for (int j = 0; j < possibleChoiceCounts.Length; j++)
		{
			if (possibleChoiceCounts[j].weight != 0)
			{
				num3 += (float)possibleChoiceCounts[j].weight;
				if (num2 <= num3)
				{
					return Mathf.Min(possibleChoiceCounts[j].value, 3);
				}
			}
		}
		return 3;
	}

	private void HandleInputChangedEvent(InputChangedEvent evt)
	{
		while (cursors.Count > 0)
		{
			ObjectPool.PoolObject(cursors.Pop().gameObject);
		}
		if (!InputHelper.IsController)
		{
			switch (finalChoiceType)
			{
			case ChoiceType.Abilities:
				HandleInputChangedForAbilities(evt);
				break;
			case ChoiceType.Characters:
				HandleInputChangedForCharacters(evt);
				break;
			case ChoiceType.Badges:
				HandleInputChangedForBadges(evt);
				break;
			}
		}
	}
}
