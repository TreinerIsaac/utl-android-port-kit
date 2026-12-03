using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using DG.Tweening;
using Grumpyface;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIStageSelect : MonoBehaviour
{
	public enum PanelType
	{
		ChapterSelect = 0,
		StageSelect = 1,
		PartySwap = 2,
		GeorgeScreen = 3,
		EquipScreen = 4,
		BlackHoleModeSelect = 5,
		BlackHoleStageSelect = 6
	}

	public Animator animator;

	public UIChapterSelectPanel chapterSelectPanel;

	public UIStageSelectPanel stageSelectPanel;

	public UIPartySwapPanel partySwapPanel;

	public UIGeorgeScreen georgeScreen;

	public UIBlackHoleModeSelect blackHoleModeSelect;

	public UIMissionsPopup missionsPopup;

	public Button missionsButton;

	public Button missionsTextButton;

	public TextMeshProUGUI missionsText;

	public Button unlockBlackHoleButton;

	public UISimpleDialogPopup rainbowKeyReminderPopup;

	public UIDialogPopup genericDialogPopup;

	public Button backButton;

	public Button homeButton;

	public TextMeshProUGUI blackHoleGeneratingText;

	public Button blackHoleInfoButton;

	public Button blackHoleRegenButton;

	public Button blackHoleDebugButton;

	public UIBlackHoleDialogPopup blackHoleDialogPopup;

	public UIBlackHoleDebug blackHoleDebug;

	public Sprite backArrowSprite;

	public Sprite backCloseSprite;

	public Image waitingOverlay;

	[Header("Audio")]
	public DelayedAudioEvent openMapSFX;

	public DelayedAudioEvent blackHoleModeUnlockSound;

	public DelayedAudioEvent blackHoleGenerateSound;

	public DelayedAudioEvent blackHoleGenerateNodeSound;

	public DelayedAudioEvent closeSound;

	public AudioSource audioSource;

	public AudioClip blackHoleMusic;

	[Header("Tabs")]
	public VerticalLayoutGroup tabsGroup;

	public Transform cycleButtonsParent;

	public UIStageSelectTabButton mapTabButton;

	public UIStageSelectTabButton partyTabButton;

	public UIStageSelectTabButton craftTabButton;

	public UIStageSelectTabButton equipTabButton;

	[Header("Black Hole Animation")]
	public float blackHoleIntroStaggerDelay = 0.1f;

	public float blackHoleIntroScaleUpDuration = 0.2f;

	public Ease blackHoleIntroScaleUpEase = Ease.OutSine;

	public float blackHoleIntroScaleDownDuration = 0.05f;

	public Ease blackHoleIntroScaleDownEase = Ease.InSine;

	public float blackHoleIntroTargetScale = 1.25f;

	public float blackHoleIntroOutDistance = 200f;

	public Ease blackHoleIntroOutDistanceEase = Ease.InOutSine;

	public float blackHoleIntroAngleDelta = 45f;

	public float blackHoleIntroRotationAngles = 720f;

	public Ease blackHoleIntroRotationEase = Ease.Linear;

	public float blackHoleIntroSelfRotationAngles = 720f;

	public Ease blackHoleIntroSelfRotationEase = Ease.Linear;

	[Space]
	public float blackHoleIntroConnectionStaggerDelay = 0.1f;

	public float blackHoleIntroConnectionScaleDuration = 0.25f;

	public Ease blackHoleIntroConnectionScaleEase = Ease.OutSine;

	private Image backButtonImage;

	private UIStageSelectTabButton[] tabButtons;

	private List<UIChapterMapBlackHoleStageButton> blackHoleStageButtons;

	private List<UIChapterMapStageConnection> blackHoleStageConnections;

	private PanelType lastActivePanel;

	private PanelType lastMapPanel;

	private object[] lastMapPanelArgs;

	private UIJoystickButtonGroup prevButtonGroup;

	public bool IsInGame { get; private set; }

	public PanelType ActivePanelType { get; private set; }

	public UIStageSelectTabButton ActiveTab { get; private set; }

	public bool AllowGamepadShortcuts { get; set; } = true;

	public event Action Exited;

	public event Action<LevelDefinition, int> StageSelected;

	private void Awake()
	{
		chapterSelectPanel.Init(this);
		stageSelectPanel.Init(this);
		partySwapPanel.Init(this);
		georgeScreen.Init(this);
		chapterSelectPanel.gameObject.SetActive(value: false);
		stageSelectPanel.gameObject.SetActive(value: false);
		partySwapPanel.gameObject.SetActive(value: false);
		georgeScreen.gameObject.SetActive(value: false);
		blackHoleModeSelect.gameObject.SetActive(value: false);
		missionsPopup.gameObject.SetActive(value: false);
		missionsButton.gameObject.SetActive(value: false);
		missionsText.gameObject.SetActive(value: false);
		rainbowKeyReminderPopup.gameObject.SetActive(value: false);
		genericDialogPopup.gameObject.SetActive(value: false);
		blackHoleGeneratingText.gameObject.SetActive(value: false);
		blackHoleInfoButton.gameObject.SetActive(value: false);
		blackHoleRegenButton.gameObject.SetActive(value: false);
		blackHoleDebugButton.gameObject.SetActive(value: false);
		blackHoleDebug.gameObject.SetActive(value: false);
		waitingOverlay.gameObject.SetActive(value: false);
		unlockBlackHoleButton.gameObject.SetActive(value: false);
		backButtonImage = backButton.GetComponent<Image>();
		tabButtons = new UIStageSelectTabButton[4] { mapTabButton, partyTabButton, craftTabButton, equipTabButton };
		lastMapPanel = PanelType.ChapterSelect;
		lastMapPanelArgs = new object[0];
	}

	private void OnEnable()
	{
		if (GUICanvas.Instance != null)
		{
			GUICanvas.Instance.DisableVisibility(this);
		}
		IsInGame = GameController.Instance != null;
		backButton.onClick.AddListener(HandleBackClick);
		homeButton.onClick.AddListener(HandleHomeClick);
		mapTabButton.button.onClick.AddListener(HandleMapTabClick);
		partyTabButton.button.onClick.AddListener(HandlePartyTabClick);
		craftTabButton.button.onClick.AddListener(HandleCraftTabClick);
		equipTabButton.button.onClick.AddListener(HandleEquipTabClick);
		chapterSelectPanel.ChapterSelected += ChapterSelectPanel_ChapterSelected;
		stageSelectPanel.PlayStage += StageSelectPanel_PlayStage;
		missionsButton.onClick.AddListener(HandleMissionsClick);
		missionsTextButton.onClick.AddListener(HandleMissionsClick);
		blackHoleInfoButton.onClick.AddListener(HandleBlackHoleInfoButtonClick);
		blackHoleRegenButton.onClick.AddListener(HandleBlackHoleRegenButtonClick);
		blackHoleDebugButton.onClick.AddListener(HandleBlackHoleDebugButtonClick);
		blackHoleDebug.Generated += BlackHoleDebug_Generated;
		blackHoleDebug.StagesUnlocked += BlackHoleDebug_StagesUnlocked;
		unlockBlackHoleButton.onClick.AddListener(HandleUnlockBlackHoleClick);
		homeButton.gameObject.SetActive(IsInGame);
		partyTabButton.gameObject.SetActive(PlayerInfo.Instance.IsFeatureUnlocked(FeatureName.PartySwapping));
		craftTabButton.gameObject.SetActive(PlayerInfo.Instance.IsFeatureUnlocked(FeatureName.Crafting));
		equipTabButton.gameObject.SetActive(IsInGame);
		if (GameController.Instance != null)
		{
			GameController.Instance.DisablePausing(this);
		}
		prevButtonGroup = UIJoystickButtonGroup.NextSelectedGroup;
		UIJoystickButtonGroup.selectedGroup = null;
		UTLAssetManager.FixTmpHierarchy(gameObject, false);
		EventMessenger.Instance.AddListener<InputChangedEvent>(HandleInputChangedEvent);
		HandleInputChangedEvent(InputHelper.InputChanged);
	}

	private void OnDisable()
	{
		backButton.onClick.RemoveListener(HandleBackClick);
		homeButton.onClick.RemoveListener(HandleHomeClick);
		mapTabButton.button.onClick.RemoveListener(HandleMapTabClick);
		partyTabButton.button.onClick.RemoveListener(HandlePartyTabClick);
		craftTabButton.button.onClick.RemoveListener(HandleCraftTabClick);
		equipTabButton.button.onClick.RemoveListener(HandleEquipTabClick);
		chapterSelectPanel.ChapterSelected -= ChapterSelectPanel_ChapterSelected;
		stageSelectPanel.PlayStage -= StageSelectPanel_PlayStage;
		missionsButton.onClick.RemoveListener(HandleMissionsClick);
		missionsTextButton.onClick.RemoveListener(HandleMissionsClick);
		blackHoleInfoButton.onClick.RemoveListener(HandleBlackHoleInfoButtonClick);
		blackHoleRegenButton.onClick.RemoveListener(HandleBlackHoleRegenButtonClick);
		blackHoleDebugButton.onClick.RemoveListener(HandleBlackHoleDebugButtonClick);
		blackHoleDebug.Generated -= BlackHoleDebug_Generated;
		blackHoleDebug.StagesUnlocked -= BlackHoleDebug_StagesUnlocked;
		unlockBlackHoleButton.onClick.RemoveListener(HandleUnlockBlackHoleClick);
		missionsPopup.gameObject.SetActive(value: false);
		missionsButton.gameObject.SetActive(value: false);
		missionsText.gameObject.SetActive(value: false);
		unlockBlackHoleButton.gameObject.SetActive(value: false);
		rainbowKeyReminderPopup.gameObject.SetActive(value: false);
		genericDialogPopup.gameObject.SetActive(value: false);
		waitingOverlay.gameObject.SetActive(value: false);
		if (GUICanvas.Instance != null)
		{
			GUICanvas.Instance.EnableVisibility(this);
		}
		if (GameController.Instance != null)
		{
			GameController.Instance.EnablePausing(this);
		}
		EventMessenger.Instance.RemoveListener<InputChangedEvent>(HandleInputChangedEvent);
		UIJoystickButtonGroup.selectedGroup = prevButtonGroup;
	}

	private void Update()
	{
		if (!InputHelper.IsGamepad || !AllowGamepadShortcuts || ActivePanelType == PanelType.EquipScreen || (!tabsGroup.gameObject.activeSelf && ActivePanelType != PanelType.GeorgeScreen))
		{
			return;
		}
		int num = 0;
		if (InputHelper.GetControllerButtonDown("UIPageRight"))
		{
			num = 1;
		}
		else if (InputHelper.GetControllerButtonDown("UIPageLeft"))
		{
			num = -1;
		}
		if (num == 0)
		{
			return;
		}
		int num2 = tabButtons.IndexOf(ActiveTab);
		UIStageSelectTabButton uIStageSelectTabButton;
		do
		{
			num2 += num;
			if (num2 >= tabButtons.Length)
			{
				num2 = 0;
			}
			else if (num2 < 0)
			{
				num2 = tabButtons.Length - 1;
			}
			uIStageSelectTabButton = tabButtons[num2];
		}
		while (!uIStageSelectTabButton.gameObject.activeSelf);
		if ((object)uIStageSelectTabButton != null)
		{
			if (uIStageSelectTabButton == mapTabButton)
			{
				HandleMapTabClick();
			}
			else if (uIStageSelectTabButton == partyTabButton)
			{
				HandlePartyTabClick();
			}
			else if (uIStageSelectTabButton == craftTabButton)
			{
				HandleCraftTabClick();
			}
			else if (uIStageSelectTabButton == equipTabButton)
			{
				HandleEquipTabClick();
			}
		}
	}

	public void Show(PanelType panelType, params object[] args)
	{
		HideActivePanel(panelType);
		lastActivePanel = ActivePanelType;
		ActivePanelType = panelType;
		switch (ActivePanelType)
		{
		case PanelType.ChapterSelect:
			ShowChapterSelectPanel(args);
			ActiveTab = mapTabButton;
			break;
		case PanelType.StageSelect:
			ShowStageSelectPanel(args);
			ActiveTab = mapTabButton;
			break;
		case PanelType.PartySwap:
			ShowPartySwapPanel(args);
			ActiveTab = partyTabButton;
			break;
		case PanelType.GeorgeScreen:
			ShowGeorgeScreen(args);
			ActiveTab = craftTabButton;
			break;
		case PanelType.EquipScreen:
			ShowEquipScreen(args);
			ActiveTab = equipTabButton;
			break;
		case PanelType.BlackHoleModeSelect:
			ShowBlackHoleModeSelectPanel(args);
			ActiveTab = mapTabButton;
			break;
		case PanelType.BlackHoleStageSelect:
			ShowBlackHoleStageSelectPanel(args);
			ActiveTab = mapTabButton;
			break;
		}
		ActiveTab.IsActive = true;
		UTLAssetManager.FixTmpHierarchy(gameObject, false);
	}

	public void Close()
	{
		UnityEngine.Object.Destroy(base.gameObject);
		Exited?.Invoke();
	}

	private void HandleBackClick()
	{
		if (ActivePanelType == PanelType.StageSelect || ActivePanelType == PanelType.BlackHoleModeSelect)
		{
			Show(PanelType.ChapterSelect);
		}
		else if (ActivePanelType == PanelType.BlackHoleStageSelect)
		{
			Show(PanelType.BlackHoleModeSelect);
		}
		else if (GameController.Instance != null && GameController.Instance.IsPartyUpdating)
		{
			StartCoroutine(WaitToClose());
		}
		else
		{
			Close();
		}
	}

	private IEnumerator WaitToClose()
	{
		UIJoystickButtonGroup.selectedGroup = null;
		waitingOverlay.gameObject.SetActive(value: true);
		yield return new WaitWhile(() => GameController.Instance.IsPartyUpdating);
		Close();
	}

	private void HandleHomeClick()
	{
		StartCoroutine(WaitToReturnHome());
	}

	private IEnumerator WaitToReturnHome()
	{
		genericDialogPopup.Show(Localization.Translations.EXIT_STAGE_CONFIRM_SHORT, Localization.Translations.YES_LABEL2, Localization.Translations.NO_LABEL2);
		yield return new WaitWhile(() => genericDialogPopup.gameObject.activeSelf);
		if (genericDialogPopup.DidConfirm)
		{
			Close();
			closeSound.Play();
			LevelLoaderController.Instance.ExitToTitleScreen(PlayerInfo.Instance.IsInPrologue());
		}
	}

	private void HideActivePanel(PanelType nextPanel)
	{
		switch (ActivePanelType)
		{
		case PanelType.ChapterSelect:
			HideChapterSelectPanel(nextPanel);
			break;
		case PanelType.StageSelect:
			HideStageSelectPanel(nextPanel);
			break;
		case PanelType.PartySwap:
			HidePartySwapPanel(nextPanel);
			break;
		case PanelType.GeorgeScreen:
			HideGeorgeScreen(nextPanel);
			break;
		case PanelType.EquipScreen:
			HideEquipScreen(nextPanel);
			break;
		case PanelType.BlackHoleModeSelect:
			HideBlackHoleModeSelectPanel(nextPanel);
			break;
		case PanelType.BlackHoleStageSelect:
			HideBlackHoleStageSelectPanel(nextPanel);
			break;
		}
		if (ActiveTab != null)
		{
			ActiveTab.IsActive = false;
		}
	}

	private void ShowChapterSelectPanel(params object[] args)
	{
		float autoHideDelay = -1f;
		if (args.Length == 1 && args[0] is float)
		{
			autoHideDelay = (float)args[0];
		}
		backButton.gameObject.SetActive(value: true);
		homeButton.gameObject.SetActive(IsInGame);
		missionsButton.gameObject.SetActive(!InputHelper.IsGamepad);
		missionsText.gameObject.SetActive(InputHelper.IsGamepad);
		backButtonImage.sprite = backCloseSprite;
		chapterSelectPanel.AutoHideDelay = autoHideDelay;
		chapterSelectPanel.gameObject.SetActive(value: true);
		if (chapterSelectPanel.ActiveGalaxyMap != null)
		{
			chapterSelectPanel.ActiveGalaxyMap.rainbowKeyBubble.gameObject.SetActive(value: true);
			for (int i = 0; i < chapterSelectPanel.ActiveGalaxyMap.chapterButtons.Length; i++)
			{
				chapterSelectPanel.ActiveGalaxyMap.chapterButtons[i].progressText.gameObject.SetActive(value: true);
			}
		}
		lastMapPanel = PanelType.ChapterSelect;
		lastMapPanelArgs = args;
		openMapSFX.Play();
	}

	private void HideChapterSelectPanel(PanelType nextPanel)
	{
		if (chapterSelectPanel.ActiveGalaxyMap != null)
		{
			chapterSelectPanel.ActiveGalaxyMap.rainbowKeyBubble.gameObject.SetActive(value: false);
			for (int i = 0; i < chapterSelectPanel.ActiveGalaxyMap.chapterButtons.Length; i++)
			{
				chapterSelectPanel.ActiveGalaxyMap.chapterButtons[i].progressText.gameObject.SetActive(value: false);
			}
		}
		if (nextPanel != PanelType.BlackHoleModeSelect)
		{
			chapterSelectPanel.gameObject.SetActive(value: false);
		}
		missionsPopup.gameObject.SetActive(value: false);
		missionsButton.gameObject.SetActive(value: false);
		missionsText.gameObject.SetActive(value: false);
		unlockBlackHoleButton.gameObject.SetActive(value: false);
	}

	private void ShowStageSelectPanel(params object[] args)
	{
		if (args.Length == 0)
		{
			Debug.LogError("ShowStageSelectPanel expects a minimum of 1 argument.");
			return;
		}
		int num = (int)args[0];
		float autoHideDelay = -1f;
		if (args.Length > 1 && args[1] is float)
		{
			autoHideDelay = (float)args[1];
		}
		backButton.gameObject.SetActive(value: true);
		homeButton.gameObject.SetActive(IsInGame);
		backButtonImage.sprite = backArrowSprite;
		UIGalaxyMapChapterButton uIGalaxyMapChapterButton = null;
		for (int i = 0; i < chapterSelectPanel.galaxyMaps.Length; i++)
		{
			for (int j = 0; j < chapterSelectPanel.galaxyMaps[i].chapterButtons.Length; j++)
			{
				if (chapterSelectPanel.galaxyMaps[i].chapterButtons[j].chapterUid == num)
				{
					uIGalaxyMapChapterButton = chapterSelectPanel.galaxyMaps[i].chapterButtons[j];
					break;
				}
			}
		}
		if (uIGalaxyMapChapterButton != null && uIGalaxyMapChapterButton.chapterMap != null)
		{
			stageSelectPanel.SetActiveChapterMap(uIGalaxyMapChapterButton.chapterMap);
			stageSelectPanel.AutoHideDelay = autoHideDelay;
			stageSelectPanel.gameObject.SetActive(value: true);
			lastMapPanel = PanelType.StageSelect;
			lastMapPanelArgs = args;
		}
		openMapSFX.Play();
	}

	private void HideStageSelectPanel(PanelType nextPanel)
	{
		stageSelectPanel.SetActiveChapterMap(null);
		stageSelectPanel.gameObject.SetActive(value: false);
	}

	private void ShowBlackHoleModeSelectPanel(params object[] args)
	{
		if (TitleScreenController.Instance != null)
		{
			TitleScreenController.Instance.ActiveBattleItemDataTag = "BlackHole";
		}
		if (!chapterSelectPanel.gameObject.activeSelf)
		{
			chapterSelectPanel.ImmediateOpen = true;
			chapterSelectPanel.gameObject.SetActive(value: true);
		}
		if (audioSource.clip != blackHoleMusic)
		{
			if (GameController.Instance != null)
			{
				GameController.Instance.musicSource.Pause();
			}
			else if (TitleScreenController.Instance != null)
			{
				TitleScreenController.Instance.musicSource.Pause();
			}
			audioSource.clip = blackHoleMusic;
			audioSource.Play();
		}
		backButton.gameObject.SetActive(value: true);
		homeButton.gameObject.SetActive(IsInGame);
		backButtonImage.sprite = backArrowSprite;
		UIGalaxyMapChapterButton uIGalaxyMapChapterButton = null;
		for (int i = 0; i < chapterSelectPanel.galaxyMaps.Length; i++)
		{
			for (int j = 0; j < chapterSelectPanel.galaxyMaps[i].chapterButtons.Length; j++)
			{
				if (chapterSelectPanel.galaxyMaps[i].chapterButtons[j] is UIGalaxyMapBlackHoleChapterButton)
				{
					uIGalaxyMapChapterButton = chapterSelectPanel.galaxyMaps[i].chapterButtons[j];
					break;
				}
			}
		}
		if (uIGalaxyMapChapterButton != null)
		{
			uIGalaxyMapChapterButton.chapterMap.gameObject.SetActive(value: true);
			blackHoleModeSelect.gameObject.SetActive(value: true);
			stageSelectPanel.gameObject.SetActive(value: true);
			blackHoleModeSelect.ModeSelected += BlackHoleModeSelect_ModeSelected;
		}
		chapterSelectPanel.galaxyHeader.gameObject.SetActive(value: false);
		stageSelectPanel.blackHoleChapterHeader.gameObject.SetActive(value: true);
		stageSelectPanel.blackHoleChapterHeader.Init(null, null);
		lastMapPanel = PanelType.ChapterSelect;
		lastMapPanelArgs = new object[0];
		blackHoleInfoButton.gameObject.SetActive(value: true);
		if (args.Length != 0 && args[0] is int)
		{
			return;
		}
		if (LevelLoaderController.Instance != null && LevelLoaderController.Instance.ActiveLevelDefinition is BlackHoleLevelDefinition blackHoleLevelDefinition)
		{
			if (lastActivePanel == PanelType.BlackHoleStageSelect)
			{
				HandleBackClick();
			}
			else if (lastActivePanel == PanelType.ChapterSelect)
			{
				Show(PanelType.BlackHoleStageSelect, blackHoleLevelDefinition.Mode);
			}
		}
		else
		{
			StartCoroutine(CheckForModeSelectEvents(args));
		}
	}

	private IEnumerator CheckForModeSelectEvents(params object[] args)
	{
		BlackHoleModeDefinition mode = null;
		bool blackHoleCollpased = false;
		if (args.Length != 0)
		{
			if (args[0] is BlackHoleModeDefinition)
			{
				mode = (BlackHoleModeDefinition)args[0];
			}
			else if (args[0] is bool)
			{
				blackHoleCollpased = (bool)args[0];
			}
		}
		if (PlayerInfo.Instance.GetTotalBlackHoleRunsCompleted() >= 1 && !PlayerInfo.Instance.GetSwitchState(39))
		{
			blackHoleDialogPopup.Show(Localization.Translations.BH_COMPLETION_1 + "\n\n" + Localization.Translations.BH_COMPLETION_2);
			yield return new WaitWhile(() => blackHoleDialogPopup.gameObject.activeSelf);
			PlayerInfo.Instance.SetSwitchState(39, state: true);
		}
		if (blackHoleCollpased && !PlayerInfo.Instance.GetSwitchState(43))
		{
			blackHoleDialogPopup.Show(Localization.Translations.BH_GAMEOVER);
			yield return new WaitWhile(() => blackHoleDialogPopup.gameObject.activeSelf);
			PlayerInfo.Instance.SetSwitchState(43, state: true);
		}
		List<BlackHoleModeDefinition> modesToUnlock = new List<BlackHoleModeDefinition>();
		for (int num = 0; num < PlayerInfo.Instance.BlackHoleModeProgress.Count; num++)
		{
			BlackHoleModeProgress blackHoleModeProgress = PlayerInfo.Instance.BlackHoleModeProgress[num];
			BlackHoleModeDefinition record = GameResources.Instance.BlackHoleModeDatabase.GetRecord(blackHoleModeProgress.ModeUid);
			if (blackHoleModeProgress.NumCosmicChestsOpened >= record.NumCosmicChestsRequired && record.UnlocksModeUid > -1 && !PlayerInfo.Instance.HasUnlockedBlackHoleMode(record.UnlocksModeUid))
			{
				modesToUnlock.Add(GameResources.Instance.BlackHoleModeDatabase.GetRecord(record.UnlocksModeUid));
			}
		}
		modesToUnlock.Sort((BlackHoleModeDefinition x, BlackHoleModeDefinition y) => x.Order.CompareTo(y.Order));
		if (modesToUnlock.Count > 0)
		{
			backButton.gameObject.SetActive(value: false);
			homeButton.gameObject.SetActive(value: false);
			unlockBlackHoleButton.gameObject.SetActive(value: false);
			tabsGroup.gameObject.SetActive(value: false);
			blackHoleModeSelect.DisableButtons();
			yield return new WaitForSeconds(1f);
			for (int i = 0; i < modesToUnlock.Count; i++)
			{
				BlackHoleModeDefinition blackHoleModeDefinition = modesToUnlock[i];
				UIBlackHoleModeSelectModeButton modeButton = blackHoleModeSelect.GetButtonByMode(blackHoleModeDefinition);
				if (modeButton != null)
				{
					blackHoleModeUnlockSound.Play();
					blackHoleModeSelect.buttonsContainer.enabled = false;
					int prevSiblingIndex = modeButton.transform.GetSiblingIndex();
					modeButton.transform.SetAsLastSibling();
					PlayerInfo.Instance.UnlockBlackHoleMode(blackHoleModeDefinition.Uid);
					blackHoleModeSelect.DisableButtons();
					modeButton.JoystickButton.disableScaling = true;
					yield return modeButton.transform.DOScale(1.4f, 0.2f).SetEase(Ease.OutSine).SetLoops(2, LoopType.Yoyo)
						.WaitForCompletion();
					modeButton.JoystickButton.disableScaling = false;
					modeButton.transform.SetSiblingIndex(prevSiblingIndex);
					blackHoleModeSelect.buttonsContainer.enabled = true;
				}
			}
			yield return new WaitForSeconds(0.5f);
			blackHoleDialogPopup.Show(Localization.Translations.BH_NEWDIFFICULTY_1 + "\n\n" + Localization.Translations.BH_NEWDIFFICULTY_2);
			yield return new WaitWhile(() => blackHoleDialogPopup.gameObject.activeSelf);
			backButton.gameObject.SetActive(value: true);
			homeButton.gameObject.SetActive(IsInGame);
			tabsGroup.gameObject.SetActive(value: true);
			blackHoleModeSelect.ForceRefreshButtons();
		}
		if (mode != null && PlayerInfo.Instance.ActiveBlackHoleProgress.modeUid == mode.Uid)
		{
			Show(PanelType.BlackHoleStageSelect, mode);
		}
	}

	private void HideBlackHoleModeSelectPanel(PanelType nextPanel)
	{
		if (nextPanel != PanelType.ChapterSelect && nextPanel != PanelType.BlackHoleStageSelect)
		{
			chapterSelectPanel.gameObject.SetActive(value: false);
		}
		if (nextPanel != PanelType.BlackHoleStageSelect && nextPanel != PanelType.BlackHoleModeSelect)
		{
			blackHoleInfoButton.gameObject.SetActive(value: false);
			blackHoleDebugButton.gameObject.SetActive(value: false);
			audioSource.Stop();
			audioSource.clip = null;
			if (GameController.Instance != null)
			{
				GameController.Instance.musicSource.UnPause();
			}
			else if (TitleScreenController.Instance != null)
			{
				TitleScreenController.Instance.musicSource.UnPause();
			}
			if (TitleScreenController.Instance != null)
			{
				TitleScreenController.Instance.ActiveBattleItemDataTag = "";
			}
		}
		UIGalaxyMapChapterButton uIGalaxyMapChapterButton = null;
		for (int i = 0; i < chapterSelectPanel.galaxyMaps.Length; i++)
		{
			for (int j = 0; j < chapterSelectPanel.galaxyMaps[i].chapterButtons.Length; j++)
			{
				if (chapterSelectPanel.galaxyMaps[i].chapterButtons[j] is UIGalaxyMapBlackHoleChapterButton)
				{
					uIGalaxyMapChapterButton = chapterSelectPanel.galaxyMaps[i].chapterButtons[j];
					break;
				}
			}
		}
		if (uIGalaxyMapChapterButton != null)
		{
			if (nextPanel != PanelType.BlackHoleStageSelect)
			{
				uIGalaxyMapChapterButton.chapterMap.gameObject.SetActive(value: false);
				stageSelectPanel.gameObject.SetActive(value: false);
			}
			blackHoleModeSelect.gameObject.SetActive(value: false);
			blackHoleModeSelect.ModeSelected -= BlackHoleModeSelect_ModeSelected;
		}
	}

	private void ShowBlackHoleStageSelectPanel(params object[] args)
	{
		BlackHoleModeDefinition blackHoleModeDefinition = (BlackHoleModeDefinition)args[0];
		int num = ((args.Length > 1) ? ((int)args[1]) : UnityEngine.Random.Range(0, int.MaxValue));
		if (num == -1)
		{
			num = UnityEngine.Random.Range(int.MinValue, int.MaxValue) + 1;
		}
		List<int> list = new List<int>();
		list.AddRange((args.Length > 2) ? ((List<int>)args[2]) : GameResources.Instance.LevelThemeDatabase.GetAvailableThemeUids());
		List<int> list2 = new List<int>();
		list2.AddRange(blackHoleModeDefinition.GetAvailableBossLevelIndices());
		lastMapPanel = PanelType.ChapterSelect;
		lastMapPanelArgs = new object[0];
		if (PlayerInfo.Instance.ActiveBlackHoleProgress.modeUid == blackHoleModeDefinition.Uid)
		{
			BlackHoleProgressData activeBlackHoleProgress = PlayerInfo.Instance.ActiveBlackHoleProgress;
			GenerateRunMap(blackHoleModeDefinition, activeBlackHoleProgress.seed, activeBlackHoleProgress.availableThemeUids, activeBlackHoleProgress.availableBossIndices, isNew: false);
		}
		else
		{
			GenerateRunMap(blackHoleModeDefinition, num, list, list2, isNew: true);
		}
	}

	private void HideBlackHoleStageSelectPanel(PanelType nextPanel)
	{
		while (blackHoleStageButtons.Count > 0)
		{
			UIChapterMapStageButton uIChapterMapStageButton = blackHoleStageButtons.Pop();
			uIChapterMapStageButton.button.onClick.RemoveAllListeners();
			stageSelectPanel.ActiveChapterMap.RemoveStageButton(uIChapterMapStageButton);
			UnityEngine.Object.Destroy(uIChapterMapStageButton.gameObject);
		}
		while (blackHoleStageConnections.Count > 0)
		{
			UnityEngine.Object.Destroy(blackHoleStageConnections.Pop().gameObject);
		}
		stageSelectPanel.SetActiveChapterMap(null);
		blackHoleInfoButton.gameObject.SetActive(value: false);
		blackHoleRegenButton.gameObject.SetActive(value: false);
		if (nextPanel != PanelType.BlackHoleModeSelect && nextPanel != PanelType.BlackHoleStageSelect)
		{
			ShowBlackHoleModeSelectPanel(0);
			HideBlackHoleModeSelectPanel(nextPanel);
		}
	}

	private async void GenerateRunMap(BlackHoleModeDefinition mode, int seed, List<int> availableThemeUids, List<int> availableBossIndices, bool isNew)
	{
		await GenerateRunMapAsync(mode, seed, availableThemeUids, availableBossIndices, isNew);
	}

	private async Task GenerateRunMapAsync(BlackHoleModeDefinition mode, int seed, List<int> availableThemeUids, List<int> availableBossIndices, bool isNew)
	{
		backButton.gameObject.SetActive(value: false);
		homeButton.gameObject.SetActive(value: false);
		tabsGroup.gameObject.SetActive(value: false);
		stageSelectPanel.scrollRect.enabled = false;
		blackHoleDebugButton.gameObject.SetActive(value: false);
		stageSelectPanel.blackHoleChapterHeader.Init(null, mode);
		if (isNew)
		{
			UIJoystickButtonGroup.selectedGroup = null;
		}
		UIGalaxyMapChapterButton blackHoleButton = null;
		for (int i = 0; i < chapterSelectPanel.galaxyMaps.Length; i++)
		{
			for (int j = 0; j < chapterSelectPanel.galaxyMaps[i].chapterButtons.Length; j++)
			{
				if (chapterSelectPanel.galaxyMaps[i].chapterButtons[j] is UIGalaxyMapBlackHoleChapterButton)
				{
					blackHoleButton = chapterSelectPanel.galaxyMaps[i].chapterButtons[j];
					break;
				}
			}
		}
		blackHoleGeneratingText.gameObject.SetActive(value: true);
		blackHoleGeneratingText.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
		blackHoleGeneratingText.transform.DOScale(1f, 0.15f).SetEase(Ease.OutBack).SetDelay(0.2f);
		int nextLevelUid = 10000;
		blackHoleButton.chapterMap.chapterUid = (blackHoleButton.chapterUid = nextLevelUid);
		BlackHoleChapterDefinition chapterDefinition = GameResources.Instance.levelDatabase.GetRecord<BlackHoleChapterDefinition>(nextLevelUid);
		bool doGenerate = chapterDefinition == null;
		MZRunMapGenerator generator;
		if (doGenerate)
		{
			generator = GeneratorUtility.GenerateRunMapForMode(mode, seed);
			chapterDefinition = ScriptableObject.CreateInstance<BlackHoleChapterDefinition>();
			chapterDefinition.SetRecordName(new LocalizedString("Black Hole", "BLACK_HOLE"));
			chapterDefinition.Mode = mode;
			chapterDefinition.Generator = generator;
			GameResources.Instance.levelDatabase.AddRecord(chapterDefinition, nextLevelUid);
			PlayerInfo.Instance.UnlockChapter(chapterDefinition.Uid);
			PlayerInfo.Instance.ViewChapterUnlock(chapterDefinition.Uid);
			nextLevelUid++;
		}
		else
		{
			generator = chapterDefinition.Generator;
			nextLevelUid++;
		}
		UIChapterMapBlackHoleStageButton normalStageButtonPrefab = (await UTLAssetManager.Instance.GetAssetFromBundleAsync<GameObject>("prefabs", "UIStageButton_BlackHole_Normal")).GetComponent<UIChapterMapBlackHoleStageButton>();
		UIChapterMapBlackHoleStageButton bossStageButtonPrefab = (await UTLAssetManager.Instance.GetAssetFromBundleAsync<GameObject>("prefabs", "UIStageButton_BlackHole_Boss")).GetComponent<UIChapterMapBlackHoleStageButton>();
		UIChapterMapBlackHoleStageButton shopStageButtonPrefab = (await UTLAssetManager.Instance.GetAssetFromBundleAsync<GameObject>("prefabs", "UIStageButton_BlackHole_Shop")).GetComponent<UIChapterMapBlackHoleStageButton>();
		UIChapterMapBlackHoleStageButton treasureChestStageButtonPrefab = (await UTLAssetManager.Instance.GetAssetFromBundleAsync<GameObject>("prefabs", "UIStageButton_BlackHole_TreasureChest")).GetComponent<UIChapterMapBlackHoleStageButton>();
		UIChapterMapBlackHoleStageButton cosmicChestStageButtonPrefab = (await UTLAssetManager.Instance.GetAssetFromBundleAsync<GameObject>("prefabs", "UIStageButton_BlackHole_CosmicChest")).GetComponent<UIChapterMapBlackHoleStageButton>();
		UIChapterMapStageConnection component = (await UTLAssetManager.Instance.GetAssetFromBundleAsync<GameObject>("prefabs", "UIStageConnection_BlackHole_Normal")).GetComponent<UIChapterMapStageConnection>();
		blackHoleStageButtons = new List<UIChapterMapBlackHoleStageButton>();
		Dictionary<UIBlackHoleModeSelect.NodeConnection, List<UIChapterMapStageButton>> dictionary = new Dictionary<UIBlackHoleModeSelect.NodeConnection, List<UIChapterMapStageButton>>();
		MZRunMap runMap = (MZRunMap)chapterDefinition.Generator.GetMZRunMap();
		MZRunMapCountConstraints mZRunMapCountConstraints = (MZRunMapCountConstraints)chapterDefinition.Generator.GetMZRunMapConstraints();
		MZRect extentBounds = runMap.GetExtentBounds();
		Vector2 vector = new Vector2((float)extentBounds.Right * blackHoleModeSelect.buttonSpacingX * -0.5f, 0f);
		if (mZRunMapCountConstraints.MinValidY == 0)
		{
			vector.y = (float)(-extentBounds.Top) * (blackHoleModeSelect.buttonSpacingY * 0.5f);
		}
		else if (mZRunMapCountConstraints.MaxValidY == 0)
		{
			vector.y = (float)(-extentBounds.Bottom) * (blackHoleModeSelect.buttonSpacingY * 0.5f);
		}
		else
		{
			vector.y = (float)(-(extentBounds.Top + extentBounds.Bottom)) * (blackHoleModeSelect.buttonSpacingY * 0.5f);
		}
		int num = 1;
		List<MZRunMapNode> list = new List<MZRunMapNode>(runMap.GetNodes());
		list.Sort((MZRunMapNode x, MZRunMapNode y) => runMap.GetPathToStart(x).Count.CompareTo(runMap.GetPathToStart(y).Count));
		int num2 = runMap.GetPathToStart(runMap.FindBoss()).Count - 1;
		UnityEngine.Random.state = generator.PostGenerationState;
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			MZRunMapNode mZRunMapNode = list[num3];
			UIChapterMapBlackHoleStageButton uIChapterMapBlackHoleStageButton = (mZRunMapNode.IsBoss() ? UnityEngine.Object.Instantiate(bossStageButtonPrefab) : (mZRunMapNode.IsShop() ? UnityEngine.Object.Instantiate(shopStageButtonPrefab) : (mZRunMapNode.IsTreasureChest() ? UnityEngine.Object.Instantiate(treasureChestStageButtonPrefab) : ((!mZRunMapNode.IsCosmicChest()) ? UnityEngine.Object.Instantiate(normalStageButtonPrefab) : UnityEngine.Object.Instantiate(cosmicChestStageButtonPrefab)))));
			uIChapterMapBlackHoleStageButton.transform.SetParent(blackHoleModeSelect.stageButtonsParent, worldPositionStays: true);
			uIChapterMapBlackHoleStageButton.transform.ResetLocalValues();
			uIChapterMapBlackHoleStageButton.transform.localPosition = Vector2.Scale(mZRunMapNode.GetCenter(), new Vector2(blackHoleModeSelect.buttonSpacingX, blackHoleModeSelect.buttonSpacingY)) + vector;
			BlackHoleLevelDefinition record = GameResources.Instance.levelDatabase.GetRecord<BlackHoleLevelDefinition>(nextLevelUid);
			if (doGenerate)
			{
				record = ScriptableObject.CreateInstance<BlackHoleLevelDefinition>();
				record.Mode = mode;
				record.SetChapterUid(10000);
				if (mZRunMapNode.IsNormal())
				{
					int num4 = runMap.GetPathToStart(mZRunMapNode).Count - 1;
					int itemCount = mZRunMapNode.GetItemCount(-6);
					float intensity = Mathf.Clamp01((float)num4 / (float)(num2 - 1));
					uIChapterMapBlackHoleStageButton.Seed = UnityEngine.Random.Range(-1, int.MaxValue) + 1;
					uIChapterMapBlackHoleStageButton.Generator = GeneratorUtility.GenerateNormalLevelForMode(mode, itemCount, intensity, uIChapterMapBlackHoleStageButton.Seed, availableThemeUids);
					record.Type = BlackHoleLevelDefinition.NodeType.Normal;
					record.SetRecordName(new LocalizedString("BH-" + num));
				}
				else if (mZRunMapNode.IsShop())
				{
					float intensity2 = Mathf.Clamp01((float)(runMap.GetPathToStart(mZRunMapNode).Count - 1) / (float)(num2 - 1));
					uIChapterMapBlackHoleStageButton.Seed = UnityEngine.Random.Range(-1, int.MaxValue) + 1;
					uIChapterMapBlackHoleStageButton.Generator = GeneratorUtility.GenerateShopLevelForMode(mode, intensity2, uIChapterMapBlackHoleStageButton.Seed, availableThemeUids);
					record.Type = BlackHoleLevelDefinition.NodeType.Shop;
					record.SetRecordName(new LocalizedString("BH-Shop"));
				}
				else
				{
					uIChapterMapBlackHoleStageButton.Seed = UnityEngine.Random.Range(-1, int.MaxValue) + 1;
					if (mZRunMapNode.IsBoss())
					{
						record.Type = BlackHoleLevelDefinition.NodeType.Boss;
						record.SetRecordName(new LocalizedString("BH-Boss"));
						record.SetLevelType(LevelType.Boss);
						UnityEngine.Random.InitState(uIChapterMapBlackHoleStageButton.Seed);
						BlackHoleModeBossLevel blackHoleModeBossLevel = mode.BossLevels[availableBossIndices.GetRandomItem()];
						record.SetSceneAsset(blackHoleModeBossLevel.sceneAsset);
						record.TreasureChestCount = blackHoleModeBossLevel.levelInfo.numTreasureChests;
						record.BossEncounterGuids = new string[1] { blackHoleModeBossLevel.levelInfo.bossEncounterGuid };
						record.BossLevelIndex = mode.BossLevels.IndexOf(blackHoleModeBossLevel);
					}
					else if (mZRunMapNode.IsTreasureChest())
					{
						record.Type = BlackHoleLevelDefinition.NodeType.TreasureChest;
						record.SetRecordName(new LocalizedString("Bonus Chest", "BONUS_CHEST"));
					}
					else
					{
						record.Type = BlackHoleLevelDefinition.NodeType.CosmicChest;
						record.SetRecordName(new LocalizedString("Cosmic Chest", "COSMIC_CHEST"));
					}
				}
				record.Generator = uIChapterMapBlackHoleStageButton.Generator;
				record.Seed = uIChapterMapBlackHoleStageButton.Seed;
				if (uIChapterMapBlackHoleStageButton.Generator != null)
				{
					record.TreasureChestCount = uIChapterMapBlackHoleStageButton.Generator.NumTreasureChests;
					record.SecretCount = uIChapterMapBlackHoleStageButton.Generator.NumSecrets;
					List<LightDoorData> list2 = new List<LightDoorData>();
					IMZDungeon mZDungeon = uIChapterMapBlackHoleStageButton.Generator.GetMZDungeon();
					foreach (MZRoom room in mZDungeon.GetRooms())
					{
						List<Direction> allLockedDoorDirections = room.GetAllLockedDoorDirections(mZDungeon);
						for (int num5 = 0; num5 < allLockedDoorDirections.Count; num5++)
						{
							list2.Add(new LightDoorData
							{
								guid = $"lightDoor_{room.GetCenter().ToString()}_{allLockedDoorDirections[num5]}",
								lockCount = 1
							});
						}
					}
					record.LightDoors = list2.ToArray();
				}
				GameResources.Instance.levelDatabase.AddRecord(record, nextLevelUid);
				uIChapterMapBlackHoleStageButton.levelSelect = new LevelSelect
				{
					levelUid = nextLevelUid,
					startPositionUid = -1
				};
				uIChapterMapBlackHoleStageButton.SetLevelDefinition(record);
				nextLevelUid++;
			}
			else
			{
				uIChapterMapBlackHoleStageButton.Generator = record.Generator;
				uIChapterMapBlackHoleStageButton.Seed = record.Seed;
				uIChapterMapBlackHoleStageButton.levelSelect = new LevelSelect
				{
					levelUid = nextLevelUid,
					startPositionUid = -1
				};
				uIChapterMapBlackHoleStageButton.SetLevelDefinition(record);
				nextLevelUid++;
			}
			if (mZRunMapNode.IsNormal())
			{
				uIChapterMapBlackHoleStageButton.stageNumberText.text = num.ToString();
				num++;
			}
			blackHoleStageButtons.Add(uIChapterMapBlackHoleStageButton);
			blackHoleButton.chapterMap.AddStageButton(uIChapterMapBlackHoleStageButton);
			blackHoleButton.chapterMap.nodeGraph.nodes.Add(uIChapterMapBlackHoleStageButton.GetComponent<UIChapterMapNode>());
			List<MZRunMapEdge> edges = mZRunMapNode.GetEdges();
			for (int num6 = 0; num6 < edges.Count; num6++)
			{
				UIBlackHoleModeSelect.NodeConnection key = new UIBlackHoleModeSelect.NodeConnection(mZRunMapNode.id, edges[num6].GetTargetNodeId());
				if (!dictionary.ContainsKey(key))
				{
					dictionary.Add(key, new List<UIChapterMapStageButton>());
				}
				if (!dictionary[key].Contains(uIChapterMapBlackHoleStageButton))
				{
					dictionary[key].Add(uIChapterMapBlackHoleStageButton);
				}
			}
			uIChapterMapBlackHoleStageButton.gameObject.SetActive(value: false);
		}
		component.gameObject.SetActive(value: false);
		blackHoleStageConnections = new List<UIChapterMapStageConnection>();
		foreach (UIBlackHoleModeSelect.NodeConnection key2 in dictionary.Keys)
		{
			UIChapterMapStageButton uIChapterMapStageButton = dictionary[key2][0];
			UIChapterMapStageButton uIChapterMapStageButton2 = dictionary[key2][1];
			UIChapterMapStageConnection uIChapterMapStageConnection = UnityEngine.Object.Instantiate(component);
			uIChapterMapStageConnection.stageButton1 = uIChapterMapStageButton;
			uIChapterMapStageConnection.stageButton2 = uIChapterMapStageButton2;
			uIChapterMapStageConnection.transform.SetParent(blackHoleModeSelect.connectionsParent, worldPositionStays: true);
			uIChapterMapStageConnection.transform.ResetLocalValues();
			uIChapterMapStageConnection.transform.right = (uIChapterMapStageButton2.transform.localPosition - uIChapterMapStageButton.transform.localPosition).normalized;
			uIChapterMapStageConnection.transform.localPosition = (uIChapterMapStageButton.transform.localPosition + uIChapterMapStageButton2.transform.localPosition) / 2f;
			float size = ((uIChapterMapStageConnection.transform.right.y >= 0.5f || uIChapterMapStageConnection.transform.right.y <= -0.5f) ? blackHoleModeSelect.buttonSpacingY : blackHoleModeSelect.buttonSpacingX);
			((RectTransform)uIChapterMapStageConnection.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size);
			uIChapterMapStageConnection.gameObject.SetActive(value: true);
			blackHoleStageConnections.Add(uIChapterMapStageConnection);
			uIChapterMapStageConnection.gameObject.SetActive(value: false);
			((BlackHoleLevelDefinition)uIChapterMapStageButton.LevelDefinition).AddLevelUnlock(uIChapterMapStageButton2.LevelDefinition.Uid);
			UIChapterMapNode component2 = uIChapterMapStageButton.GetComponent<UIChapterMapNode>();
			UIChapterMapNode component3 = uIChapterMapStageButton2.GetComponent<UIChapterMapNode>();
			if (!component2.connections.Contains(component3))
			{
				component2.connections.Add(component3);
			}
			if (!component3.connections.Contains(component2))
			{
				component3.connections.Add(component2);
			}
		}
		blackHoleButton.chapterMap.RefreshFoldsAndConnections();
		blackHoleGeneratingText.transform.DOKill();
		blackHoleGeneratingText.gameObject.SetActive(value: false);
		if (isNew)
		{
			AudioSource audioSource = blackHoleGenerateSound.Play();
			audioSource.DOFade(0f, 0.75f).From().SetEase(Ease.OutSine);
			float totalDuration = blackHoleIntroScaleUpDuration + blackHoleIntroScaleDownDuration;
			for (int i2 = 0; i2 < blackHoleStageButtons.Count; i2++)
			{
				UIChapterMapStageButton stageButton = blackHoleStageButtons[i2];
				Vector3 stageButtonPosition = stageButton.transform.localPosition;
				float distance = 0f;
				float angle = (float)i2 * blackHoleIntroAngleDelta;
				stageButton.GetComponent<UIJoystickButton>().disableScaling = true;
				stageButton.gameObject.SetActive(value: true);
				stageButton.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);
				stageButton.transform.localRotation = Quaternion.Euler(new Vector3(0f, 0f, blackHoleIntroSelfRotationAngles));
				Sequence sequence = DOTween.Sequence().OnUpdate(() =>
				{
					Vector3 vector2 = new Vector3(Mathf.Cos(angle * ((float)Math.PI / 180f)), Mathf.Sin(angle * ((float)Math.PI / 180f)), 0f);
					stageButton.transform.localPosition = stageButtonPosition + vector2 * distance;
				});
				sequence.Insert(0f, stageButton.transform.DOScale(blackHoleIntroTargetScale, blackHoleIntroScaleUpDuration).SetEase(blackHoleIntroScaleUpEase));
				sequence.Insert(0f, stageButton.transform.DORotate(new Vector3(0f, 0f, 0f - blackHoleIntroSelfRotationAngles), totalDuration, RotateMode.LocalAxisAdd).SetEase(blackHoleIntroSelfRotationEase));
				sequence.Insert(blackHoleIntroScaleUpDuration, stageButton.transform.DOScale(1f, blackHoleIntroScaleDownDuration).SetEase(blackHoleIntroScaleDownEase));
				sequence.Insert(0f, DOTween.To(() => distance, (float x) =>
				{
					distance = x;
				}, blackHoleIntroOutDistance, totalDuration * 0.5f).SetEase(blackHoleIntroOutDistanceEase).SetLoops(2, LoopType.Yoyo));
				sequence.Insert(0f, DOTween.To(() => angle, (float x) =>
				{
					angle = x;
				}, angle + blackHoleIntroRotationAngles, totalDuration).SetEase(blackHoleIntroRotationEase));
				sequence.Play();
				blackHoleGenerateNodeSound.Play();
				await new WaitForSeconds(blackHoleIntroStaggerDelay);
			}
			await new WaitForSeconds(totalDuration - blackHoleIntroStaggerDelay);
			for (int i2 = 0; i2 < blackHoleStageConnections.Count; i2++)
			{
				UIChapterMapStageConnection uIChapterMapStageConnection2 = blackHoleStageConnections[i2];
				uIChapterMapStageConnection2.gameObject.SetActive(value: true);
				uIChapterMapStageConnection2.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);
				uIChapterMapStageConnection2.transform.DOScale(1f, blackHoleIntroConnectionScaleDuration).SetEase(blackHoleIntroConnectionScaleEase);
				await new WaitForSeconds(blackHoleIntroConnectionStaggerDelay);
			}
			await new WaitForSeconds(blackHoleIntroConnectionScaleDuration - blackHoleIntroConnectionStaggerDelay);
			for (int num7 = 0; num7 < blackHoleStageButtons.Count; num7++)
			{
				blackHoleStageButtons[num7].GetComponent<UIJoystickButton>().disableScaling = false;
			}
			PlayerInfo.Instance.SetActiveBlackHoleMode(mode.Uid);
			PlayerInfo.Instance.SetActiveBlackHoleModeSeed(seed);
			PlayerInfo.Instance.SetActiveAvailableThemeUids(availableThemeUids);
			PlayerInfo.Instance.SetActiveAvailableBossIndices(availableBossIndices);
			PlayerInfo.Instance.UnlockLevel(blackHoleStageButtons[0].LevelDefinition.Uid);
			PlayerInfo.Instance.ActiveBlackHoleProgress.isCBFBadgeEquipped = true;
			AudioEventManager.Instance.FadeTo(audioSource, 0f, 0.75f, stopSound: true);
		}
		else
		{
			for (int num8 = 0; num8 < blackHoleStageButtons.Count; num8++)
			{
				blackHoleStageButtons[num8].gameObject.SetActive(value: true);
			}
			for (int num9 = 0; num9 < blackHoleStageConnections.Count; num9++)
			{
				blackHoleStageConnections[num9].gameObject.SetActive(value: true);
			}
		}
		backButton.gameObject.SetActive(value: true);
		homeButton.gameObject.SetActive(IsInGame);
		tabsGroup.gameObject.SetActive(value: true);
		stageSelectPanel.scrollRect.enabled = true;
		if (blackHoleButton != null)
		{
			stageSelectPanel.SetActiveChapterMap(blackHoleButton.chapterMap);
			stageSelectPanel.AutoHideDelay = -1f;
			stageSelectPanel.CheckForPendingUnlocks();
			await new WaitWhile(() => stageSelectPanel.IsShowingLevelUnlocks);
		}
		blackHoleInfoButton.gameObject.SetActive(value: true);
		blackHoleRegenButton.gameObject.SetActive(!IsInGame);
		if (UIJoystickButtonGroup.NextSelectedGroup != stageSelectPanel.blackHoleStageHeader.buttonGroup && UIJoystickButtonGroup.NextSelectedGroup != stageSelectPanel.ActiveChapterMap.buttonGroup)
		{
			UIJoystickButtonGroup.selectedGroup = stageSelectPanel.ActiveChapterMap.buttonGroup;
		}
	}

	private void BlackHoleModeSelect_ModeSelected(BlackHoleModeDefinition mode)
	{
		if (PlayerInfo.Instance.ActiveBlackHoleProgress.modeUid > -1 && mode.Uid != PlayerInfo.Instance.ActiveBlackHoleProgress.modeUid)
		{
			blackHoleDialogPopup.Show(Localization.Translations.REGENERATE_WARNING, Localization.Translations.YES_LABEL, Localization.Translations.CANCEL, () =>
			{
				PlayerInfo.Instance.AbandonActiveBlackHoleRun();
				PlayerInfo.Instance.ResetActiveBlackHoleProgress();
				Show(PanelType.BlackHoleStageSelect, mode);
			});
		}
		else
		{
			Show(PanelType.BlackHoleStageSelect, mode);
		}
	}

	private void HandleBlackHoleInfoButtonClick()
	{
		StartCoroutine(ShowBlackHoleInfo());
	}

	private IEnumerator ShowBlackHoleInfo()
	{
		blackHoleDialogPopup.Show(Localization.Translations.BH_INSTRUCTIONS_1 + "\n\n" + Localization.Translations.BH_INSTRUCTIONS_2);
		yield return new WaitWhile(() => blackHoleDialogPopup.gameObject.activeSelf);
		blackHoleDialogPopup.Show(Localization.Translations.BH_INSTRUCTIONS_3 + "\n\n" + Localization.Translations.BH_INSTRUCTIONS_4);
		yield return new WaitWhile(() => blackHoleDialogPopup.gameObject.activeSelf);
		blackHoleDialogPopup.Show(Localization.Translations.BH_INSTRUCTIONS_HARD_1 + "\n\n" + Localization.Translations.BH_INSTRUCTIONS_HARD_2);
		yield return new WaitWhile(() => blackHoleDialogPopup.gameObject.activeSelf);
		blackHoleDialogPopup.Show(Localization.Translations.BH_INSTRUCTIONS_HARD_3 ?? "");
		yield return new WaitWhile(() => blackHoleDialogPopup.gameObject.activeSelf);
	}

	private void HandleBlackHoleRegenButtonClick()
	{
		blackHoleDialogPopup.Show(Localization.Translations.REGENERATE_WARNING, Localization.Translations.YES_LABEL, Localization.Translations.CANCEL, () =>
		{
			BlackHoleModeDefinition record = GameResources.Instance.BlackHoleModeDatabase.GetRecord(PlayerInfo.Instance.ActiveBlackHoleProgress.modeUid);
			PlayerInfo.Instance.AbandonActiveBlackHoleRun();
			PlayerInfo.Instance.ResetActiveBlackHoleProgress();
			Show(PanelType.BlackHoleModeSelect);
			Show(PanelType.BlackHoleStageSelect, record);
		});
	}

	private void HandleBlackHoleDebugButtonClick()
	{
		if (ActivePanelType == PanelType.BlackHoleModeSelect)
		{
			Debug.Log("Show Debug for Black Hole Mode Select");
			blackHoleDebug.ShowGeneration();
		}
		else
		{
			Debug.Log("Show Debug for Black Hole Stage Select");
			blackHoleDebug.ShowInfo();
		}
	}

	private void BlackHoleDebug_Generated(UIBlackHoleDebug.GenerationData generationData)
	{
		PlayerInfo.Instance.ResetActiveBlackHoleProgress();
		Show(PanelType.BlackHoleStageSelect, generationData.mode, generationData.seed);
	}

	private void BlackHoleDebug_StagesUnlocked()
	{
		Show(PanelType.BlackHoleStageSelect, GameResources.Instance.BlackHoleModeDatabase.GetRecord(PlayerInfo.Instance.ActiveBlackHoleProgress.modeUid));
	}

	private void HandleUnlockBlackHoleClick()
	{
		PlayerInfo.Instance.SetSwitchState(4, state: true);
		unlockBlackHoleButton.gameObject.SetActive(value: false);
		PlayerInfo.Save();
		chapterSelectPanel.CheckForPendingUnlocks();
	}

	private void ShowPartySwapPanel(params object[] args)
	{
		backButton.gameObject.SetActive(value: true);
		homeButton.gameObject.SetActive(IsInGame);
		backButtonImage.sprite = backCloseSprite;
		partySwapPanel.gameObject.SetActive(value: true);
		openMapSFX.Play();
	}

	private void HidePartySwapPanel(PanelType nextPanel)
	{
		partySwapPanel.gameObject.SetActive(value: false);
	}

	private void ShowGeorgeScreen(params object[] args)
	{
		StartCoroutine(WaitForGeorgeScreen());
	}

	private IEnumerator WaitForGeorgeScreen()
	{
		tabsGroup.gameObject.SetActive(value: false);
		backButton.gameObject.SetActive(value: false);
		homeButton.gameObject.SetActive(value: false);
		georgeScreen.gameObject.SetActive(value: true);
		yield return new WaitWhile(() => georgeScreen.gameObject.activeSelf);
		tabsGroup.gameObject.SetActive(value: true);
		backButton.gameObject.SetActive(value: true);
		homeButton.gameObject.SetActive(IsInGame);
		if (ActivePanelType == PanelType.GeorgeScreen)
		{
			if (lastActivePanel == PanelType.ChapterSelect || lastActivePanel == PanelType.StageSelect || lastActivePanel == PanelType.EquipScreen || lastActivePanel == PanelType.BlackHoleModeSelect || lastActivePanel == PanelType.BlackHoleStageSelect)
			{
				Show(lastMapPanel, lastMapPanelArgs);
			}
			else
			{
				Show(lastActivePanel);
			}
		}
	}

	private void HideGeorgeScreen(PanelType nextPanel)
	{
		georgeScreen.gameObject.SetActive(value: false);
	}

	private void ShowEquipScreen(params object[] args)
	{
		StartCoroutine(WaitForEquipScreen());
	}

	private IEnumerator WaitForEquipScreen()
	{
		GameController.Instance.EnablePausing(this);
		GameController.Instance.PauseGame(UIPauseScreen.PanelType.Character, null, 0, true);
		yield return new WaitWhile(() => GameController.Instance.isPaused);
		GameController.Instance.DisablePausing(this);
		if (lastActivePanel == PanelType.ChapterSelect || lastActivePanel == PanelType.StageSelect || lastActivePanel == PanelType.BlackHoleModeSelect || lastActivePanel == PanelType.BlackHoleStageSelect)
		{
			Show(lastMapPanel, lastMapPanelArgs);
		}
		else
		{
			Show(lastActivePanel);
		}
	}

	private void HideEquipScreen(PanelType nextPanel)
	{
	}

	private void HandleInputChangedEvent(InputChangedEvent evt)
	{
		if (InputHelper.IsGamepad)
		{
			int num = 0;
			for (int i = 0; i < tabButtons.Length; i++)
			{
				tabButtons[i].JoystickButton.IsSelectable = false;
				if (tabButtons[i].gameObject.activeSelf)
				{
					num++;
				}
			}
			cycleButtonsParent.gameObject.SetActive(num > 1);
			backButton.GetComponent<UIJoystickButton>().IsSelectable = false;
			homeButton.GetComponent<UIJoystickButton>().IsSelectable = false;
			missionsButton.gameObject.SetActive(value: false);
			missionsText.gameObject.SetActive(value: true);
			string translation = "{[ICON_GAMEPAD_BUTTON_Y]} " + Localization.Translations.MISSIONLABEL_PLURAL;
			LocalizationManager.ApplyLocalizationParams(ref translation);
			missionsText.text = translation;
		}
		else if (InputHelper.IsAppleTVRemote)
		{
			for (int j = 0; j < tabButtons.Length; j++)
			{
				tabButtons[j].JoystickButton.IsSelectable = true;
			}
			cycleButtonsParent.gameObject.SetActive(value: false);
			backButton.GetComponent<UIJoystickButton>().IsSelectable = true;
			homeButton.GetComponent<UIJoystickButton>().IsSelectable = true;
			missionsButton.gameObject.SetActive(value: true);
			missionsText.gameObject.SetActive(value: false);
		}
		else
		{
			for (int k = 0; k < tabButtons.Length; k++)
			{
				tabButtons[k].JoystickButton.IsSelectable = true;
			}
			cycleButtonsParent.gameObject.SetActive(value: false);
			backButton.GetComponent<UIJoystickButton>().IsSelectable = true;
			homeButton.GetComponent<UIJoystickButton>().IsSelectable = true;
			missionsButton.gameObject.SetActive(value: true);
			missionsText.gameObject.SetActive(value: false);
		}
	}

	private void HandleMapTabClick()
	{
		if (!(ActiveTab == mapTabButton))
		{
			Show(lastMapPanel, lastMapPanelArgs);
		}
	}

	private void HandlePartyTabClick()
	{
		if (!(ActiveTab == partyTabButton))
		{
			Show(PanelType.PartySwap);
		}
	}

	private void HandleCraftTabClick()
	{
		if (!(ActiveTab == craftTabButton))
		{
			Show(PanelType.GeorgeScreen);
		}
	}

	private void HandleEquipTabClick()
	{
		if (!(ActiveTab == equipTabButton))
		{
			Show(PanelType.EquipScreen);
		}
	}

	private void ChapterSelectPanel_ChapterSelected(UIGalaxyMapChapterButton chapterButton)
	{
		if (chapterButton is UIGalaxyMapBlackHoleChapterButton)
		{
			Show(PanelType.BlackHoleModeSelect);
			return;
		}
		Show(PanelType.StageSelect, chapterButton.chapterUid);
	}

	private void StageSelectPanel_PlayStage(LevelDefinition levelDefinition, int startPositionUid)
	{
		UIJoystickButtonGroup.selectedGroup = null;
		StageSelected?.Invoke(levelDefinition, startPositionUid);
		UnityEngine.Object.Destroy(base.gameObject);
		if (GameController.Instance != null)
		{
			GameController.Instance.StartCoroutine(GameController.Instance.WarpToLevel(levelDefinition, startPositionUid));
		}
	}

	private void HandleMissionsClick()
	{
		if (!chapterSelectPanel.animator.IsPlaying())
		{
			missionsPopup.gameObject.SetActive(value: true);
		}
	}

	private void PrintRandomState(string context = "")
	{
		UnityEngine.Random.State state = UnityEngine.Random.state;
		string text = "Random State [" + context + "]:";
		FieldInfo[] fields = state.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			text += $"     {fieldInfo.Name}: {fieldInfo.GetValue(state)}";
		}
		Debug.LogError(text);
	}
}
