using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using DG.Tweening;
using Grumpyface;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerCharacter : BaseCharacter
{
	[Serializable]
	public class CostumeMaterial
	{
		public Material material;

		public string[] texturePropertyNames;
	}

	[Serializable]
	public class FormationSwitchVO
	{
		public DelayedAudioEvent genericFormationSwitchVO;

		public DelayedAudioEvent switchWithAmethystVO;

		public DelayedAudioEvent switchWithBismuthVO;

		public DelayedAudioEvent switchWithGarnetVO;

		public DelayedAudioEvent switchWithLapisVO;

		public DelayedAudioEvent switchWithPearlVO;

		public DelayedAudioEvent switchWithStevenVO;

		public DelayedAudioEvent switchWithPeridotVO;

		public DelayedAudioEvent switchWithConnieVO;

		public DelayedAudioEvent switchWithGregVO;

		[Range(0f, 1f)]
		public float charSpecificSwitchVOChance = 0.5f;
	}

	[Header("Player Character Properties")]
	[PlayerCharacterPopup("Character Definition")]
	public int characterUid = -1;

	[Tooltip("These are all Materials that contain the _EnviroColor, _RimColor, etc properties that are modified by the environment")]
	public Material[] enviroMaterials;

	[Tooltip("These are all Materials that use the character's costume texture.")]
	public CostumeMaterial[] costumeMaterials;

	public GameObject gemDeathPrefab;

	public Transform headJoint;

	public CharacterAnimationNamePair healedInBattleAnim;

	public CharacterAnimationNamePair healedOutOfBattleAnim;

	public CharacterAnimationNamePair lowHealthIdleAnim;

	public DelayedAudioEvent xpFillSound;

	public DelayedAudioEvent levelUpSound;

	public DelayedAudioEvent levelUpStarSound;

	public DelayedAudioEvent stunnedSound;

	public DelayedAudioEvent freebieSound;

	public DelayedAudioEvent hurtVO;

	public DelayedAudioEvent lowHealthVO;

	public DelayedAudioEvent defeatedVO;

	public DelayedAudioEvent reviveSound;

	public DelayedAudioEvent revivedVO;

	public DelayedAudioEvent fuseVO;

	public DelayedAudioEvent encouragedVO;

	public DelayedAudioEvent unlockVO;

	public DelayedAudioEvent equipVO;

	public DelayedAudioEvent buffedVO;

	public DelayedAudioEvent importantBattleVO;

	public FormationSwitchVO formationSwitchVO;

	public DelayedAudioEvent[] idleTapVO;

	[Space]
	[Range(0f, 1f)]
	public float chanceToPlayHurtVO = 1f;

	private RaycastHit[] groundResults = new RaycastHit[5];

	private Dictionary<Material, List<Renderer>> enviroRenderers;

	private int interactiveObjectMask;

	private int idleTapIndex;

	private AudioSource idleTapSource;

	private bool wasLowHealth;

	private readonly List<UnityEngine.Object> jobs = new List<UnityEngine.Object>();

	private List<LevelUpStatBonus> levelUpStatBonusQueue = new List<LevelUpStatBonus>();

	private IEnumerator activeLevelUpStatBonusSequence;

	private PlayerCharacterDefinition playerCharacterDefinition;

	private BadgeProcessorInGame badgeProcessor;

	private Color rimColor = Color.white;

	private Color enviroColor = Color.white;

	public GameObject GemDeathObj { get; set; }

	public bool specialReviveQueued { get; set; }

	public bool IsBusy => jobs.Count > 0;

	public PlayerCharacterDefinition PlayerCharacterDefinition
	{
		get
		{
			if (playerCharacterDefinition == null)
			{
				playerCharacterDefinition = GameResources.Instance.characterDatabase.GetRecord<PlayerCharacterDefinition>(characterUid);
			}
			return playerCharacterDefinition;
		}
	}

	public PlayerCharacter2 PlayerCharacter2 => (PlayerCharacter2)base.Character;

	public BadgeProcessorInGame BadgeProcessor
	{
		get
		{
			if (badgeProcessor == null)
			{
				badgeProcessor = new BadgeProcessorInGame();
			}
			return badgeProcessor;
		}
	}

	public Color RimColor
	{
		get
		{
			return rimColor;
		}
		set
		{
			rimColor = value;
			if (enviroMaterials == null || enviroRenderers == null) return;
			for (int i = 0; i < enviroMaterials.Length; i++)
			{
				if (enviroMaterials[i] == null) continue;
				Material cachedMaterial = SharedMaterialReinstantiater.GetCachedMaterial(enviroMaterials[i]);
				if (cachedMaterial == null || !enviroRenderers.TryGetValue(cachedMaterial, out List<Renderer> list)) continue;
				for (int j = 0; j < list.Count; j++)
				{
					Renderer renderer = list[j];
					if (rendererMaterialIndices.ContainsKey(renderer) && rendererMaterialIndices[renderer].ContainsKey(cachedMaterial))
					{
						List<int> list2 = rendererMaterialIndices[renderer][cachedMaterial];
						for (int k = 0; k < list2.Count; k++)
						{
							renderer.GetPropertyBlock(propertyBlock, list2[k]);
							propertyBlock.SetColor("_RimColor", rimColor);
							renderer.SetPropertyBlock(propertyBlock, list2[k]);
						}
					}
				}
			}
		}
	}

	public Color EnviroColor
	{
		get
		{
			return enviroColor;
		}
		set
		{
			enviroColor = value;
			if (enviroMaterials == null || enviroRenderers == null) return;
			for (int i = 0; i < enviroMaterials.Length; i++)
			{
				if (enviroMaterials[i] == null) continue;
				Material cachedMaterial = SharedMaterialReinstantiater.GetCachedMaterial(enviroMaterials[i]);
				if (cachedMaterial == null || !enviroRenderers.TryGetValue(cachedMaterial, out List<Renderer> list)) continue;
				for (int j = 0; j < list.Count; j++)
				{
					Renderer renderer = list[j];
					if (rendererMaterialIndices.ContainsKey(renderer) && rendererMaterialIndices[renderer].ContainsKey(cachedMaterial))
					{
						List<int> list2 = rendererMaterialIndices[renderer][cachedMaterial];
						for (int k = 0; k < list2.Count; k++)
						{
							renderer.GetPropertyBlock(propertyBlock, list2[k]);
							propertyBlock.SetColor("_EnviroColor", enviroColor);
							renderer.SetPropertyBlock(propertyBlock, list2[k]);
						}
					}
				}
			}
		}
	}

	public bool IsInGameControllerParty
	{
		get
		{
			if (GameController.Instance != null && GameController.Instance.party != null)
			{
				return GameController.Instance.party.Contains(this);
			}
			return false;
		}
	}

	public bool IsInBattleControllerParty
	{
		get
		{
			if (BattleController.Instance != null && BattleController.Instance.party != null)
			{
				return BattleController.Instance.party.Contains(this);
			}
			return false;
		}
	}

	public bool IsInBattleParty
	{
		get
		{
			if (BattleController.Instance != null)
			{
				return BattleController.Instance.battleParty.Contains(this);
			}
			return false;
		}
	}

	public bool IsInBattlePartyInBattle
	{
		get
		{
			if (BattleController.Instance != null)
			{
				return BattleController.Instance.battlePartyInBattle.Contains(this);
			}
			return false;
		}
	}

	public event Action<PlayerCharacter> Revive;

	protected override void Awake()
	{
		base.Awake();
		enviroRenderers = new Dictionary<Material, List<Renderer>>();
		for (int i = 0; i < base.AllRenderers.Length; i++)
		{
			Renderer renderer = base.AllRenderers[i];
			if (renderer == null || enviroMaterials == null) continue;
			for (int j = 0; j < enviroMaterials.Length; j++)
			{
				if (enviroMaterials[j] == null) continue;
				Material cachedMaterial = SharedMaterialReinstantiater.GetCachedMaterial(enviroMaterials[j]);
				if (cachedMaterial == null) continue;
				if (renderer.sharedMaterials.Contains(cachedMaterial) || renderer.sharedMaterials.Contains(enviroMaterials[j]))
				{
					if (!enviroRenderers.ContainsKey(cachedMaterial))
					{
						enviroRenderers.Add(cachedMaterial, new List<Renderer>());
					}
					enviroRenderers[cachedMaterial].Add(renderer);
				}
			}
		}
		if (healthBarDisplayer != null)
		{
			healthBarDisplayer.SetActiveSkin("player");
		}
		interactiveObjectMask = LayerMask.GetMask("Default");
	}

	protected override void Start()
	{
		if (GameController.Instance != null)
		{
			GameController.Instance.roomSwipeController.OnRoomChange += HandleRoomChange;
		}
		specialReviveQueued = false;
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		if (PlayerCharacter2 != null)
		{
			PlayerCharacter2.CostumeEquipped -= PlayerCharacter2_CostumeEquipped;
		}
		base.IncomingDamage -= HandleIncomingDamage;
		base.IncomingHeal -= HandleIncomingHeal;
		base.DamageReceived -= HandleDamageReceived;
		base.HealReceived -= HandleHealReceived;
		BadgeProcessor.Init(null, null);
		if (GameController.Instance != null)
		{
			GameController.Instance.roomSwipeController.OnRoomChange -= HandleRoomChange;
		}
	}

	private void LateUpdate()
	{
		if (base.isInBattle || !base.IsSequenceActive)
		{
			return;
		}
		int num = 0;
		float num2 = 0f;
		if (Physics.Raycast(targetPosition + Vector3.up, Vector3.down, out var hitInfo, 5f, LayerMask.GetMask("Ground", "GroundClamp")))
		{
			num2 = targetPosition.y - hitInfo.point.y;
		}
		num = Physics.RaycastNonAlloc(base.transform.position + Vector3.up * 5f, Vector3.down, groundResults, 20f, LayerMask.GetMask("Ground", "GroundClamp"));
		if (num <= 0)
		{
			return;
		}
		RaycastHit raycastHit = groundResults[0];
		float distance = raycastHit.distance;
		for (int i = 1; i < num; i++)
		{
			if (groundResults[i].distance < distance)
			{
				distance = groundResults[i].distance;
				raycastHit = groundResults[i];
			}
		}
		Vector3 position = base.transform.position;
		position.y = raycastHit.point.y + num2;
		base.transform.position = position;
	}

	public override async Task InitAsync(Character character)
	{
		if (isDestroyed)
		{
			return;
		}
		if (base.Character != null)
		{
			PlayerCharacter2.CostumeEquipped -= PlayerCharacter2_CostumeEquipped;
			base.IncomingDamage -= HandleIncomingDamage;
			base.IncomingHeal -= HandleIncomingHeal;
			base.DamageReceived -= HandleDamageReceived;
			base.HealReceived -= HandleHealReceived;
		}
		await base.InitAsync(character);
		BadgeProcessor.Init(this, PlayerInfo.Instance);
		if (base.Character != null)
		{
			PlayerCharacter2.CostumeEquipped += PlayerCharacter2_CostumeEquipped;
			base.IncomingDamage += HandleIncomingDamage;
			base.IncomingHeal += HandleIncomingHeal;
			base.DamageReceived += HandleDamageReceived;
			base.HealReceived += HandleHealReceived;
			if (PlayerCharacter2.Costume != null)
			{
				await LoadCostumeAsync(PlayerCharacter2.Costume);
			}
			SetCurrentHealth(PlayerCharacter2.CurrentHitPoints);
		}
	}

	public override async Task LoadAbilitiesAsync()
	{
		List<AbilityDefinition> unlockedAbilities = new List<AbilityDefinition>();
		for (int i = 0; i < base.Character.CharacterDefinition.Abilities.Length; i++)
		{
			AbilityDefinition abilityDefinition = base.Character.CharacterDefinition.Abilities[i];
			if (!abilityDefinition.AbilityAsset.HasBundleAndAssetNames)
			{
				continue;
			}
			if (this is FusionCharacter)
			{
				if (!abilityDefinition.RequiresUnlock || base.Character.HasAbilityUnlock(abilityDefinition.Uid))
				{
					unlockedAbilities.Add(abilityDefinition);
				}
			}
			else if ((GameModeManager.Instance.ActiveMode != GameMode.RosesRoom && !abilityDefinition.RequiresUnlock) || base.Character.HasAbilityUnlock(abilityDefinition.Uid))
			{
				unlockedAbilities.Add(abilityDefinition);
			}
		}
		abilityData = new BaseAbilityData[unlockedAbilities.Count];
		for (int j = 0; j < unlockedAbilities.Count; j++)
		{
			BaseAbilityData baseAbilityData = await UTLAssetManager.Instance.GetDataAsync<BaseAbilityData>(unlockedAbilities[j].AbilityAsset);
			abilityData[j] = baseAbilityData;
			abilityData[j].abilityDefinition = unlockedAbilities[j];
		}
	}

	public override void DoDamage(DamageResult damageResult)
	{
		if (base.isInBattle && BattleController.Instance.encounter.isPanelPuzzle)
		{
			damageResult.NullifyTotalDamage();
			damageResult.allowDisplay = false;
		}
		if (damageResult.source != null && base.StatusEffectManager.HasStatusEffect(StatusEffectName.Shielded))
		{
			Direction direction = damageResult.direction;
			if (direction == Direction.Null)
			{
				direction = ((Vector3.Angle((base.transform.PositionXZ() - damageResult.source.gameObject.transform.PositionXZ()).normalized, damageResult.source.gameObject.transform.right) < 90f) ? Direction.Right : Direction.Left);
			}
			Shielded shielded = (Shielded)base.StatusEffectManager.GetStatusEffect(StatusEffectName.Shielded);
			if (shielded.ShieldDirection != direction && shielded.ShieldTargetable != null)
			{
				if (shielded.ShieldTargetable is RoseShield && ((RoseShield)shielded.ShieldTargetable).owner != this)
				{
					characterAnimator.Play(GetBlockAnimation(), clearQueue: true);
					characterAnimator.AddToQueue(GetIdleAnimation());
				}
				if (damageResult.damageInfo != null)
				{
					BattleHelper.DoDamage(BattleHelper.CalculateDamage(damageResult.source, shielded.ShieldTargetable.damageReceiver, damageResult.damageInfo, allowDeath: false, damageResult.sourceAbility));
				}
				else
				{
					BattleHelper.DoDamage(new DamageResult(damageResult.source, shielded.ShieldTargetable.damageReceiver, damageResult.totalDamage, allowDeath: false, damageResult.combatType, damageResult.isCritical, damageResult.sourceAbility));
				}
				return;
			}
		}
		base.DoDamage(damageResult);
	}

	protected override void HandleStatusEffectAdded(StatusEffect statusEffect)
	{
		if (IsInBattleParty)
		{
			base.HandleStatusEffectAdded(statusEffect);
			if (statusEffect.effectName == StatusEffectName.Stun && base.StatusEffectManager.HasStatusEffect(StatusEffectName.Stun))
			{
				stunnedSound.Play();
			}
		}
	}

	private void HandleIncomingDamage(DamageResult damageResult)
	{
		wasLowHealth = base.currentHealthRatio <= GameModeManager.Instance.ActiveGameSettings.lowHealthRatio;
	}

	private void HandleDamageReceived(DamageResult damageResult)
	{
		if (damageResult.totalDamage > 0 && IsAlive)
		{
			if (!wasLowHealth && base.currentHealthRatio <= GameModeManager.Instance.ActiveGameSettings.lowHealthRatio)
			{
				lowHealthVO.Play();
			}
			else if (UnityEngine.Random.value <= chanceToPlayHurtVO && (damageResult.sourceAbility == null || damageResult.sourceAbility.BaseAbilityData.attackHitType == AttackHitType.OneHit || damageResult.allowDeath))
			{
				hurtVO.Play();
			}
		}
	}

	private void HandleIncomingHeal(HealResult healResult)
	{
		wasLowHealth = base.currentHealthRatio <= GameModeManager.Instance.ActiveGameSettings.lowHealthRatio;
	}

	private void HandleHealReceived(HealResult healResult)
	{
		if (healResult.totalHealAmount > 0 && wasLowHealth && base.currentHealthRatio > GameModeManager.Instance.ActiveGameSettings.lowHealthRatio && healResult.source != this && IsCurrentAnimationIdle())
		{
			characterAnimator.Play(GetIdleAnimation());
		}
		if (CanAct && !base.isPlayingDeath && !base.IsSequenceActive && healResult.sourceEffect == null && healResult.source != this && IsCurrentAnimationIdle())
		{
			characterAnimator.Play(base.isInBattle ? healedInBattleAnim : healedOutOfBattleAnim, clearQueue: true);
			characterAnimator.AddToQueue(GetIdleAnimation());
		}
	}

	protected override IEnumerator PlayDeath()
	{
		while (GameController.Instance.battleController.CurrentBattleStateType == BattleState.WaitingForAction)
		{
			yield return null;
		}
		if (base.isPlayingDeath)
		{
			yield break;
		}
		base.isPlayingDeath = true;
		CharacterAnimationNamePair curDeathAnim = GetDeathAnimation();
		defeatedVO.Play();
		EventMessenger.Instance.Raise(new PlayerDeathStartEvent(this));
		BattleController.Instance.SetCharacterFormationSwaps(this, 0);
		if (gemDeathPrefab != null)
		{
			deathSound.Play(base.transform.position);
			GemDeathObj = ObjectPool.GetObject(gemDeathPrefab, base.transform.position);
			GemDeathObj.transform.SetParent(base.transform, worldPositionStays: true);
			GemDeathObj.transform.localPosition = new Vector3(0f, 0.1f, -1.5f);
			GemDeathObj.transform.localRotation = Quaternion.identity;
			GemDeathObj.transform.localScale = Vector3.one;
			AnimatorEventListener gemEventListener = GemDeathObj.GetComponent<AnimatorEventListener>();
			yield return new WaitForAnimationEvent(gemEventListener, "disableModel");
			characterAnimator.AnimatorRootTransform.gameObject.SetActive(value: false);
			yield return new WaitForAnimationEvent(gemEventListener, "deathComplete");
		}
		else if (curDeathAnim.isNullOrEmpty)
		{
			characterAnimator.Play(GetHitAnimation(), clearQueue: true);
			characterAnimator.Stop();
		}
		else
		{
			characterAnimator.Play(curDeathAnim, clearQueue: true);
			deathSound.Play(base.transform.position);
			yield return new WaitWhile(() => characterAnimator.IsPlaying(curDeathAnim));
		}
		base.isPlayingDeath = false;
		EventMessenger.Instance.Raise(new PlayerDeathEvent(this));
		GameController.Instance.PlayerFellInBattle = true;
	}

	public IEnumerator ApplyXPSequence(int amount)
	{
		int hitPointsBonus = 0;
		int attackBonus = 0;
		int defenseBonus = 0;
		int luckBonus = 0;
		UISimpleFillBar xpBar = ObjectPool.GetObject<UISimpleFillBar>("UIBattleXPBar");
		xpBar.transform.SetParent(GUICanvas.Instance.canvas.transform, worldPositionStays: false);
		xpBar.SetFollowTarget(base.transform, new Vector3(0f, -80f, 0f));
		xpBar.FillAmount = PlayerCharacter2.CurrentLevelProgress;
		xpBar.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
		yield return xpBar.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack).WaitForCompletion();
		yield return new WaitForSeconds(0.1f);
		bool didShowXP = false;
		CoroutineJoin levelUpSequences = new CoroutineJoin();
		int remainingAmount = amount;
		while (remainingAmount > 0)
		{
			CharacterLevelData curLevelData = PlayerCharacter2.LevelTable.GetDataForLevel(PlayerCharacter2.Level);
			int addAmount = Mathf.Min(curLevelData.XPEnd - PlayerCharacter2.XP, remainingAmount);
			float endValue = (float)(PlayerCharacter2.XP + addAmount - curLevelData.XPStart) / (float)(curLevelData.XPEnd - curLevelData.XPStart);
			xpFillSound.Play();
			Tweener fillTween = xpBar.fill.DOFillAmount(endValue, 0.5f).SetSpeedBased().SetEase(Ease.Linear);
			yield return new WaitForSeconds(0.15f);
			if (!didShowXP)
			{
				UILevelUpStatBonus uILevelUpStatBonus = ObjectPool.GetObject<UILevelUpStatBonus>("UILevelUpXP");
				uILevelUpStatBonus.SetFollowTarget(GUICanvas.Instance.canvas, base.transform);
				uILevelUpStatBonus.textMesh.text = $"+{amount}{Localization.Translations.XP_NOCOLON}";
				didShowXP = true;
			}
			yield return fillTween.WaitForCompletion();
			PlayerCharacter2.AddXP(addAmount);
			if (PlayerCharacter2.Level > curLevelData.Level)
			{
				xpBar.FillAmount = 0f;
				levelUpSequences.Add(LevelUpSequence(this), startImmediately: true, GameController.Instance);
				CharacterLevelData dataForLevel = PlayerCharacter2.LevelTable.GetDataForLevel(PlayerCharacter2.Level);
				hitPointsBonus += dataForLevel.HitPointsBonus;
				attackBonus += dataForLevel.AttackBonus;
				defenseBonus += dataForLevel.DefenseBonus;
				luckBonus += dataForLevel.LuckBonus;
			}
			remainingAmount -= addAmount;
		}
		yield return new WaitForSeconds(0.5f);
		yield return xpBar.transform.DOScale(0.1f, 0.25f).SetEase(Ease.InBack).WaitForCompletion();
		ObjectPool.PoolObject(xpBar.gameObject);
		yield return levelUpSequences.WaitForCompletion();
		List<LevelUpStatBonus> list = new List<LevelUpStatBonus>();
		if (hitPointsBonus != 0)
		{
			list.Add(new LevelUpStatBonus(CharacterStatType.HitPoints, hitPointsBonus));
		}
		if (attackBonus != 0)
		{
			list.Add(new LevelUpStatBonus(CharacterStatType.Attack, attackBonus));
		}
		if (defenseBonus != 0)
		{
			list.Add(new LevelUpStatBonus(CharacterStatType.Defense, defenseBonus));
		}
		if (luckBonus != 0)
		{
			list.Add(new LevelUpStatBonus(CharacterStatType.Luck, luckBonus));
		}
		QueueLevelUpStatBonuses(checkQueue: false, list.ToArray());
	}

	public IEnumerator LevelUpSequence(PlayerCharacter playerCharacter)
	{
		CharacterLevelData dataForLevel = playerCharacter.PlayerCharacter2.LevelTable.GetDataForLevel(playerCharacter.PlayerCharacter2.Level);
		GameObject levelUpFX = ObjectPool.GetObject("Level_Up_FX", playerCharacter.transform.position);
		levelUpSound.Play();
		if (dataForLevel.SkillPoints > 0)
		{
			ObjectPool.GetObject("Upgrade_Star_Reward", playerCharacter.transform.position).GetComponentInChildren<TextMeshPro>(includeInactive: true).text = dataForLevel.SkillPoints.ToString();
			levelUpStarSound.Play();
		}
		characterAnimator.Play(base.isInBattle ? healedInBattleAnim : healedOutOfBattleAnim, clearQueue: true);
		characterAnimator.AddToQueue(GetIdleAnimation());
		if (base.currentHealthRatio > GameModeManager.Instance.ActiveGameSettings.lowHealthRatio)
		{
			RemoveLowHealthTween();
		}
		yield return new WaitWhile(() => levelUpFX.activeSelf && characterAnimator.IsPlaying(healedInBattleAnim));
		UTLAchievementsManager.instance.CheckOver9000Achievement();
	}

	public IEnumerator LevelUpSequence(PlayerCharacter playerCharacter, int skillPoints)
	{
		GameObject levelUpFX = ObjectPool.GetObject("Level_Up_FX", playerCharacter.transform.position);
		levelUpSound.Play();
		if (skillPoints > 0)
		{
			ObjectPool.GetObject("Upgrade_Star_Reward", playerCharacter.transform.position).GetComponentInChildren<TextMeshPro>(includeInactive: true).text = skillPoints.ToString();
			levelUpStarSound.Play();
		}
		yield return new WaitWhile(() => levelUpFX.activeSelf);
		UTLAchievementsManager.instance.CheckOver9000Achievement();
	}

	public virtual IEnumerator ReviveSequence(float healthPercentage)
	{
		yield return null;
		if (!BattleController.Instance.isBattleRunning)
		{
			base.isInBattle = false;
		}
		CharacterAnimationNamePair curReviveAnim = GetReviveAnimation();
		reviveSound.Play();
		Tweener reviveTween = null;
		Material[] tempMaterials = (mainMaterials != null) ? new Material[mainMaterials.Length] : new Material[0];
		bool hasTempMaterials = false;
		if (GemDeathObj != null)
		{
			characterAnimator.AnimatorRootTransform.localPosition = Vector3.zero;
			characterAnimator.AnimatorRootTransform.gameObject.SetActive(value: true);
			characterAnimator.Play(GetIdleAnimation(), clearQueue: true);
			Shader shader = Shader.Find("ASE/Transparent Player Character");
			if (mainMaterials != null)
			{
				for (int i = 0; i < mainMaterials.Length; i++)
				{
					if (mainMaterials[i] == null) continue;
					Material cachedMain = SharedMaterialReinstantiater.GetCachedMaterial(mainMaterials[i]);
					if (cachedMain == null) continue;
					Material material = new Material(cachedMain);
					if (shader != null) material.shader = shader;
					UpdateRendererMaterials(mainMaterials[i], material);
					tempMaterials[i] = material;
					hasTempMaterials = true;
				}
			}
			base.TintColor = new Color(1f, 1f, 1f, 0f);
			base.FillColor = new Color(1f, 1f, 1f, 1f);
			reviveTween = DOTween.To(() => base.TintColor, (Color x) =>
			{
				base.TintColor = x;
			}, Color.white, 1f).SetEase(Ease.OutQuad);
			GemDeathObj.GetComponent<Animator>().SetTrigger("outro");
		}
		else if (!curReviveAnim.isNullOrEmpty)
		{
			Debug.Log("Non gem is reviving");
			characterAnimator.Play(curReviveAnim, clearQueue: true);
		}
		else
		{
			Debug.Log("Char has no revive anim but is now idle");
			characterAnimator.Play(GetIdleAnimation(), clearQueue: true);
		}
		while (reviveTween != null && reviveTween.IsPlaying())
		{
			yield return null;
		}
		while (characterAnimator.IsPlaying(curReviveAnim))
		{
			yield return null;
		}
		if (hasTempMaterials && mainMaterials != null)
		{
			for (int num = 0; num < mainMaterials.Length; num++)
			{
				if (mainMaterials[num] != null)
				{
					Material cachedMaterial = SharedMaterialReinstantiater.GetCachedMaterial(mainMaterials[num]);
					if (cachedMaterial != null)
					{
						UpdateRendererMaterials(mainMaterials[num], cachedMaterial);
					}
				}
				if (num < tempMaterials.Length && tempMaterials[num] != null)
				{
					UnityEngine.Object.Destroy(tempMaterials[num]);
				}
			}
		}
		reviveTween = null;
		if (GemDeathObj != null)
		{
			reviveTween = DOTween.To(() => base.FillColor, (Color x) =>
			{
				base.FillColor = x;
			}, new Color(1f, 1f, 1f, 0f), 1f).SetEase(Ease.OutQuad);
		}
		while (reviveTween != null && reviveTween.IsPlaying())
		{
			yield return null;
		}
	}

	public void OnRevive(bool playVO = true)
	{
		if (playVO)
		{
			revivedVO.Play();
		}
		Revive?.Invoke(this);
		EventMessenger.Instance.Raise(new PlayerReviveEvent(this));
	}

	public override void OnPointerDown(PointerEventData eventData)
	{
		PlayIdleVO();
		CheckForInteractables(eventData);
		base.OnPointerDown(eventData);
	}

	public void PlayIdleVO()
	{
		if (IsAlive && !GameController.Instance.battleController.isBattleRunning && !GameController.Instance.IsGameBusy() && (idleTapSource == null || !idleTapSource.isPlaying) && idleTapVO != null && idleTapVO.Length != 0)
		{
			idleTapSource = idleTapVO[idleTapIndex].Play();
			idleTapIndex++;
			if (idleTapIndex >= idleTapVO.Length)
			{
				idleTapIndex = 0;
			}
		}
	}

	private void CheckForInteractables(PointerEventData eventData)
	{
		if (!IsAlive || GameController.Instance.battleController.isBattleRunning || GameController.Instance.IsGameBusy())
		{
			return;
		}
		RaycastHit[] array = Physics.RaycastAll(GameCamera.Instance.camera.ScreenPointToRay(eventData.pressPosition), 100f, interactiveObjectMask);
		for (int i = 0; i < array.Length; i++)
		{
			InteractiveRoomObject component = array[i].collider.GetComponent<InteractiveRoomObject>();
			if (component != null)
			{
				component.ForceInteract();
				break;
			}
		}
	}

	private void HandleRoomChange(Room arg1, Direction arg2, RoomWaypoint arg3, RoomWaypoint arg4)
	{
		idleTapIndex = 0;
	}

	public void AddJob(UnityEngine.Object disabler)
	{
		if (!jobs.Contains(disabler))
		{
			jobs.Add(disabler);
		}
	}

	public void RemoveJob(UnityEngine.Object disabler)
	{
		if (jobs.Contains(disabler))
		{
			jobs.Remove(disabler);
		}
	}

	public async void LoadCostume(Costume costume)
	{
		await LoadCostumeAsync(costume);
	}

	private async Task LoadCostumeAsync(Costume costume)
	{
		if (costume == null) return;
		Texture prevTexture = null;
		Texture newTexture = null;
		Mesh mesh = await UTLAssetManager.Instance.GetAssetFromBundleAsync<Mesh>(costume.GetMesh(PlayerCharacterDefinition));
		if (costumeMaterials != null && costumeMaterials.Length != 0)
		{
			for (int ci = 0; ci < costumeMaterials.Length; ci++)
			{
				CostumeMaterial cm = costumeMaterials[ci];
				if (cm != null && cm.material != null && cm.texturePropertyNames != null && cm.texturePropertyNames.Length > 0)
				{
					Material cachedFirst = SharedMaterialReinstantiater.GetCachedMaterial(cm.material);
					if (cachedFirst != null && cachedFirst.HasProperty(cm.texturePropertyNames[0]))
					{
						prevTexture = cachedFirst.GetTexture(cm.texturePropertyNames[0]);
					}
					break;
				}
			}
			newTexture = await UTLAssetManager.Instance.GetAssetFromBundleAsync<Texture>(costume.GetTexture(PlayerCharacterDefinition));
		}
		if (mesh != null && skinnedMeshRenderer != null)
		{
			skinnedMeshRenderer.sharedMesh = mesh;
		}
		if (secondarySkinnedMeshRenderers != null && secondarySkinnedMeshRenderers.Length != 0)
		{
			int len = secondarySkinnedMeshRenderers.Length;
			for (int i = 0; i < len; i++)
			{
				if (!(secondarySkinnedMeshRenderers[i] == null))
				{
					Mesh sharedMesh = await UTLAssetManager.Instance.GetAssetFromBundleAsync<Mesh>(costume.GetSecondaryMesh(PlayerCharacterDefinition, i));
					secondarySkinnedMeshRenderers[i].sharedMesh = sharedMesh;
				}
			}
		}
		if (!(newTexture != null) || !(newTexture != prevTexture))
		{
			return;
		}
		if (costumeMaterials != null)
		{
			for (int j = 0; j < costumeMaterials.Length; j++)
			{
				CostumeMaterial costumeMaterial = costumeMaterials[j];
				if (costumeMaterial == null || costumeMaterial.material == null || costumeMaterial.texturePropertyNames == null) continue;
				Material cachedMaterial = SharedMaterialReinstantiater.GetCachedMaterial(costumeMaterial.material);
				if (cachedMaterial == null) continue;
				for (int k = 0; k < costumeMaterial.texturePropertyNames.Length; k++)
				{
					string propName = costumeMaterial.texturePropertyNames[k];
					if (!string.IsNullOrEmpty(propName) && cachedMaterial.HasProperty(propName))
					{
						cachedMaterial.SetTexture(propName, newTexture);
					}
				}
			}
		}
		if (prevTexture != null)
		{
			Resources.UnloadAsset(prevTexture);
		}
	}

	private void PlayerCharacter2_CostumeEquipped(Costume costume)
	{
		LoadCostume(costume);
	}

	public void QueueLevelUpStatBonuses(bool checkQueue, params LevelUpStatBonus[] args)
	{
		if (args.Length == 0)
		{
			return;
		}
		int i;
		for (i = 0; i < args.Length; i++)
		{
			int num = levelUpStatBonusQueue.FindIndex((LevelUpStatBonus x) => x.statType == args[i].statType);
			if (num > -1)
			{
				LevelUpStatBonus value = levelUpStatBonusQueue[num];
				value.statBonus += args[i].statBonus;
				levelUpStatBonusQueue[num] = value;
			}
			else
			{
				levelUpStatBonusQueue.Add(args[i]);
			}
		}
		if (checkQueue)
		{
			CheckLevelUpStatBonusQueue();
		}
	}

	public void CheckLevelUpStatBonusQueue()
	{
		if (activeLevelUpStatBonusSequence == null && levelUpStatBonusQueue.Count > 0)
		{
			activeLevelUpStatBonusSequence = LevelUpStatBonusSequence(levelUpStatBonusQueue.Shift());
			StartCoroutine(activeLevelUpStatBonusSequence);
		}
	}

	private IEnumerator LevelUpStatBonusSequence(LevelUpStatBonus statBonus)
	{
		UILevelUpStatBonus uiLevelUpStatBonus = ObjectPool.GetObject<UILevelUpStatBonus>("UILevelUpStatBonus");
		uiLevelUpStatBonus.Init(statBonus.statType, statBonus.statBonus);
		uiLevelUpStatBonus.SetFollowTarget(GUICanvas.Instance.canvas, centerTopPosition);
		yield return new WaitWhile(() => uiLevelUpStatBonus.gameObject.activeSelf && uiLevelUpStatBonus.FollowTarget == centerTopPosition);
		activeLevelUpStatBonusSequence = null;
		CheckLevelUpStatBonusQueue();
	}

	public override CharacterAnimationNamePair GetIdleAnimation()
	{
		if (base.isInBattle && !base.isCasting && !base.isChanneling && base.currentHealthRatio <= GameModeManager.Instance.ActiveGameSettings.lowHealthRatio && !lowHealthIdleAnim.isNullOrEmpty && !base.StatusEffectManager.HasStatusEffect(StatusEffectName.Stun) && !base.StatusEffectManager.HasStatusEffect(StatusEffectName.Shock))
		{
			return lowHealthIdleAnim;
		}
		return base.GetIdleAnimation();
	}

	public override bool IsIdleAnimation(CharacterAnimationNamePair anim)
	{
		if (!anim.isNullOrEmpty && anim == lowHealthIdleAnim)
		{
			return true;
		}
		return base.IsIdleAnimation(anim);
	}

	public override bool IsCurrentAnimationIdle()
	{
		if (!characterAnimator.CurrentAnimation.isNullOrEmpty && characterAnimator.CurrentAnimation == lowHealthIdleAnim)
		{
			return true;
		}
		return base.IsCurrentAnimationIdle();
	}

	public override void ResetObject()
	{
		base.ResetObject();
		if (healthBarDisplayer != null)
		{
			healthBarDisplayer.SetActiveSkin("player");
		}
	}

	public bool HasUpgrade(int uid)
	{
		if (PlayerCharacter2 != null)
		{
			return PlayerCharacter2.HasUpgrade(uid);
		}
		return false;
	}

	public bool IsCostumePerkEquipped(int costumeUid)
	{
		if (PlayerCharacter2 != null)
		{
			return PlayerCharacter2.IsCostumePerkEquipped(costumeUid);
		}
		return false;
	}

	public void SetEnviroColor(CharacterEnviroColor characterEnviroColor)
	{
		if (characterEnviroColor != null)
		{
			EnviroColor = characterEnviroColor.mainColor;
			RimColor = characterEnviroColor.rimColor;
		}
	}
}
