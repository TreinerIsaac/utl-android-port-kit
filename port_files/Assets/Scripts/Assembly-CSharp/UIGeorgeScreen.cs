using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Grumpyface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIGeorgeScreen : UIStageSelectBasePanel
{
	public Animator animator;

	public Camera georgeCamera;

	public UIGeorgeScreenGeorge george;

	public RawImage georgeImage;

	public Transform feedTarget;

	public Transform pukeTarget;

	public UIGeorgeScreenChromaPanel chromaPanel;

	public UIGeorgeScreenBlueprintsPanel blueprintsPanel;

	public UIGeorgeScreenChromaBar chromaBar;

	public UIGeorgeScreenBlueprintSlot blueprintSlot;

	public Button confirmButton;

	public Button clearButton;

	public Button backButton;

	public TextMeshProUGUI backText;

	public UIGeorgeScreenItemResult itemResult;

	public UIGeorgeScreenCostumeResult costumeResult;

	public UIGeorgeScreenKeepsakeResult keepsakeResult;

	[Header("Settings")]
	public bool allowCustomRecipes;

	[Header("Feeding")]
	public float apexDistance = 500f;

	[Range(0f, 1f)]
	public float apexTime = 0.5f;

	public float feedDuration = 0.75f;

	public float feedDelay = 0.25f;

	[Header("Apple TV/Controller Related")]
	public UIJoystickButtonGroup buttonGroup;

	private UIJoystickButtonGroup prevButtonGroup;

	private float georgeImageOriginalYPos;

	[Header("Audio")]
	public DelayedAudioEvent giveButtonSFX;

	public DelayedAudioEvent giveButtonVOSFX;

	public DelayedAudioEvent chewSFX;

	public DelayedAudioEvent revealSFX;

	public DelayedAudioEvent georgeAppearSFX;

	public DelayedAudioEvent georgeLeaveSFX;

	public DelayedAudioEvent georgeOpenMouthSFX;

	public DelayedAudioEvent georgeOpenMouthPukeSFX;

	public RandomAudioEvent feedSFX;

	public DelayedAudioEvent errorSound;

	private UIJoystickButton confirmJoystickButton;

	private UIJoystickButton backJoystickButton;

	private UIJoystickButton clearJoystickButton;

	private RenderTexture _utlRuntimeGeorgeRT;

	public bool IsBusy { get; private set; }

	public bool AllowGamepadShortcuts { get; set; } = true;

	private UIJoystickButton ConfirmJoystickButton
	{
		get
		{
			if (confirmJoystickButton == null)
			{
				confirmJoystickButton = confirmButton.GetComponent<UIJoystickButton>();
			}
			return confirmJoystickButton;
		}
	}

	private UIJoystickButton BackJoystickButton
	{
		get
		{
			if (backJoystickButton == null)
			{
				backJoystickButton = backButton.GetComponent<UIJoystickButton>();
			}
			return backJoystickButton;
		}
	}

	private UIJoystickButton ClearJoystickButton
	{
		get
		{
			if (clearJoystickButton == null)
			{
				clearJoystickButton = clearButton.GetComponent<UIJoystickButton>();
			}
			return clearJoystickButton;
		}
	}

	private void EnsureAndroidGeorgeRenderTexture()
	{
		if (georgeCamera == null || georgeImage == null) return;
		if (_utlRuntimeGeorgeRT == null || !_utlRuntimeGeorgeRT.IsCreated())
		{
			if (_utlRuntimeGeorgeRT != null) _utlRuntimeGeorgeRT.Release();
			_utlRuntimeGeorgeRT = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
			_utlRuntimeGeorgeRT.name = "UTL_Android_GeorgeRT";
			_utlRuntimeGeorgeRT.antiAliasing = 1;
			_utlRuntimeGeorgeRT.filterMode = FilterMode.Bilinear;
			_utlRuntimeGeorgeRT.useMipMap = false;
			_utlRuntimeGeorgeRT.autoGenerateMips = false;
			_utlRuntimeGeorgeRT.Create();
		}
		georgeCamera.targetTexture = _utlRuntimeGeorgeRT;
		georgeCamera.allowMSAA = false;
		georgeCamera.allowHDR = false;
		georgeCamera.clearFlags = CameraClearFlags.SolidColor;
		georgeCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
		georgeCamera.enabled = true;

		georgeImage.texture = _utlRuntimeGeorgeRT;
		georgeImage.material = null;
		georgeImage.color = Color.white;
		georgeImage.enabled = true;

		if (george != null)
		{
			Renderer[] rs = george.GetComponentsInChildren<Renderer>(true);
			for (int i = 0; i < rs.Length; i++)
			{
				if (rs[i] == null) continue;
				Material[] mats = rs[i].sharedMaterials;
				for (int j = 0; j < mats.Length; j++)
				{
					if (mats[j] != null) UTLAssetManager.FixMaterialShaderPublic(mats[j]);
				}
			}
		}
	}

	private void Awake()
	{
		EnsureAndroidGeorgeRenderTexture();
		georgeImageOriginalYPos = georgeImage.transform.localPosition.y;
		blueprintSlot.joystickButton.IsSelectable = false;
		ConfirmJoystickButton.IsSelectable = false;
	}

	private void OnDestroy()
	{
		if (georgeCamera != null && georgeCamera.targetTexture == _utlRuntimeGeorgeRT)
		{
			georgeCamera.targetTexture = null;
		}
		if (_utlRuntimeGeorgeRT != null)
		{
			_utlRuntimeGeorgeRT.Release();
			Object.Destroy(_utlRuntimeGeorgeRT);
			_utlRuntimeGeorgeRT = null;
		}
	}

	private void Start()
	{
		ConfirmJoystickButton.IsEnabled = false;
		itemResult.gameObject.SetActive(value: false);
		costumeResult.gameObject.SetActive(value: false);
		keepsakeResult.gameObject.SetActive(value: false);
	}

	private void OnEnable()
	{
		EnsureAndroidGeorgeRenderTexture();
		TMPro.TMP_Text[] screenTmps = GetComponentsInChildren<TMPro.TMP_Text>(true);
		for (int i = 0; i < screenTmps.Length; i++)
		{
			if (screenTmps[i] == null) continue;
			if (screenTmps[i].font != null && screenTmps[i].font.material != null)
				UTLAssetManager.FixMaterialShaderPublic(screenTmps[i].font.material);
			if (screenTmps[i].fontSharedMaterial != null)
			{
				UTLAssetManager.FixMaterialShaderPublic(screenTmps[i].fontSharedMaterial);
				screenTmps[i].SetMaterialDirty();
			}
		}
		TMPro.TMP_SubMeshUI[] screenSubs = GetComponentsInChildren<TMPro.TMP_SubMeshUI>(true);
		for (int i = 0; i < screenSubs.Length; i++)
		{
			if (screenSubs[i] != null && screenSubs[i].sharedMaterial != null)
			{
				UTLAssetManager.FixMaterialShaderPublic(screenSubs[i].sharedMaterial);
				screenSubs[i].SetMaterialDirty();
			}
		}
		chromaPanel.SlotClicked += ChromaPanel_SlotClicked;
		blueprintsPanel.SlotClicked += BlueprintsPanel_SlotClicked;
		chromaBar.SlotClicked += ChromaBar_SlotClicked;
		blueprintSlot.button.onClick.AddListener(HandleBlueprintSlotClick);
		confirmButton.onClick.AddListener(HandleConfirmClick);
		clearButton.onClick.AddListener(HandleClearClick);
		backButton.onClick.AddListener(HandleBackClick);
		blueprintsPanel.Init(PlayerInfo.Instance.Inventory);
		george.characterAnimator.Play(george.craftAppear, clearQueue: true);
		george.characterAnimator.AddToQueue(george.craftIdle);
		Vector3 localPosition = georgeImage.transform.localPosition;
		localPosition.y = georgeImageOriginalYPos - 1000f;
		georgeImage.transform.localPosition = localPosition;
		georgeImage.rectTransform.DOLocalMoveY(georgeImageOriginalYPos, 0.5f).SetEase(Ease.OutBack);
		if (GameController.Instance != null)
		{
			GameController.Instance.DisablePausing(this);
		}
		prevButtonGroup = UIJoystickButtonGroup.NextSelectedGroup;
		UIJoystickButtonGroup.selectedGroup = null;
		EventMessenger.Instance.AddListener<InputChangedEvent>(HandleInputChangedEvent);
		HandleInputChangedEvent(InputHelper.InputChanged);
		StartCoroutine(WaitForIntro());
	}

	private void OnDisable()
	{
		chromaPanel.SlotClicked -= ChromaPanel_SlotClicked;
		blueprintsPanel.SlotClicked -= BlueprintsPanel_SlotClicked;
		chromaBar.SlotClicked -= ChromaBar_SlotClicked;
		blueprintSlot.button.onClick.RemoveListener(HandleBlueprintSlotClick);
		confirmButton.onClick.RemoveListener(HandleConfirmClick);
		clearButton.onClick.RemoveListener(HandleClearClick);
		backButton.onClick.RemoveListener(HandleBackClick);
		blueprintsPanel.Init(null);
		HandleClearClick();
		if (GameController.Instance != null)
		{
			GameController.Instance.EnablePausing(this);
		}
		EventMessenger.Instance.RemoveListener<InputChangedEvent>(HandleInputChangedEvent);
		UIJoystickButtonGroup.selectedGroup = prevButtonGroup;
	}

	private void Update()
	{
		if (!InputHelper.IsControllerOrKeyboard || !AllowGamepadShortcuts)
		{
			return;
		}
		if (!IsBusy && InputHelper.GetControllerButtonDown("Back"))
		{
			if (blueprintSlot.BlueprintDefinition != null)
			{
				HandleBlueprintSlotClick();
			}
			else
			{
				HandleBackClick();
			}
		}
		else if (InputHelper.IsMouseAndKeyboard && !IsBusy && ConfirmJoystickButton.IsEnabled && !ConfirmJoystickButton.IsSelected && InputHelper.GetControllerButtonDown("UISubmit"))
		{
			HandleConfirmClick();
		}
	}

	private IEnumerator WaitForIntro()
	{
		georgeAppearSFX.Play();
		yield return new WaitWhile(() => animator.IsPlaying());
		ConfirmJoystickButton.IsEnabled = false;
		BackJoystickButton.IsEnabled = true;
		ClearJoystickButton.IsEnabled = true;
		blueprintSlot.joystickButton.IsEnabled = true;
		chromaPanel.SetEnabled(enable: true);
		blueprintsPanel.SetEnabled(enable: true);
		chromaBar.SetEnabled(enable: true);
		buttonGroup.SelectedIndex = buttonGroup.initialSelectedIndex;
		UIJoystickButtonGroup.selectedGroup = buttonGroup;
	}

	private void SetBlueprintSlot(BlueprintDefinition blueprintDefinition)
	{
		if (!(blueprintDefinition != blueprintSlot.BlueprintDefinition))
		{
			return;
		}
		ClearBlueprintSlot();
		chromaPanel.ResetAll();
		chromaBar.ResetAll();
		blueprintSlot.Init(blueprintDefinition);
		backText.text = UTLLocalizationUtility.ApplyLocalizationParamsToTranslation("{[ICON_GAMEPAD_BUTTON_B]} " + Localization.Translations.CANCEL);
		for (int i = 0; i < blueprintDefinition.ingredients.Length; i++)
		{
			BlueprintIngredient blueprintIngredient = blueprintDefinition.ingredients[i];
			int count = blueprintIngredient.count;
			int itemCount = PlayerInfo.Instance.Inventory.GetItemCount(blueprintIngredient.itemUid);
			int amount = Mathf.Min(count, itemCount);
			chromaBar.AddChroma(blueprintIngredient.itemUid, amount);
			UIGeorgeScreenChromaBarSlot slotForChroma = chromaBar.GetSlotForChroma(blueprintIngredient.itemUid);
			slotForChroma.ShowZero = true;
			slotForChroma.ShowNeeded = true;
			slotForChroma.NeededCount = count;
			slotForChroma.transform.DOScale(1.25f, 0.15f).SetLoops(2, LoopType.Yoyo).SetEase(Ease.OutSine);
		}
		if (HasRequiredIngredients())
		{
			if (!george.characterAnimator.IsPlaying(george.craftFeedIntro) && !george.characterAnimator.IsPlaying(george.craftFeedLoop))
			{
				georgeOpenMouthSFX.Play();
				george.characterAnimator.Play(george.craftFeedIntro, clearQueue: true);
				george.characterAnimator.AddToQueue(george.craftFeedLoop);
			}
			ConfirmJoystickButton.IsEnabled = true;
			buttonGroup.ButtonsAllowed = new List<UIJoystickButton> { ConfirmJoystickButton };
			buttonGroup.SelectedButton = ConfirmJoystickButton;
		}
		else if (george.characterAnimator.IsPlaying(george.craftFeedIntro) || george.characterAnimator.IsPlaying(george.craftFeedLoop))
		{
			george.characterAnimator.Play(george.craftCancelFeed, clearQueue: true);
			george.characterAnimator.AddToQueue(george.craftIdle);
		}
		else
		{
			george.characterAnimator.Play(george.craftIdle, clearQueue: true);
		}
	}

	private void ClearBlueprintSlot()
	{
		if (!(blueprintSlot.BlueprintDefinition != null))
		{
			return;
		}
		UIGeorgeScreenBlueprintsPanelSlot uIGeorgeScreenBlueprintsPanelSlot = blueprintsPanel.GetBlueprintSlot(blueprintSlot.BlueprintDefinition.Uid);
		chromaPanel.ResetAll();
		chromaBar.ResetAll();
		blueprintSlot.Init(null);
		backText.text = UTLLocalizationUtility.ApplyLocalizationParamsToTranslation("{[ICON_GAMEPAD_BUTTON_B]} " + Localization.Translations.RETURN);
		ConfirmJoystickButton.IsEnabled = false;
		if (buttonGroup.ButtonsAllowed != null)
		{
			buttonGroup.ButtonsAllowed = null;
			if (uIGeorgeScreenBlueprintsPanelSlot != null)
			{
				buttonGroup.SelectedButton = uIGeorgeScreenBlueprintsPanelSlot.joystickButton;
			}
			else
			{
				buttonGroup.SelectedIndex = buttonGroup.initialSelectedIndex;
			}
		}
	}

	private bool HasRequiredIngredients()
	{
		if (blueprintSlot.BlueprintDefinition == null)
		{
			return false;
		}
		for (int i = 0; i < blueprintSlot.BlueprintDefinition.ingredients.Length; i++)
		{
			if (chromaBar.GetSlotForChroma(blueprintSlot.BlueprintDefinition.ingredients[i].itemUid).Count < blueprintSlot.BlueprintDefinition.ingredients[i].count)
			{
				return false;
			}
		}
		return true;
	}

	private IEnumerator FeedSequence(BlueprintDefinition blueprintDefinition)
	{
		if (blueprintDefinition == null)
		{
			yield break;
		}
		IsBusy = true;
		ConfirmJoystickButton.IsEnabled = false;
		BackJoystickButton.IsEnabled = false;
		ClearJoystickButton.IsEnabled = false;
		blueprintSlot.joystickButton.IsEnabled = false;
		backText.gameObject.SetActive(value: false);
		chromaPanel.SetEnabled(enable: false);
		blueprintsPanel.SetEnabled(enable: false);
		chromaBar.SetEnabled(enable: false);
		base.StageSelect.AllowGamepadShortcuts = false;
		buttonGroup.SelectedButton = null;
		buttonGroup.ButtonsAllowed = null;
		for (int i = 0; i < chromaBar.Slots.Length; i++)
		{
			chromaBar.Slots[i].ShowZero = false;
			chromaBar.Slots[i].ShowNeeded = false;
		}
		for (int j = 0; j < chromaBar.Slots.Length; j++)
		{
			if (chromaBar.Slots[j].Count > 0)
			{
				chromaBar.Slots[j].animator.enabled = true;
				chromaBar.Slots[j].animator.Play("intro", 0, 0f);
			}
		}
		yield return new WaitForSeconds(1.25f);
		for (int k = 0; k < chromaBar.Slots.Length; k++)
		{
			if (chromaBar.Slots[k].Count > 0)
			{
				chromaBar.Slots[k].animator.enabled = false;
			}
		}
		for (int l = 0; l < blueprintSlot.BlueprintDefinition.ingredients.Length; l++)
		{
			PlayerInfo.Instance.Inventory.RemoveItem(blueprintSlot.BlueprintDefinition.ingredients[l].itemUid, blueprintSlot.BlueprintDefinition.ingredients[l].count);
		}
		chromaPanel.ResetAll();
		blueprintSlot.Init(null);
		if (!blueprintDefinition.IsMultiUse)
		{
			PlayerInfo.Instance.Inventory.RemoveItem(blueprintDefinition.Uid);
		}
		int lastSlotIndex = 0;
		for (int num = chromaBar.Slots.Length - 1; num >= 0; num--)
		{
			if (chromaBar.Slots[num].Count > 0)
			{
				lastSlotIndex = num;
				break;
			}
		}
		List<UIGeorgeScreenChromaBarSlot> slotList = new List<UIGeorgeScreenChromaBarSlot>();
		for (int m = 0; m < chromaBar.Slots.Length; m++)
		{
			UIGeorgeScreenChromaBarSlot slot = chromaBar.Slots[m];
			if (slot.Count > 0)
			{
				while (slot.Count > 0)
				{
					StartCoroutine(FeedChromaFromSlot(slot, slotList, m == lastSlotIndex && slot.Count == 1));
					slot.Count--;
					yield return new WaitForSeconds(feedDelay);
				}
				if (m < chromaBar.Slots.Length - 1 && chromaBar.Slots[m + 1].Count <= 0)
				{
					yield return new WaitForSeconds(feedDelay);
				}
			}
		}
		yield return new WaitWhile(() => slotList.Count > 0);
		chromaBar.ResetAll();
		george.characterAnimator.AddToQueue(george.craftIdle);
		yield return StartCoroutine(WaitForReward(blueprintDefinition));
		BackJoystickButton.IsEnabled = true;
		ClearJoystickButton.IsEnabled = true;
		blueprintSlot.joystickButton.IsEnabled = true;
		chromaPanel.SetEnabled(enable: true);
		blueprintsPanel.SetEnabled(enable: true);
		chromaBar.SetEnabled(enable: true);
		base.StageSelect.AllowGamepadShortcuts = true;
		backText.gameObject.SetActive(InputHelper.IsController);
		backText.text = UTLLocalizationUtility.ApplyLocalizationParamsToTranslation("{[ICON_GAMEPAD_BUTTON_B]} " + Localization.Translations.RETURN);
		buttonGroup.SelectedIndex = buttonGroup.initialSelectedIndex;
		IsBusy = false;
	}

	private IEnumerator FeedChromaFromSlot(UIGeorgeScreenChromaBarSlot slot, List<UIGeorgeScreenChromaBarSlot> slotList, bool isLast)
	{
		if (slot != null && slot.icon.enabled)
		{
			slotList.Add(slot);
			GameObject chromaIcon = Object.Instantiate(slot.icon.gameObject);
			chromaIcon.transform.SetParent(slot.icon.transform.parent, worldPositionStays: false);
			Rect rect = ((RectTransform)chromaIcon.transform).rect;
			RectTransform obj = (RectTransform)chromaIcon.transform;
			Vector2 anchorMin = (((RectTransform)chromaIcon.transform).anchorMax = new Vector2(0.5f, 0.5f));
			obj.anchorMin = anchorMin;
			((RectTransform)chromaIcon.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rect.width);
			((RectTransform)chromaIcon.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rect.height);
			chromaIcon.transform.SetParent(base.transform, worldPositionStays: true);
			for (int i = 0; i < chromaIcon.transform.childCount; i++)
			{
				chromaIcon.transform.GetChild(i).gameObject.SetActive(value: true);
			}
			Vector3 vector2 = base.transform.InverseTransformPoint(feedTarget.position);
			Sequence sequence = DOTween.Sequence();
			sequence.Append(chromaIcon.transform.DOLocalMoveX(Mathf.Max(vector2.x + apexDistance, chromaIcon.transform.localPosition.x + 200f), feedDuration * apexTime).SetEase(Ease.OutSine));
			sequence.Append(chromaIcon.transform.DOLocalMoveX(vector2.x, feedDuration * (1f - apexTime)).SetEase(Ease.InCubic));
			sequence.Insert(0f, chromaIcon.transform.DOLocalMoveY(vector2.y, feedDuration).SetEase(Ease.Linear));
			yield return sequence.Play().WaitForCompletion();
			chromaIcon.GetComponent<Image>().enabled = false;
			ParticleSystem[] componentsInChildren = chromaIcon.GetComponentsInChildren<ParticleSystem>();
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				componentsInChildren[j].EnableEmission(enabled: false);
			}
			chromaIcon.GetComponentInChildren<TrailRenderer>().enabled = false;
			SelfDestruct selfDestruct = chromaIcon.gameObject.AddComponent<SelfDestruct>();
			selfDestruct.destructType = SelfDestructType.Destroy;
			selfDestruct.Lifetime = 1.5f;
			if (isLast)
			{
				feedSFX.Play();
				chewSFX.Play();
				george.characterAnimator.Play(george.craftFeedChew, clearQueue: true);
			}
			else
			{
				feedSFX.Play();
				george.characterAnimator.PlayFromFrame(george.craftFeedHit, 0, clearQueue: true);
				george.characterAnimator.AddToQueue(george.craftFeedLoop);
			}
			slotList.Remove(slot);
		}
	}

	private IEnumerator WaitForReward(BlueprintDefinition blueprintDefinition)
	{
		AnimatorEventListener animatorEventListener = ((CharacterAnimator3d)george.characterAnimator).AnimatorEventListener;
		yield return new WaitForAnimationEvent(animatorEventListener, "puke");
		georgeOpenMouthPukeSFX.Play();
		Reward[] rewards = ((!blueprintDefinition.IsRandomReward) ? blueprintDefinition.rewards : new Reward[1] { blueprintDefinition.rewards.GetRandomElement() });
		for (int i = 0; i < rewards.Length; i++)
		{
			revealSFX.Play();
			Reward reward = rewards[i];
			if (reward.type != RewardType.Item)
			{
				continue;
			}
			switch (reward.item.itemType)
			{
			case ItemType.Keepsake:
			{
				KeepsakeData keepsakeData = KeepsakeFactory.GenerateKeepsakeData(reward.item);
				keepsakeResult.Init(keepsakeData);
				keepsakeResult.parentTransform.localPosition = keepsakeResult.parentTransform.InverseTransformPoint(pukeTarget.position);
				keepsakeResult.gameObject.SetActive(value: true);
				keepsakeResult.parentTransform.DOLocalMove(Vector3.zero, 0.25f).SetEase(Ease.OutBack);
				Sequence sequence2 = DOTween.Sequence();
				sequence2.Append(keepsakeResult.parentTransform.DOLocalMoveX(200f, 0.3f).SetEase(Ease.OutSine));
				sequence2.Append(keepsakeResult.parentTransform.DOLocalMoveX(0f, 0.2f).SetEase(Ease.InCubic));
				sequence2.Insert(0f, keepsakeResult.parentTransform.DOLocalMoveY(0f, 0.5f).SetEase(Ease.Linear));
				sequence2.Play();
				keepsakeResult.backing.DOFade(0.5f, 0.25f).SetEase(Ease.OutSine).SetDelay(0.5f);
				yield return new WaitForSeconds(2f);
				yield return keepsakeResult.icon.material.DOFloat(0f, "_FillOpacity", 1f).WaitForCompletion();
				yield return keepsakeResult.icon.material.DOFloat(0f, "_RainbowOpacity", 1f).WaitForCompletion();
				yield return new WaitWhile(() => keepsakeResult.animator.IsNamed("intro"));
				keepsakeResult.backing.DOFade(0f, 0.3333f).SetEase(Ease.OutSine);
				keepsakeResult.animator.Play("outro");
				yield return new WaitWhile(() => keepsakeResult.animator.IsPlaying());
				keepsakeResult.gameObject.SetActive(value: false);
				PlayerInfo.Instance.Inventory.AddKeepsake(keepsakeData);
				PlayerInfo.Save();
				UIKeepsakePickupPopup keepsakePickupPopup = ((NewUICanvas.Instance != null) ? NewUICanvas.Instance.keepsakePickupPopup : ((TitleScreenCanvas.Instance != null) ? TitleScreenCanvas.Instance.keepsakePickupPopup : null));
				if (keepsakePickupPopup != null)
				{
					keepsakePickupPopup.Init(keepsakeData);
					keepsakePickupPopup.gameObject.SetActive(value: true);
					keepsakePickupPopup.transform.SetAsLastSibling();
					keepsakePickupPopup.transform.SetSiblingIndex(base.transform.parent.GetSiblingIndex() + 1);
					yield return keepsakePickupPopup.WaitForExit();
					keepsakePickupPopup.transform.SetAsFirstSibling();
				}
				break;
			}
			case ItemType.Consumable:
			case ItemType.QuestItem:
			case ItemType.Costume:
			{
				UIGeorgeScreenItemResult activeItemResult = ((reward.item.itemType == ItemType.Costume) ? costumeResult : itemResult);
				activeItemResult.Init(reward.item);
				activeItemResult.parentTransform.localPosition = activeItemResult.parentTransform.InverseTransformPoint(pukeTarget.position);
				activeItemResult.gameObject.SetActive(value: true);
				activeItemResult.parentTransform.DOLocalMove(Vector3.zero, 0.25f).SetEase(Ease.OutBack);
				Sequence sequence = DOTween.Sequence();
				sequence.Append(activeItemResult.parentTransform.DOLocalMoveX(200f, 0.3f).SetEase(Ease.OutSine));
				sequence.Append(activeItemResult.parentTransform.DOLocalMoveX(0f, 0.2f).SetEase(Ease.InCubic));
				sequence.Insert(0f, activeItemResult.parentTransform.DOLocalMoveY(0f, 0.5f).SetEase(Ease.Linear));
				sequence.Play();
				activeItemResult.backing.DOFade(0.5f, 0.25f).SetEase(Ease.OutSine).SetDelay(0.5f);
				yield return new WaitForSeconds(2f);
				yield return activeItemResult.icon.material.DOFloat(0f, "_FillOpacity", 1f).WaitForCompletion();
				yield return activeItemResult.icon.material.DOFloat(0f, "_RainbowOpacity", 1f).WaitForCompletion();
				yield return new WaitWhile(() => activeItemResult.animator.IsNamed("intro"));
				activeItemResult.backing.DOFade(0f, 0.3333f).SetEase(Ease.OutSine);
				activeItemResult.animator.Play("outro");
				yield return new WaitWhile(() => activeItemResult.animator.IsPlaying());
				activeItemResult.gameObject.SetActive(value: false);
				PlayerInfo.Instance.Inventory.AddItem(reward.item.itemUid, 1);
				PlayerInfo.Save();
				UIItemPickupPopup itemPickupPopup = ((reward.item.itemType != ItemType.Costume) ? ((NewUICanvas.Instance != null) ? NewUICanvas.Instance.itemPickupPopup : ((TitleScreenCanvas.Instance != null) ? TitleScreenCanvas.Instance.itemPickupPopup : null)) : ((NewUICanvas.Instance != null) ? NewUICanvas.Instance.costumePickupPopup : ((TitleScreenCanvas.Instance != null) ? TitleScreenCanvas.Instance.costumePickupPopup : null)));
				if (itemPickupPopup != null)
				{
					itemPickupPopup.Init(reward.item.itemUid);
					itemPickupPopup.gameObject.SetActive(value: true);
					itemPickupPopup.transform.SetAsLastSibling();
					itemPickupPopup.transform.SetSiblingIndex(base.transform.parent.GetSiblingIndex() + 1);
					yield return itemPickupPopup.WaitForExit();
					itemPickupPopup.transform.SetAsFirstSibling();
				}
				break;
			}
			}
		}
	}

	private void ChromaPanel_SlotClicked(UIGeorgeScreenChromaPanelSlot slot)
	{
		if (!(blueprintSlot.BlueprintDefinition != null) && allowCustomRecipes && slot.CountWithOffset > 0)
		{
			slot.RemoveChroma(1);
			chromaBar.AddChroma(slot.chromaType);
		}
	}

	private void BlueprintsPanel_SlotClicked(UIGeorgeScreenBlueprintsPanelSlot slot)
	{
		if (slot.BlueprintItem != null && slot.BlueprintItem.itemCount > 0)
		{
			SetBlueprintSlot((BlueprintDefinition)slot.BlueprintItem.itemDef);
		}
	}

	private void ChromaBar_SlotClicked(UIGeorgeScreenChromaBarSlot slot)
	{
		if (!(blueprintSlot.BlueprintDefinition != null) && allowCustomRecipes && slot.Count > 0)
		{
			slot.Count--;
			chromaPanel.AddChroma(slot.chromaType);
		}
	}

	private void HandleBlueprintSlotClick()
	{
		if (blueprintSlot.BlueprintDefinition != null)
		{
			ClearBlueprintSlot();
			if (george.characterAnimator.IsPlaying(george.craftFeedIntro) || george.characterAnimator.IsPlaying(george.craftFeedLoop))
			{
				george.characterAnimator.Play(george.craftCancelFeed, clearQueue: true);
				george.characterAnimator.AddToQueue(george.craftIdle);
			}
			else
			{
				george.characterAnimator.Play(george.craftIdle, clearQueue: true);
			}
		}
	}

	private void HandleConfirmClick()
	{
		if (blueprintSlot.BlueprintDefinition != null)
		{
			if (HasRequiredIngredients())
			{
				giveButtonSFX.Play();
				giveButtonVOSFX.Play();
				StartCoroutine(FeedSequence(blueprintSlot.BlueprintDefinition));
			}
			else
			{
				Debug.Log("Insufficient ingredients");
				errorSound.Play();
			}
		}
		else
		{
			if (!allowCustomRecipes)
			{
				return;
			}
			Debug.Log("Feed the chroma to George");
			for (int i = 0; i < chromaBar.Slots.Length; i++)
			{
				if (chromaBar.Slots[i].Count > 0)
				{
					PlayerInfo.Instance.Inventory.RemoveItem(chromaBar.Slots[i].chromaType, chromaBar.Slots[i].Count);
				}
			}
			chromaPanel.ResetAll();
			chromaBar.ResetAll();
		}
	}

	private void HandleClearClick()
	{
		ClearBlueprintSlot();
		if (george.characterAnimator.IsPlaying(george.craftFeedIntro) || george.characterAnimator.IsPlaying(george.craftFeedLoop))
		{
			george.characterAnimator.Play(george.craftCancelFeed, clearQueue: true);
			george.characterAnimator.AddToQueue(george.craftIdle);
		}
	}

	private void HandleBackClick()
	{
		StartCoroutine(Close());
	}

	private void HandleInputChangedEvent(InputChangedEvent evt)
	{
		if (InputHelper.IsGamepad)
		{
			clearButton.gameObject.SetActive(value: false);
			backButton.gameObject.SetActive(value: false);
			backText.gameObject.SetActive(value: true);
			backText.text = UTLLocalizationUtility.ApplyLocalizationParamsToTranslation("{[ICON_GAMEPAD_BUTTON_B]} " + ((blueprintSlot.BlueprintDefinition != null) ? Localization.Translations.CANCEL : Localization.Translations.RETURN));
		}
		else if (InputHelper.IsAppleTVRemote)
		{
			clearButton.gameObject.SetActive(value: false);
			backButton.gameObject.SetActive(value: false);
			backText.gameObject.SetActive(value: true);
			backText.text = UTLLocalizationUtility.ApplyLocalizationParamsToTranslation("{[ICON_GAMEPAD_BUTTON_B]} " + ((blueprintSlot.BlueprintDefinition != null) ? Localization.Translations.CANCEL : Localization.Translations.RETURN));
		}
		else
		{
			clearButton.gameObject.SetActive(value: true);
			backButton.gameObject.SetActive(value: true);
			backText.gameObject.SetActive(value: false);
		}
	}

	private IEnumerator Close()
	{
		georgeLeaveSFX.Play();
		ConfirmJoystickButton.IsEnabled = false;
		BackJoystickButton.IsEnabled = false;
		ClearJoystickButton.IsEnabled = false;
		backText.gameObject.SetActive(value: false);
		blueprintSlot.joystickButton.IsEnabled = false;
		chromaPanel.SetEnabled(enable: false);
		blueprintsPanel.SetEnabled(enable: false);
		chromaBar.SetEnabled(enable: false);
		animator.Play("outro");
		animator.Update(0f);
		george.characterAnimator.Play(george.craftReturn, clearQueue: true);
		georgeImage.rectTransform.DOLocalMoveY(georgeImageOriginalYPos - 1000f, 0.5f).SetEase(Ease.InBack);
		yield return new WaitWhile(() => animator.IsPlaying());
		base.gameObject.SetActive(value: false);
	}
}
