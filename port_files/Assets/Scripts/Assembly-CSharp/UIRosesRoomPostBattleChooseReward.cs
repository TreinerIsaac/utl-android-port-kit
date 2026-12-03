using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Grumpyface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIRosesRoomPostBattleChooseReward : MonoBehaviour
{
	public Image backing;

	public Button backingButton;

	public Transform popupParent;

	public Animator popupAnimator;

	public TextMeshProUGUI headerText;

	public HorizontalLayoutGroup rewardsContainer;

	public UIRosesRoomPostBattleRewardPanel rewardPanelPrototype;

	[Header("Info Box")]
	public UIRosesRoomCharacterUpgradeIcon upgradeIcon;

	public TextMeshProUGUI upgradeNameText;

	public TextMeshProUGUI upgradeDescriptionText;

	public Button confirmButton;

	[Header("Reroll & Currency")]
	public Button rerollButton;

	public TextMeshProUGUI rerollCurrencyText;

	public TextMeshProUGUI currencyText;

	[Header("Button Groups")]
	public UIJoystickButtonGroup rewardsButtonGroup;

	public UIJoystickButtonGroup rerollButtonGroup;

	public UIJoystickButtonGroup descriptionButtonGroup;

	[Header("Audio")]
	public AudioClip musicClip;

	[Header("Settings")]
	public float rewardPanelStaggerDelay = 0.1f;

	public bool canSkip;

	[Header("Audio")]
	public DelayedAudioEvent introSound;

	public DelayedAudioEvent highlightRewardSound;

	public DelayedAudioEvent selectRewardSound;

	public DelayedAudioEvent rerollSound;

	private Dictionary<int, List<CharacterUpgradePair>> possibleUpgrades = new Dictionary<int, List<CharacterUpgradePair>>();

	private int totalPossibleUpgrades;

	private EasyPool<UIRosesRoomPostBattleRewardPanel> rewardPanelPool;

	private UIRosesRoomPostBattleRewardPanel selectedRewardPanel;

	private UIJoystickButtonGroup prevButtonGroup;

	public bool IsOpening { get; private set; }

	public bool IsClosing { get; private set; }

	private void Awake()
	{
		InitUpgradePanel(null);
		if (rewardPanelPool == null)
		{
			rewardPanelPool = new EasyPool<UIRosesRoomPostBattleRewardPanel>(rewardPanelPrototype, 3);
		}
	}

	private void OnEnable()
	{
		prevButtonGroup = UIJoystickButtonGroup.NextSelectedGroup;
		UIJoystickButtonGroup.selectedGroup = null;
		PlayerInfo.Instance.Inventory.LightBitsUpdated += Inventory_LightBitsUpdated;
		RefreshRerollCost();
		BuildPossibleUpgradesCollection();
		RollRewards();
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
		StartCoroutine(OpenSequence());
	}

	private void OnDisable()
	{
		if (PlayerInfo.Instance != null)
		{
			PlayerInfo.Instance.Inventory.LightBitsUpdated -= Inventory_LightBitsUpdated;
		}
		backingButton.onClick.RemoveListener(HandleBackingButtonClick);
		rerollButton.onClick.RemoveListener(HandleRerollButtonClick);
		confirmButton.onClick.RemoveListener(HandleConfirmButtonClick);
		rewardsButtonGroup.ButtonSelectedActive -= ButtonGroup_ButtonSelectedActive;
		rewardsButtonGroup.RemoveAllButtons();
		rewardsButtonGroup.SelectedIndex = -1;
		while (rewardPanelPool.ActiveItems.Count > 0)
		{
			rewardPanelPool.ActiveItems.GetLastItem().Clicked -= RewardPanel_Clicked;
			rewardPanelPool.ReturnItemToPool(rewardPanelPool.ActiveItems.GetLastItem());
		}
		EventMessenger.Instance.RemoveListener<InputChangedEvent>(HandleInputChangedEvent);
		InitUpgradePanel(null);
		UIJoystickButtonGroup.selectedGroup = prevButtonGroup;
		prevButtonGroup = null;
		IsOpening = false;
		IsClosing = false;
	}

	private void Update()
	{
		if (InputHelper.IsController && InputHelper.GetButtonDown("Back"))
		{
			if (UIJoystickButtonGroup.selectedGroup == rerollButtonGroup || UIJoystickButtonGroup.selectedGroup == descriptionButtonGroup)
			{
				UIJoystickButtonGroup.selectedGroup = rewardsButtonGroup;
			}
			else if (UIJoystickButtonGroup.selectedGroup == rewardsButtonGroup)
			{
				HandleBackingButtonClick();
			}
		}
	}

	private void RefreshRerollCost()
	{
		rerollCurrencyText.text = $"<sprite name=icon_lightBit_blue>{RosesRoomGameManager.Instance.CurPostBattleReRollCost}";
		rerollCurrencyText.color = ((PlayerInfo.Instance.Inventory.lightBits < RosesRoomGameManager.Instance.CurPostBattleReRollCost) ? new Color(0.6f, 0.05f, 0f) : Color.white);
	}

	private void BuildPossibleUpgradesCollection()
	{
		RosesRoomModeDefinition mode = RosesRoomGameManager.Instance.Mode;
		RosesRoomPostBattleRewards postBattleRewards = mode.PostBattleRewards;
		int level = ((RosesRoomGameManager.Instance != null) ? RosesRoomGameManager.Instance.CurRarityWeightLevel : PlayerInfo.Instance.RosesRoomModeProgress.CurRarityWeightLevel);
		possibleUpgrades.Clear();
		totalPossibleUpgrades = 0;
		for (int i = 0; i < PlayerInfo.Instance.Party.Count; i++)
		{
			PlayerCharacter2 playerCharacter = PlayerInfo.Instance.Party[i];
			PlayerCharacterRosesRoomData rosesRoomData = playerCharacter.PlayerCharacterDefinition.RosesRoomData;
			for (int j = 0; j < rosesRoomData.StartingUpgradePool.Items.Length; j++)
			{
				RosesRoomPool.Item item = rosesRoomData.StartingUpgradePool.Items[j];
				if (!RoomEventConditionUtility.AreConditionsMet(item.conditions, item.allowAnyCondition))
				{
					continue;
				}
				CharacterUpgradeDefinition upgradeDefinition = playerCharacter.PlayerCharacterDefinition.GetUpgrade(item.uid);
				if (!playerCharacter.HasUpgrade(upgradeDefinition.uid) && postBattleRewards.UpgradeRarityWeights.Find((RosesRoomPostBattleRewards.RarityWeights x) => x.rarityUid == upgradeDefinition.rarityUid).GetWeightByLevel(level) != 0 && (!mode.RequireAbilitiesForUpgrades || upgradeDefinition.abilityUid <= -1 || ((!upgradeDefinition.isTeamAbility || PlayerInfo.Instance.HasUnlockedTeamAbility(upgradeDefinition.abilityUid)) && (upgradeDefinition.isTeamAbility || playerCharacter.HasAbilityUnlock(upgradeDefinition.abilityUid)))))
				{
					if (!possibleUpgrades.TryGetValue(upgradeDefinition.rarityUid, out var value))
					{
						value = new List<CharacterUpgradePair>();
						possibleUpgrades.Add(upgradeDefinition.rarityUid, value);
					}
					value.Add(new CharacterUpgradePair(playerCharacter.PlayerCharacterDefinition, upgradeDefinition));
					totalPossibleUpgrades++;
				}
			}
		}
	}

	private void RollRewards()
	{
		int level = ((RosesRoomGameManager.Instance != null) ? RosesRoomGameManager.Instance.CurRarityWeightLevel : PlayerInfo.Instance.RosesRoomModeProgress.CurRarityWeightLevel);
		RosesRoomPostBattleRewards postBattleRewards = RosesRoomGameManager.Instance.Mode.PostBattleRewards;
		int num = 0;
		RosesRoomPostBattleRewards.RarityWeights rarityWeights = null;
		for (int i = 0; i < postBattleRewards.UpgradeRarityWeights.Length; i++)
		{
			rarityWeights = postBattleRewards.UpgradeRarityWeights[i];
			if (possibleUpgrades.ContainsKey(rarityWeights.rarityUid) && possibleUpgrades[rarityWeights.rarityUid].Count > 0)
			{
				num += rarityWeights.GetWeightByLevel(level);
			}
		}
		List<CharacterUpgradePair> list = new List<CharacterUpgradePair>();
		int num2 = Mathf.Min(3, totalPossibleUpgrades);
		while (list.Count < num2)
		{
			float num3 = Random.Range(0, num);
			float num4 = 0f;
			for (int j = 0; j < postBattleRewards.UpgradeRarityWeights.Length; j++)
			{
				rarityWeights = postBattleRewards.UpgradeRarityWeights[j];
				if (rarityWeights.GetWeightByLevel(level) == 0 || !possibleUpgrades.ContainsKey(rarityWeights.rarityUid) || possibleUpgrades[rarityWeights.rarityUid].Count <= 0)
				{
					continue;
				}
				num4 += (float)rarityWeights.GetWeightByLevel(level);
				if (num3 <= num4)
				{
					List<CharacterUpgradePair> list2 = possibleUpgrades[rarityWeights.rarityUid];
					int index = Random.Range(0, list2.Count);
					list.Add(list2[index]);
					list2.RemoveAt(index);
					if (list2.Count <= 0)
					{
						num -= rarityWeights.GetWeightByLevel(level);
					}
					break;
				}
			}
		}
		for (int k = 0; k < list.Count; k++)
		{
			possibleUpgrades[list[k].upgradeDefinition.rarityUid].Add(list[k]);
		}
		Init(list);
	}

	public void Init(List<CharacterUpgradePair> rewards)
	{
		if (rewardPanelPool == null)
		{
			rewardPanelPool = new EasyPool<UIRosesRoomPostBattleRewardPanel>(rewardPanelPrototype, 3);
		}
		rewardsButtonGroup.RemoveAllButtons();
		rewardsButtonGroup.SelectedIndex = -1;
		while (rewardPanelPool.ActiveItems.Count > 0)
		{
			rewardPanelPool.ActiveItems.GetLastItem().Clicked -= RewardPanel_Clicked;
			rewardPanelPool.ReturnItemToPool(rewardPanelPool.ActiveItems.GetLastItem());
		}
		for (int i = 0; i < rewards.Count; i++)
		{
			UIRosesRoomPostBattleRewardPanel itemFromPool = rewardPanelPool.GetItemFromPool();
			itemFromPool.transform.SetParent(rewardsContainer.transform, worldPositionStays: false);
			itemFromPool.Init(rewards[i]);
			itemFromPool.Clicked += RewardPanel_Clicked;
			rewardsButtonGroup.AddButton(itemFromPool.JoystickButton);
		}
		InitUpgradePanel(null);
		rewardsButtonGroup.SelectedIndex = ((rewardsButtonGroup.buttons.Count <= 0) ? (-1) : 0);
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
	}

	private async void InitUpgradePanel(UIRosesRoomPostBattleRewardPanel rewardPanel)
	{
		selectedRewardPanel = rewardPanel;
		if (rewardPanel != null)
		{
			CharacterUpgradeRarity rarity = GameResources.Instance.CharacterUpgradeRarityDatabase.GetRarity(rewardPanel.CharacterUpgradePair.upgradeDefinition.rarityUid);
			upgradeIcon.gameObject.SetActive(value: true);
			upgradeIcon.Init(rewardPanel.CharacterUpgradePair);
			upgradeNameText.text = "<uppercase>" + rewardPanel.CharacterUpgradePair.upgradeDefinition.name.GetTranslation() + "</uppercase> <size=80%>(" + rarity.name.GetTranslation() + ")</size>";
			TextMeshProUGUI textMeshProUGUI = upgradeDescriptionText;
			textMeshProUGUI.text = await UTLParseHelper.GetUpgradeDescriptionText(rewardPanel.CharacterUpgradePair);
			confirmButton.gameObject.SetActive(value: true);
			UTLAssetManager.FixTmpHierarchy(gameObject, true);
		}
		else
		{
			upgradeIcon.gameObject.SetActive(value: false);
			upgradeNameText.text = string.Empty;
			upgradeDescriptionText.text = string.Empty;
			confirmButton.gameObject.SetActive(value: false);
		}
	}

	private IEnumerator OpenSequence(bool instant = false)
	{
		IsOpening = true;
		if (PlayerInfo.Instance.RosesRoomModeProgress.IsFeatureUnlocked(RosesRoomFeatureName.ReRollPostBattleRewards))
		{
			rerollButtonGroup.enabled = true;
			rerollButton.gameObject.SetActive(value: true);
			currencyText.gameObject.SetActive(value: true);
		}
		else
		{
			rerollButtonGroup.enabled = false;
			rerollButton.gameObject.SetActive(value: false);
			currencyText.gameObject.SetActive(value: false);
		}
		if (!instant)
		{
			for (int i = 0; i < rewardPanelPool.ActiveItems.Count; i++)
			{
				rewardPanelPool.ActiveItems[i].gameObject.SetActive(value: false);
			}
			popupAnimator.Play("intro");
			popupAnimator.Update(0f);
			popupAnimator.speed = 0f;
			introSound.Play();
			Sequence sequence = DOTween.Sequence();
			popupParent.localScale = new Vector3(0.05f, 0.05f, 0.05f);
			backing.color = new Color(0f, 0f, 0f, 0f);
			currencyText.rectTransform.anchoredPosition = new Vector2(currencyText.rectTransform.rect.width, currencyText.rectTransform.anchoredPosition.y);
			sequence.Insert(0f, backing.DOFade(0.5f, 0.25f));
			sequence.Insert(0f, popupParent.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
			sequence.Insert(0f, currencyText.rectTransform.DOAnchorPosX(-100f, 0.25f).SetEase(Ease.OutBack));
			yield return sequence.Play().WaitForCompletion();
			popupAnimator.speed = 1f;
			yield return new WaitForSeconds(0.6f);
			float num = 0f;
			for (int j = 0; j < rewardPanelPool.ActiveItems.Count; j++)
			{
				rewardPanelPool.ActiveItems[j].JoystickButton.IsEnabled = false;
				rewardPanelPool.ActiveItems[j].JoystickButton.disableScaling = true;
				rewardPanelPool.ActiveItems[j].transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);
				rewardPanelPool.ActiveItems[j].gameObject.SetActive(value: true);
				rewardPanelPool.ActiveItems[j].transform.DOScale(rewardPanelPool.ActiveItems[j].JoystickButton.scaleUnselected, 0.2f).SetEase(Ease.OutBack).SetDelay(num);
				num += rewardPanelStaggerDelay;
			}
			yield return new WaitWhile(() => popupAnimator.IsPlaying());
			for (int num2 = 0; num2 < rewardPanelPool.ActiveItems.Count; num2++)
			{
				rewardPanelPool.ActiveItems[num2].JoystickButton.disableScaling = false;
				rewardPanelPool.ActiveItems[num2].JoystickButton.IsEnabled = true;
			}
		}
		backingButton.onClick.AddListener(HandleBackingButtonClick);
		rerollButton.onClick.AddListener(HandleRerollButtonClick);
		confirmButton.onClick.AddListener(HandleConfirmButtonClick);
		EventMessenger.Instance.AddListener<InputChangedEvent>(HandleInputChangedEvent);
		HandleInputChangedEvent(InputHelper.InputChanged);
		rewardsButtonGroup.ButtonSelectedActive += ButtonGroup_ButtonSelectedActive;
		UIJoystickButtonGroup.selectedGroup = rewardsButtonGroup;
		IsOpening = false;
	}

	private void Close(bool instant = false)
	{
		if (base.gameObject.activeSelf && !IsClosing && !IsOpening)
		{
			StartCoroutine(CloseSequence(instant));
		}
	}

	private IEnumerator CloseSequence(bool instant = false)
	{
		IsClosing = true;
		UIJoystickButtonGroup.selectedGroup = null;
		PlayerInfo.Instance.Inventory.LightBitsUpdated -= Inventory_LightBitsUpdated;
		backingButton.onClick.RemoveListener(HandleBackingButtonClick);
		rerollButton.onClick.RemoveListener(HandleRerollButtonClick);
		confirmButton.onClick.RemoveListener(HandleConfirmButtonClick);
		rewardsButtonGroup.ButtonSelectedActive -= ButtonGroup_ButtonSelectedActive;
		for (int i = 0; i < rewardPanelPool.ActiveItems.Count; i++)
		{
			rewardPanelPool.ActiveItems.GetLastItem().Clicked -= RewardPanel_Clicked;
		}
		EventMessenger.Instance.RemoveListener<InputChangedEvent>(HandleInputChangedEvent);
		if (!instant)
		{
			if (selectedRewardPanel != null)
			{
				for (int numFlashes = 4; numFlashes > 0; numFlashes--)
				{
					selectedRewardPanel.flash.enabled = true;
					yield return new WaitForSeconds(0.075f);
					selectedRewardPanel.flash.enabled = false;
					yield return new WaitForSeconds(0.075f);
				}
			}
			Sequence sequence = DOTween.Sequence();
			sequence.Insert(0f, backing.DOFade(0f, 0.25f));
			sequence.Insert(0f, popupParent.DOScale(0.05f, 0.25f).SetEase(Ease.InBack));
			sequence.Insert(0f, currencyText.rectTransform.DOAnchorPosX(currencyText.rectTransform.rect.width, 0.25f).SetEase(Ease.InBack));
			yield return sequence.Play().WaitForCompletion();
		}
		base.gameObject.SetActive(value: false);
	}

	private void Inventory_LightBitsUpdated(int total)
	{
		RefreshRerollCost();
	}

	private void ButtonGroup_ButtonSelectedActive(UIJoystickButton button)
	{
		if (button != null)
		{
			UIRosesRoomPostBattleRewardPanel component = button.GetComponent<UIRosesRoomPostBattleRewardPanel>();
			if (component != null)
			{
				InitUpgradePanel(component);
				highlightRewardSound.Play();
			}
		}
	}

	private void RewardPanel_Clicked(UIRosesRoomPostBattleRewardPanel rewardPanel)
	{
		rewardsButtonGroup.SelectedButton = rewardPanel.JoystickButton;
		if (!InputHelper.IsController)
		{
			ButtonGroup_ButtonSelectedActive(rewardsButtonGroup.SelectedButton);
		}
	}

	private void HandleRerollButtonClick()
	{
		if (PlayerInfo.Instance.Inventory.lightBits >= RosesRoomGameManager.Instance.CurPostBattleReRollCost)
		{
			PlayerInfo.Instance.Inventory.RemoveCurrency(RosesRoomGameManager.Instance.CurPostBattleReRollCost);
			RollRewards();
			RosesRoomGameManager.Instance.IncrementPostBattleReRollCost();
			RefreshRerollCost();
			rerollSound.Play();
		}
	}

	private void HandleConfirmButtonClick()
	{
		PlayerCharacter2 character = PlayerInfo.Instance.GetCharacter(upgradeIcon.CharacterUpgradePair.characterDefinition.Uid);
		character.AddUpgrade(upgradeIcon.CharacterUpgradePair.upgradeDefinition);
		selectRewardSound.Play();
		UTLAssetManager.Instance.PlayAudioEvent(character.PlayerCharacterDefinition.SoundCollection.UpgradeUnlocked);
		Close();
	}

	private void HandleBackingButtonClick()
	{
		if (canSkip)
		{
			backingButton.onClick.RemoveListener(HandleBackingButtonClick);
			Close();
		}
	}

	private void HandleInputChangedEvent(InputChangedEvent evt)
	{
		if (InputHelper.IsPointer && (UIJoystickButtonGroup.NextSelectedGroup == rerollButtonGroup || UIJoystickButtonGroup.NextSelectedGroup == descriptionButtonGroup))
		{
			UIJoystickButtonGroup.selectedGroup = rewardsButtonGroup;
		}
	}
}
