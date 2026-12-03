using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Grumpyface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIRosesRoomQuickEquip : MonoBehaviour
{
	public Image backingFade;

	public RectTransform popupParent;

	public TextMeshProUGUI headerText;

	public TextMeshProUGUI itemNameText;

	public TextMeshProUGUI itemDescriptionText;

	public TextMeshProUGUI footerText;

	public Image itemIcon;

	[Header("Buttons")]
	public RectTransform buttonsParent;

	public UIRosesRoomQuickEquipButton buttonPrototype;

	[Space]
	public Button recycleButton;

	public TextMeshProUGUI recycleButtonText;

	[Header("Other")]
	public UIJoystickButtonGroup buttonGroup;

	public UIRosesRoomQuickEquipChooseBadge chooseBadgePopup;

	public UICurrencyText currencyText;

	public DelayedAudioEvent recycleSound;

	[Header("Audio")]
	public DelayedAudioEvent introSound;

	public DelayedAudioEvent selectSound;

	private UIJoystickButtonGroup prevButtonGroup;

	private EasyPool<UIRosesRoomQuickEquipButton> buttonPool;

	private void Awake()
	{
		buttonPool = new EasyPool<UIRosesRoomQuickEquipButton>(buttonPrototype, 4, buttonsParent);
		chooseBadgePopup.gameObject.SetActive(value: false);
	}

	
        // UTL_QUICKEQUIP_LATEUPDATE
        private bool _utlIsClosing = false;
        private void LateUpdate()
        {
                if (!_utlIsClosing && gameObject.activeInHierarchy)
                {
                        EnsureQuickEquipButtonsVisibleAndClickable();
                }
        }

        private void OnEnable()
	{
		_utlIsClosing = false;
                prevButtonGroup = UIJoystickButtonGroup.NextSelectedGroup;
		UIJoystickButtonGroup.selectedGroup = null;
		UTLAssetManager.FixTmpHierarchy(gameObject, true);
		StartCoroutine(WaitForIntro());
	}

	private void OnDisable()
	{
		while (buttonPool.ActiveItems.Count > 0)
		{
			buttonPool.ActiveItems.GetLastItem().Clicked -= HandleButtonClicked;
			buttonPool.ReturnItemToPool(buttonPool.ActiveItems.GetLastItem());
		}
		buttonGroup.RemoveAllButtons();
		UIJoystickButtonGroup.selectedGroup = prevButtonGroup;
	}

	public void Init(Keepsake keepsake)
	{
		while (buttonPool.ActiveItems.Count > 0)
		{
			buttonPool.ActiveItems.GetLastItem().Clicked -= HandleButtonClicked;
			buttonPool.ReturnItemToPool(buttonPool.ActiveItems.GetLastItem());
		}
		buttonGroup.RemoveAllButtons();
		headerText.text = Localization.Translations.YOU_GOT.Replace("{0}", "").TrimEnd();
		itemNameText.text = keepsake.KeepsakeDefinition.itemName.GetTranslation();
		itemNameText.color = keepsake.Rarity.color;
		itemDescriptionText.text = keepsake.KeepsakeDefinition.itemDescription.GetTranslation();
		footerText.gameObject.SetActive(value: true);
		UTLAssetManager.Instance.LoadSpriteForImage(keepsake.KeepsakeDefinition.guiSpriteAsset, "GUI_SpriteAtlas", itemIcon);
		List<PlayerCharacter2> list = new List<PlayerCharacter2>();
		for (int i = 0; i < PlayerInfo.Instance.Party.Count; i++)
		{
			PlayerCharacter2 playerCharacter = PlayerInfo.Instance.Party[i];
			if (playerCharacter.PlayerCharacterDefinition.HasKeepsakeType(keepsake.KeepsakeDefinition.type))
			{
				list.Add(playerCharacter);
			}
		}
		for (int j = 0; j < list.Count; j++)
		{
			PlayerCharacter2 character = list[j];
			UIRosesRoomQuickEquipButton itemFromPool = buttonPool.GetItemFromPool();
			itemFromPool.Init(keepsake, character);
			itemFromPool.transform.SetParent(buttonsParent, worldPositionStays: false);
			itemFromPool.JoystickButton.IsEnabled = true;
			buttonGroup.AddButton(itemFromPool.JoystickButton);
		}
		recycleButtonText.text = $"{Localization.Translations.RR_TRADEFOR}\n+{25}<sprite name=icon_lightBit_blue>";
		recycleButton.transform.SetAsLastSibling();
		recycleButton.GetComponent<UIJoystickButton>().IsEnabled = true;
		buttonGroup.AddButton(recycleButton.GetComponent<UIJoystickButton>());
                EnsureQuickEquipSignFontSizes();
                UTLAssetManager.FixTmpHierarchy(gameObject, true);
                EnsureQuickEquipButtonsVisibleAndClickable();
	}

	public void Init(BadgeDefinition badge)
	{
		while (buttonPool.ActiveItems.Count > 0)
		{
			buttonPool.ActiveItems.GetLastItem().Clicked -= HandleButtonClicked;
			buttonPool.ReturnItemToPool(buttonPool.ActiveItems.GetLastItem());
		}
		buttonGroup.RemoveAllButtons();
		headerText.text = Localization.Translations.YOU_GOT_THE.Replace("{0}", "").TrimEnd();
		itemNameText.text = badge.itemName.GetTranslation();
		itemDescriptionText.text = UTLParseHelper.GetBadgeDescriptionText(badge);
		footerText.gameObject.SetActive(value: false);
		UTLAssetManager.Instance.LoadSpriteForImage(badge.guiSpriteAsset, "GUI_SpriteAtlas", itemIcon);
		for (int num = PlayerInfo.Instance.Party.Count - 1; num >= 0; num--)
		{
			PlayerCharacter2 character = PlayerInfo.Instance.Party[num];
			UIRosesRoomQuickEquipButton itemFromPool = buttonPool.GetItemFromPool();
			itemFromPool.Init(badge, character);
			itemFromPool.transform.SetParent(buttonsParent, worldPositionStays: false);
			itemFromPool.JoystickButton.IsEnabled = true;
			buttonGroup.AddButton(itemFromPool.JoystickButton);
		}
		recycleButtonText.text = $"{Localization.Translations.RR_TRADEFOR}\n+{25}<sprite name=icon_lightBit_blue>";
		recycleButton.transform.SetAsLastSibling();
		recycleButton.GetComponent<UIJoystickButton>().IsEnabled = true;
		buttonGroup.AddButton(recycleButton.GetComponent<UIJoystickButton>());
                EnsureQuickEquipSignFontSizes();
                UTLAssetManager.FixTmpHierarchy(gameObject, true);
                EnsureQuickEquipButtonsVisibleAndClickable();
	}

	
        private void EnsureQuickEquipSignFontSizes()
        {
                TMPro.TMP_Text[] qeTexts = GetComponentsInChildren<TMPro.TMP_Text>(true);
                for (int ti = 0; ti < qeTexts.Length; ti++)
                {
                        TMPro.TMP_Text qt = qeTexts[ti];
                        if (qt == null) continue;
                        if (qt.fontSize < 34f && qt.text != null && (qt.text.Contains("+") || qt.text.Contains("-")))
                        {
                                qt.enableAutoSizing = false;
                                qt.fontSize = 36f;
                        }
                }
        }

        // UTL_QUICKEQUIP_LAYOUT_FIX_V2
        private void EnsureQuickEquipButtonsVisibleAndClickable()
        {
                if (popupParent != null)
                {
                        popupParent.localScale = Vector3.one;
                }

                System.Collections.Generic.List<RectTransform> allBtns = new System.Collections.Generic.List<RectTransform>();
                int activeCount = (buttonPool != null && buttonPool.ActiveItems != null) ? buttonPool.ActiveItems.Count : 0;
                for (int k = 0; k < activeCount; k++)
                {
                        UIRosesRoomQuickEquipButton btn = buttonPool.ActiveItems[k];
                        if (btn == null) continue;
                        btn.gameObject.SetActive(true);
                        btn.transform.localScale = Vector3.one;
                        if (btn.button != null) btn.button.interactable = true;
                        btn.Clicked -= HandleButtonClicked;
                        btn.Clicked += HandleButtonClicked;
                        RectTransform rt = btn.GetComponent<RectTransform>();
                        if (rt != null) allBtns.Add(rt);
                }

                if (recycleButton != null)
                {
                        recycleButton.gameObject.SetActive(true);
                        recycleButton.interactable = true;
                        recycleButton.transform.localScale = Vector3.one;
                        recycleButton.onClick.RemoveListener(HandleRecycleButtonClicked);
                        recycleButton.onClick.AddListener(HandleRecycleButtonClicked);
                        RectTransform rrt = recycleButton.GetComponent<RectTransform>();
                        if (rrt != null) allBtns.Add(rrt);
                }

                if (buttonsParent != null)
                {
                        buttonsParent.gameObject.SetActive(true);
                        buttonsParent.localScale = Vector3.one;

                        // Disable GridLayoutGroup so Unity doesn't squash or hide children
                        UnityEngine.UI.GridLayoutGroup grid = buttonsParent.GetComponent<UnityEngine.UI.GridLayoutGroup>();
                        if (grid != null) grid.enabled = false;
                        UnityEngine.UI.ContentSizeFitter csf = buttonsParent.GetComponent<UnityEngine.UI.ContentSizeFitter>();
                        if (csf != null) csf.enabled = false;

                        UnityEngine.UI.LayoutElement parentLe = buttonsParent.GetComponent<UnityEngine.UI.LayoutElement>() ?? buttonsParent.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                        parentLe.minHeight = 250f;
                        parentLe.preferredHeight = 260f;
                        parentLe.minWidth = 1750f;
                        parentLe.preferredWidth = 1850f;

                        buttonsParent.sizeDelta = new Vector2(1850f, 260f);

                        int n = allBtns.Count;
                        if (n > 0)
                        {
                                float btnW = (n <= 3) ? 480f : 380f;
                                float btnH = 220f;
                                float gap = 36f;
                                float totalW = n * btnW + (n - 1) * gap;
                                float startX = -totalW * 0.5f + btnW * 0.5f;

                                for (int i = 0; i < n; i++)
                                {
                                        RectTransform rt = allBtns[i];
                                        rt.anchorMin = new Vector2(0.5f, 0.5f);
                                        rt.anchorMax = new Vector2(0.5f, 0.5f);
                                        rt.pivot = new Vector2(0.5f, 0.5f);
                                        rt.localScale = Vector3.one;
                                        rt.sizeDelta = new Vector2(btnW, btnH);
                                        rt.anchoredPosition = new Vector2(startX + i * (btnW + gap), 0f);
                                }
                        }
                }
        }

        private IEnumerator WaitForIntro()
	{
		EnsureQuickEquipButtonsVisibleAndClickable();
                backingFade.color = Color.clear;
		popupParent.localScale = new Vector3(0.1f, 0.1f, 0.1f);
		currencyText.RectTransform.anchoredPosition = new Vector2(currencyText.RectTransform.rect.width, currencyText.RectTransform.anchoredPosition.y);
		introSound.Play();
		Sequence sequence = DOTween.Sequence().SetUpdate(true);
		sequence.Insert(0f, backingFade.DOFade(0.65f, 0.25f).SetEase(Ease.OutSine));
		sequence.Insert(0f, popupParent.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
		sequence.Insert(0f, currencyText.RectTransform.DOAnchorPosX(-100f, 0.25f).SetEase(Ease.OutBack));
		yield return sequence.Play().WaitForCompletion();
		for (int i = 0; i < buttonPool.ActiveItems.Count; i++)
		{
			buttonPool.ActiveItems[i].Clicked += HandleButtonClicked;
		}
		recycleButton.onClick.AddListener(HandleRecycleButtonClicked);
		buttonGroup.SelectedIndex = buttonGroup.buttons.Count - 2;
		// UTL_QUICKEQUIP_TOUCH_FIX
                if (buttonsParent != null)
                {
                        buttonsParent.localScale = Vector3.one;
                        buttonsParent.gameObject.SetActive(true);
                }
                for (int k = 0; k < buttonPool.ActiveItems.Count; k++)
                {
                        UIRosesRoomQuickEquipButton btn = buttonPool.ActiveItems[k];
                        if (btn != null)
                        {
                                btn.gameObject.SetActive(true);
                                btn.transform.localScale = Vector3.one;
                        }
                }
                if (recycleButton != null)
                {
                        recycleButton.gameObject.SetActive(true);
                        recycleButton.interactable = true;
                        recycleButton.transform.localScale = Vector3.one;
                }
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(popupParent);
                if (buttonsParent != null) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(buttonsParent);
                EnsureQuickEquipButtonsVisibleAndClickable();
                UIJoystickButtonGroup.selectedGroup = buttonGroup;
	}

	private void Close()
	{
		StartCoroutine(CloseSequence());
	}

	private IEnumerator CloseSequence()
	{
		recycleButton.onClick.RemoveListener(HandleRecycleButtonClicked);
		for (int i = 0; i < buttonPool.ActiveItems.Count; i++)
		{
			buttonPool.ActiveItems[i].Clicked -= HandleButtonClicked;
		}
		UIJoystickButtonGroup.selectedGroup = null;
		Sequence sequence = DOTween.Sequence().SetUpdate(true);
		sequence.Insert(0f, backingFade.DOFade(0f, 0.25f).SetEase(Ease.InSine));
		sequence.Insert(0f, popupParent.DOScale(0.01f, 0.25f).SetEase(Ease.InBack));
		sequence.Insert(0f, currencyText.RectTransform.DOAnchorPosX(currencyText.RectTransform.rect.width, 0.25f).SetEase(Ease.InBack));
		yield return sequence.Play().WaitForCompletion();
		base.gameObject.SetActive(value: false);
	}

	private void HandleButtonClicked(UIRosesRoomQuickEquipButton button)
	{
		if (button.Keepsake != null)
		{
			button.Character.EquipKeepsake(button.Keepsake);
			selectSound.Play();
			UTLAssetManager.Instance.PlayAudioEvent(button.Character.PlayerCharacterDefinition.RosesRoomData.QuickEquipVO);
			Close();
			return;
		}
		int firstEmptySlot = button.Character.BadgeSlots.GetFirstEmptySlot();
		if (firstEmptySlot > -1)
		{
			button.Character.EquipBadge(button.Badge, firstEmptySlot);
			selectSound.Play();
			UTLAssetManager.Instance.PlayAudioEvent(button.Character.PlayerCharacterDefinition.RosesRoomData.QuickEquipVO);
			Close();
		}
		else
		{
			StartCoroutine(ShowAndWaitForChooseBadge(button.Character, button.Badge));
		}
	}

	private void HandleRecycleButtonClicked()
	{
		StartCoroutine(Recycle());
	}

	private IEnumerator Recycle()
	{
		recycleButton.onClick.RemoveListener(HandleRecycleButtonClicked);
		recycleButton.GetComponent<UIJoystickButton>().IsEnabled = false;
		for (int i = 0; i < buttonPool.ActiveItems.Count; i++)
		{
			buttonPool.ActiveItems[i].Clicked -= HandleButtonClicked;
			buttonPool.ActiveItems[i].JoystickButton.IsEnabled = false;
		}
		UIJoystickButtonGroup.selectedGroup = null;
		PlayerInfo.Instance.Inventory.AddCurrency(25);
		recycleSound.Play();
		yield return new WaitWhile(() => currencyText.IsCounting);
		yield return new WaitForSeconds(0.25f);
		Close();
	}

	private IEnumerator ShowAndWaitForChooseBadge(PlayerCharacter2 character, BadgeDefinition badge)
	{
		chooseBadgePopup.gameObject.SetActive(value: true);
		chooseBadgePopup.Init(character, badge);
		yield return new WaitWhile(() => chooseBadgePopup.gameObject.activeSelf);
		if (chooseBadgePopup.DidEquip)
		{
			selectSound.Play();
			UTLAssetManager.Instance.PlayAudioEvent(character.PlayerCharacterDefinition.RosesRoomData.QuickEquipVO);
			Close();
		}
	}
}
