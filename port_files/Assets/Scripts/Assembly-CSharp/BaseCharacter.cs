using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using DG.Tweening;
using Grumpyface;
using UnityEngine;
using UnityEngine.EventSystems;

public class BaseCharacter : MonoBehaviour, ITargetable, IDamageSender, IDamageReceiver, IHealSender, IPointerDownHandler, IEventSystemHandler, IPoolable, ITargetCursorTarget
{
	public class FillTween
	{
		public enum TweenType
		{
			Default = 0,
			StatusEffect = 1,
			Targeting = 2
		}

		public Tween tween;

		public TweenType tweenType;

		public string id;

		public FillTween(Tween tween, TweenType tweenType, string id = null)
		{
			this.tween = tween;
			this.tweenType = tweenType;
			this.id = id;
		}
	}

	public readonly ModifiableValue HealModifier = new ModifiableValue(treatAsInt: true);

	[Tooltip("The main SkinnedMeshRenderer representing this character")]
	public SkinnedMeshRenderer skinnedMeshRenderer;

	public SkinnedMeshRenderer[] secondarySkinnedMeshRenderers;

	public CharacterAnimator characterAnimator;

	public CharacterDirection characterDirection;

	public CharacterAI characterAI;

	public HealthBarDisplayer healthBarDisplayer;

	[Space]
	public CharacterAnimationNamePair idleAnim;

	public CharacterAnimationNamePair idleBattleAnim;

	public CharacterAnimationNamePair runAnim;

	public CharacterAnimationNamePair runBattleAnim;

	public CharacterAnimationNamePair drawWeaponAnim;

	public CharacterAnimationNamePair sheathWeaponAnim;

	public CharacterAnimationNamePair hitAnim;

	public CharacterAnimationNamePair blockAnim;

	public CharacterAnimationNamePair deathAnim;

	public CharacterAnimationNamePair reviveAnim;

	public CharacterAnimationNamePair reviveBattleAnim;

	public CharacterAnimationNamePair stunnedAnim;

	[Space]
	public DelayedAudioEvent hurtSound;

	public DelayedAudioEvent blockSound;

	public DelayedAudioEvent perfectBlockSound;

	public DelayedAudioEvent deathSound;

	public DelayedAudioEvent weaponDrawSound;

	public DelayedAudioEvent weaponPutAwaySound;

	public DelayedAudioEvent missSound;

	public DelayedAudioEvent atkUpBuffSound;

	public DelayedAudioEvent defUpBuffSound;

	public DelayedAudioEvent luckUpBuffSound;

	public DelayedAudioEvent regenBuffSound;

	public DelayedAudioEvent genericDebuffSound;

	[Space]
	public GameObject hurtEffectPrefab;

	[Space]
	public Vector3 abilitySelectorOffset;

	[HideInInspector]
	public BaseAbilityData[] abilityData;

	[Space]
	public float runSpeed = 1f;

	[Space]
	public Transform frontPosition;

	public Transform backPosition;

	public Transform centerTopPosition;

	public Transform centerBottomPosition;

	[Space]
	public Vector3 centerTopFlyingStateOffset;

	public bool forceCenterBubbleEffects;

	public Vector3 bubblePositionOffset;

	public float bubbleScaleOffset;

	[Space]
	public float defaultScale = 1f;

	public float defaultAbilityUseCameraZoom = 1.075f;

	[Space]
	[Tooltip("These are the main Materials for this character, usually the main materials applied to their main mesh, and a face material.")]
	public Material[] mainMaterials;

	protected IEnumerator activeSequence;

	protected Vector3 targetPosition;

	private Vector3 originalCenterTopLocalPosition;

	protected Dictionary<Material, List<Renderer>> mainRenderers;

	protected Dictionary<Renderer, Dictionary<Material, List<int>>> rendererMaterialIndices;

	protected MaterialPropertyBlock propertyBlock;

	protected FillTween lowHealthTween;

	private List<FillTween> fillTweens;

	protected bool isDestroyed;

	private Dictionary<int, BCVisualEffect> activeVisualEffects = new Dictionary<int, BCVisualEffect>();

	private GameObject armorFX;

	private int _healthClampMin;

	private Color tintColor = new Color(1f, 1f, 1f, 1f);

	private Color fillColor = new Color(1f, 1f, 1f, 0f);

	private UIJoystickButton joystickButton;

	protected TargetState targetState = TargetState.Grounded;

	private StatusEffectManager statusEffectManager;

	public FillTween curFillTween { get; private set; }

	public Character Character { get; private set; }

	public float BaseRunSpeed { get; private set; }

	public int healthClampMin
	{
		get
		{
			return _healthClampMin;
		}
		set
		{
			_healthClampMin = Mathf.Clamp(value, 0, Stats.MaxHealthStat.Value);
		}
	}

	public float currentHealthRatio => Character.CurrentHitPointsRatio;

	protected bool allowLowHealthTween { get; set; } = true;

	public bool IsSequenceActive => activeSequence != null;

	public bool isPlayingDeath { get; protected set; }

	public bool skipDeathPooling { get; protected set; }

	public bool isInBattle { get; set; }

	public bool isChanneling
	{
		get
		{
			if (channelingAbility != null)
			{
				return !channelingAbility.isRemoved;
			}
			return false;
		}
	}

	public ChannelingAbility channelingAbility { get; set; }

	public ChannelingAbilityData channelingAbilityData { get; set; }

	private List<ITargetable> channelingTargets { get; set; }

	private List<ITargetable> deadChannelingTargets { get; set; }

	private int channelingTurnsRemaining { get; set; }

	public bool isCasting => castAbilityData != null;

	public CastAbility castAbility { get; set; }

	public CastAbilityData castAbilityData { get; set; }

	private List<ITargetable> castTargets { get; set; }

	private List<BattlePosition> castTargetPositions { get; set; }

	private TargetSystemResult castTargetSystemResult { get; set; }

	private int castTurnsRemaining { get; set; }

	public virtual bool CanAct
	{
		get
		{
			if ((isChanneling && !channelingAbilityData.canActWhileActive) || isCasting || StatusEffectManager.HasStatusEffect(StatusEffectName.Stun) || StatusEffectManager.HasStatusEffect(StatusEffectName.Shock))
			{
				return false;
			}
			return true;
		}
	}

	public Vector3 horizontalDirectionVector
	{
		get
		{
			if (characterDirection.horizontalDir != Direction.Right)
			{
				return -base.transform.right;
			}
			return base.transform.right;
		}
	}

	public Color TintColor
	{
		get
		{
			return tintColor;
		}
		set
		{
			tintColor = value;
			if (mainMaterials == null || mainRenderers == null) return;
			for (int i = 0; i < mainMaterials.Length; i++)
			{
				if (mainMaterials[i] == null) continue;
				Material cachedMaterial = SharedMaterialReinstantiater.GetCachedMaterial(mainMaterials[i]);
				if (cachedMaterial == null || !mainRenderers.TryGetValue(cachedMaterial, out List<Renderer> list)) continue;
				for (int j = 0; j < list.Count; j++)
				{
					Renderer renderer = list[j];
					if (rendererMaterialIndices.ContainsKey(renderer) && rendererMaterialIndices[renderer].ContainsKey(cachedMaterial))
					{
						List<int> list2 = rendererMaterialIndices[renderer][cachedMaterial];
						for (int k = 0; k < list2.Count; k++)
						{
							renderer.GetPropertyBlock(propertyBlock, list2[k]);
							propertyBlock.SetColor("_TintColor", tintColor);
							renderer.SetPropertyBlock(propertyBlock, list2[k]);
						}
					}
				}
			}
		}
	}

	public Color FillColor
	{
		get
		{
			return fillColor;
		}
		set
		{
			fillColor = value;
			if (mainMaterials == null || mainRenderers == null) return;
			for (int i = 0; i < mainMaterials.Length; i++)
			{
				if (mainMaterials[i] == null) continue;
				Material cachedMaterial = SharedMaterialReinstantiater.GetCachedMaterial(mainMaterials[i]);
				if (cachedMaterial == null || !mainRenderers.TryGetValue(cachedMaterial, out List<Renderer> list)) continue;
				for (int j = 0; j < list.Count; j++)
				{
					Renderer renderer = list[j];
					if (rendererMaterialIndices.ContainsKey(renderer) && rendererMaterialIndices[renderer].ContainsKey(cachedMaterial))
					{
						List<int> list2 = rendererMaterialIndices[renderer][cachedMaterial];
						for (int k = 0; k < list2.Count; k++)
						{
							renderer.GetPropertyBlock(propertyBlock, list2[k]);
							propertyBlock.SetColor("_FillColor", fillColor);
							renderer.SetPropertyBlock(propertyBlock, list2[k]);
						}
					}
				}
			}
		}
	}

	public UIJoystickButton JoystickButton
	{
		get
		{
			if (joystickButton == null)
			{
				joystickButton = GetComponent<UIJoystickButton>();
			}
			return joystickButton;
		}
	}

	public IDamageReceiver damageReceiver => this;

	public Vector3 FrontPosition
	{
		get
		{
			if (!(frontPosition != null))
			{
				return base.transform.position;
			}
			return frontPosition.position;
		}
	}

	public Vector3 BackPosition
	{
		get
		{
			if (!(backPosition != null))
			{
				return base.transform.position;
			}
			return backPosition.position;
		}
	}

	public virtual Vector3 CenterPosition
	{
		get
		{
			if (!(centerTopPosition != null))
			{
				return base.transform.position;
			}
			return (centerTopPosition.position + base.transform.position) / 2f;
		}
	}

	public Vector3 CenterTopPosition
	{
		get
		{
			if (!(centerTopPosition != null))
			{
				return base.transform.position;
			}
			return centerTopPosition.position;
		}
	}

	public Vector3 CenterBottomPosition
	{
		get
		{
			if (!(centerBottomPosition != null))
			{
				return base.transform.position;
			}
			return centerBottomPosition.position;
		}
	}

	public CharacterStats Stats
	{
		get
		{
			if (Character == null)
			{
				return new CharacterStats();
			}
			return Character.Stats;
		}
	}

	public virtual TargetState TargetState
	{
		get
		{
			return targetState;
		}
		set
		{
			targetState = value;
			Vector3 endValue = originalCenterTopLocalPosition;
			if (targetState == TargetState.Flying)
			{
				endValue += centerTopFlyingStateOffset;
			}
			centerTopPosition.DOLocalMove(endValue, 0.5f).SetEase(Ease.OutBack);
		}
	}

	public virtual bool IsTargetable => IsAlive;

	public virtual bool CanBlock
	{
		get
		{
			if (!isChanneling && !isCasting && !StatusEffectManager.HasStatusEffect(StatusEffectName.Stun))
			{
				return !StatusEffectManager.HasStatusEffect(StatusEffectName.Shock);
			}
			return false;
		}
	}

	public bool IsFlying => false;

	public virtual bool IsDead => CurrentHealthValue <= 0;

	public virtual bool IsAlive => CurrentHealthValue > 0;

	public bool IsReviving { get; set; }

	public float EffectScale => 1f;

	public StatusEffectManager StatusEffectManager
	{
		get
		{
			if (!isDestroyed && statusEffectManager == null && base.gameObject != null)
			{
				statusEffectManager = base.gameObject.AddComponent<StatusEffectManager>();
				statusEffectManager.Init(this);
			}
			return statusEffectManager;
		}
	}

	public HitBoxManager HitBoxManager => null;

	public Renderer[] AllRenderers { get; private set; }

	public int AttackValue => Stats.AttackStat.Value;

	public int LuckValue => Stats.LuckStat.Value;

	public int CurrentHealthValue => Character?.CurrentHitPoints ?? 0;

	public int CurrentArmorValue => Character?.CurrentArmor ?? 0;

	public int MaxHealthValue => Stats.MaxHealthStat.Value;

	public int MaxArmorValue => Stats.MaxArmorStat.Value;

	public int DefenseValue => Stats.DefenseStat.Value;

	public float BonusStarTimeModifier { get; protected set; }

	protected virtual List<StatusEffectName> InnateImmunities { get; } = new List<StatusEffectName>();

	Transform ITargetable.transform => base.transform;

	GameObject ITargetable.gameObject => base.gameObject;

	GameObject IDamageSender.gameObject => base.gameObject;

	GameObject IDamageReceiver.gameObject => base.gameObject;

	GameObject IHealSender.gameObject => base.gameObject;

	public event Action<BaseCharacter> PointerDownCharacter;

	public event Action<DamageResult> OutgoingDamage;

	public event Action<DamageResult> DamageDealt;

	public event Action<int> HealthUpdated;

	public event Action<int> ArmorUpdated;

	public event Action<DamageResult> IncomingDamage;

	public event Action<DamageResult> DamageReceived;

	public event Action<DamageResult> DamageReceivedLate;

	public event Action<HealResult> IncomingHeal;

	public event Action<HealResult> HealReceived;

	public event Action<IDamageReceiver> Died;

	public event Action<HealResult> OutgoingHeal;

	public event Action Death;

	public event Action<BaseCharacter> DeathCharacter;

	public event Action DeathCompleted;

	public event Action<BaseCharacter> DeathCompletedCharacter;

	public event Action<BCVisualEffect> VisualEffectAdded;

	public event Action<BCVisualEffect> VisualEffectRemoved;

	protected virtual void Awake()
	{
		if (healthBarDisplayer == null)
		{
			healthBarDisplayer = GetComponent<HealthBarDisplayer>();
		}
		AllRenderers = GetComponentsInChildren<Renderer>(includeInactive: true);
		mainRenderers = new Dictionary<Material, List<Renderer>>();
		rendererMaterialIndices = new Dictionary<Renderer, Dictionary<Material, List<int>>>();
		propertyBlock = new MaterialPropertyBlock();
		fillTweens = new List<FillTween>();
		for (int i = 0; i < AllRenderers.Length; i++)
		{
			Renderer renderer = AllRenderers[i];
			if (renderer == null || mainMaterials == null) continue;
			for (int j = 0; j < mainMaterials.Length; j++)
			{
				if (mainMaterials[j] == null) continue;
				Material cachedMaterial = SharedMaterialReinstantiater.GetCachedMaterial(mainMaterials[j]);
				if (cachedMaterial == null) continue;
				if (!renderer.sharedMaterials.Contains(cachedMaterial) && !renderer.sharedMaterials.Contains(mainMaterials[j]))
				{
					continue;
				}
				if (!mainRenderers.ContainsKey(cachedMaterial))
				{
					mainRenderers.Add(cachedMaterial, new List<Renderer>());
				}
				mainRenderers[cachedMaterial].Add(renderer);
				if (!rendererMaterialIndices.ContainsKey(renderer))
				{
					rendererMaterialIndices.Add(renderer, new Dictionary<Material, List<int>>());
				}
				Dictionary<Material, List<int>> dictionary = rendererMaterialIndices[renderer];
				dictionary.Add(cachedMaterial, new List<int>());
				for (int k = 0; k < renderer.sharedMaterials.Length; k++)
				{
					if (renderer.sharedMaterials[k] == cachedMaterial || renderer.sharedMaterials[k] == mainMaterials[j])
					{
						dictionary[cachedMaterial].Add(k);
					}
				}
			}
		}
		if (skinnedMeshRenderer == null)
		{
			Debug.LogWarning("The skinnedMeshRenderer field has not been set for " + base.name);
		}
		BaseRunSpeed = runSpeed;
		originalCenterTopLocalPosition = ((centerTopPosition != null) ? centerTopPosition.localPosition : Vector3.zero);
	}

	protected virtual void Start()
	{
		SetCurrentHealth(MaxHealthValue);
	}

	protected virtual void OnEnable()
	{
		if (StatusEffectManager != null)
		{
			StatusEffectManager.StatusEffectAdded += HandleStatusEffectAdded;
		}
	}

	protected virtual void OnDisable()
	{
		if (StatusEffectManager != null)
		{
			StatusEffectManager.StatusEffectAdded -= HandleStatusEffectAdded;
		}
	}

	protected virtual void OnDestroy()
	{
		isDestroyed = true;
		EventMessenger.Instance.RemoveListener<FormationChangedEvent>(HandleFormationChanged);
		EventMessenger.Instance.RemoveListener<FormationChangeStartedEvent>(HandleFormationChangeStarted);
		EventMessenger.Instance.RemoveListener<BaseCharacterDeathEvent>(Channeling_BaseCharacterDeathEvent);
		EventMessenger.Instance.RemoveListener<PlayerReviveEvent>(Channeling_PlayerReviveEvent);
	}

	public async void Init(Character character)
	{
		await InitAsync(character);
	}

	public virtual async Task InitAsync(Character character)
	{
		if (!isDestroyed)
		{
			if (Character != null)
			{
				Character.AbilityUnlocked -= Character_AbilityUnlocked;
				Character.AbilityLocked -= Character_AbilityLocked;
				Character.HealthUpdated -= Character_HealthUpdated;
			}
			Character = character;
			if (Character != null)
			{
				Character.AbilityUnlocked += Character_AbilityUnlocked;
				Character.AbilityLocked += Character_AbilityLocked;
				Character.HealthUpdated += Character_HealthUpdated;
				await LoadAbilitiesAsync();
			}
		}
	}

	public async void LoadAbilities()
	{
		await LoadAbilitiesAsync();
	}

	public virtual async Task LoadAbilitiesAsync()
	{
		List<AbilityDefinition> unlockedAbilities = new List<AbilityDefinition>();
		for (int i = 0; i < Character.CharacterDefinition.Abilities.Length; i++)
		{
			AbilityDefinition abilityDefinition = Character.CharacterDefinition.Abilities[i];
			if (abilityDefinition.AbilityAsset.HasBundleAndAssetNames && (!abilityDefinition.RequiresUnlock || Character.HasAbilityUnlock(abilityDefinition.Uid)))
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

	public bool IsImmuneToStatusEffect(StatusEffectName effectName, bool innateOnly = false)
	{
		if (innateOnly)
		{
			return InnateImmunities.Contains(effectName);
		}
		if (InnateImmunities.Contains(effectName))
		{
			return true;
		}
		return StatusEffectManager.GetStatusEffects<Immunity>().Find((Immunity x) => x.effectName == effectName) != null;
	}

	protected virtual void HandleStatusEffectAdded(StatusEffect statusEffect)
	{
		if (!statusEffect.isRemoved && InnateImmunities.Contains(statusEffect.effectName))
		{
			statusEffect.Remove();
			EventMessenger.Instance.Raise(new DisplayBattleTextEvent(Localization.Translations.IMMUNE, base.transform, new Vector3(0f, 100f, 0f), new Color(0.29f, 0.7f, 0.73f), Color.black));
		}
	}

	private void Character_AbilityUnlocked(int uid)
	{
		LoadAbilities();
	}

	private void Character_AbilityLocked(int uid)
	{
		LoadAbilities();
	}

	private void Character_HealthUpdated()
	{
		if (Character != null)
		{
			if (currentHealthRatio <= 0f || currentHealthRatio > GameModeManager.Instance.ActiveGameSettings.lowHealthRatio)
			{
				RemoveLowHealthTween();
			}
			else if (currentHealthRatio <= GameModeManager.Instance.ActiveGameSettings.lowHealthRatio)
			{
				AddLowHealthTween();
			}
		}
	}

	public void RunTo(Vector3 position, float speedMultiplier = 1f)
	{
		if (activeSequence != null)
		{
			StopCoroutine(activeSequence);
		}
		base.transform.DOKill();
		if (!V3Equal(base.transform.position, position))
		{
			activeSequence = RunToSequence(position, speedMultiplier);
			StartCoroutine(activeSequence);
		}
	}

	public void RunTo(Transform position, float speedMultiplier = 1f)
	{
		RunTo(position.position, speedMultiplier);
	}

	public void CancelRunTo()
	{
		if (activeSequence != null)
		{
			Debug.Log(base.gameObject.name + ", Cancel Run To");
			StopCoroutine(activeSequence);
			activeSequence = null;
			base.transform.DOKill();
			if (IsAlive)
			{
				characterAnimator.Play(GetIdleAnimation(), clearQueue: true);
			}
		}
	}

	public IEnumerator RunToCoroutine(Vector3 position, Direction direction = Direction.Null, float speedMultiplier = 1f)
	{
		RunTo(position, speedMultiplier);
		yield return new WaitWhile(() => IsSequenceActive);
		if (direction != Direction.Null)
		{
			characterDirection.horizontalDir = direction;
		}
	}

	public IEnumerator RunToCoroutine(Transform position, Direction direction = Direction.Null, float speedMultiplier = 1f)
	{
		yield return StartCoroutine(RunToCoroutine(position.position, direction, speedMultiplier));
	}

	protected virtual IEnumerator RunToSequence(Vector3 position, float speedMultiplier = 1f)
	{
		speedMultiplier = Mathf.Max(0.25f, speedMultiplier);
		targetPosition = position;
		characterDirection.FaceTarget(position);
		this.characterAnimator.Play(GetRunAnimation(), clearQueue: true);
		float finalRunSpeed = runSpeed * speedMultiplier;
		AnimationClip runClip = null;
		CharacterAnimator characterAnimator = this.characterAnimator;
		if (characterAnimator is CharacterAnimator3d characterAnimator3d)
		{
			AnimationClip clip;
			runClip = (clip = characterAnimator3d.Animator.GetClip(GetRunAnimation().SideName));
			if ((object)clip != null && !clip.isLooping)
			{
				AnimationEvent startEvt = characterAnimator3d.Animator.GetClipEventByStringParam(runClip, "start");
				AnimationEvent stopEvt = characterAnimator3d.Animator.GetClipEventByStringParam(runClip, "stop");
				if (startEvt != null && startEvt.time > 0.0167f)
				{
					do
					{
						yield return null;
					}
					while (characterAnimator3d.Animator.NormalizedTime() < startEvt.time / runClip.length);
				}
				if (stopEvt != null)
				{
					finalRunSpeed = Vector3.Distance(base.transform.position, targetPosition) / (stopEvt.time - characterAnimator3d.Animator.NormalizedTime() * runClip.length);
				}
				goto IL_0233;
			}
		}
		if (this.characterAnimator is CharacterAnimator3d characterAnimator3d2)
		{
			if (characterAnimator3d2.Animator != null)
			{
				characterAnimator3d2.Animator.speed = speedMultiplier;
			}
			if (characterAnimator3d2.FaceAnimator != null)
			{
				characterAnimator3d2.FaceAnimator.speed = speedMultiplier;
			}
		}
		goto IL_0233;
		IL_0233:
		yield return base.transform.DOMove(position, finalRunSpeed).SetSpeedBased().SetEase(Ease.Linear)
			.WaitForCompletion();
		if (this.characterAnimator is CharacterAnimator3d)
		{
			CharacterAnimator3d characterAnimator3d3 = (CharacterAnimator3d)this.characterAnimator;
			if (characterAnimator3d3.Animator != null)
			{
				characterAnimator3d3.Animator.speed = 1f;
			}
			if (characterAnimator3d3.FaceAnimator != null)
			{
				characterAnimator3d3.FaceAnimator.speed = 1f;
			}
		}
		if (runClip != null && !runClip.isLooping)
		{
			this.characterAnimator.AddToQueue(GetIdleAnimation(), autoPlay: true);
			yield return this.characterAnimator.WaitForAnimatorEvent("complete");
		}
		else
		{
			this.characterAnimator.Play(GetIdleAnimation(), clearQueue: true);
		}
		activeSequence = null;
	}

	public IEnumerator DrawWeaponCoroutine()
	{
		if (isInBattle)
		{
			yield break;
		}
		isInBattle = true;
		if (drawWeaponAnim.isNullOrEmpty)
		{
			characterAnimator.Play(GetIdleAnimation(), clearQueue: true);
			yield break;
		}
		weaponDrawSound.Play();
		characterAnimator.Play(drawWeaponAnim, clearQueue: true);
		characterAnimator.AddToQueue(GetIdleAnimation());
		yield return new WaitWhile(() => characterAnimator.IsPlaying(drawWeaponAnim));
	}

	public IEnumerator SheathWeaponCoroutine()
	{
		if (!isInBattle)
		{
			yield break;
		}
		isInBattle = false;
		if (sheathWeaponAnim.isNullOrEmpty)
		{
			characterAnimator.Play(GetIdleAnimation(), clearQueue: true);
			yield break;
		}
		weaponPutAwaySound.Play();
		characterAnimator.Play(sheathWeaponAnim, clearQueue: true);
		characterAnimator.AddToQueue(GetIdleAnimation());
		yield return new WaitWhile(() => characterAnimator.IsPlaying(sheathWeaponAnim));
	}

	public virtual void OnPointerDown(PointerEventData eventData)
	{
		if (PointerDownCharacter != null)
		{
			PointerDownCharacter(this);
		}
	}

	public virtual void StartChanneling(ChannelingAbility channelingAbility, ChannelingAbilityData channelingAbilityData, List<ITargetable> channelingTargets)
	{
		this.channelingAbility = channelingAbility;
		this.channelingAbilityData = channelingAbilityData;
		this.channelingTargets = new List<ITargetable>(channelingTargets);
		deadChannelingTargets = new List<ITargetable>();
		channelingTurnsRemaining = this.channelingAbilityData.duration;
		EventMessenger.Instance.AddListener<FormationChangedEvent>(HandleFormationChanged);
		EventMessenger.Instance.AddListener<FormationChangeStartedEvent>(HandleFormationChangeStarted);
		EventMessenger.Instance.AddListener<BaseCharacterDeathEvent>(Channeling_BaseCharacterDeathEvent);
		EventMessenger.Instance.AddListener<PlayerReviveEvent>(Channeling_PlayerReviveEvent);
	}

	public virtual void UpdateChanneling()
	{
		if (!(channelingAbility != null))
		{
			return;
		}
		channelingAbility.Tick(this, channelingTargets);
		EventMessenger.Instance.Raise(new ChannelingTickedEvent(this, channelingAbility, isForced: false));
		if (channelingTurnsRemaining >= 0)
		{
			channelingTurnsRemaining--;
			if (channelingTurnsRemaining <= 0)
			{
				StopChanneling();
			}
		}
	}

	public virtual void InterruptChanneling(object interruptionSource = null)
	{
		if (channelingAbility != null)
		{
			channelingAbility.Interrupt(this, channelingTargets, null, interruptionSource);
			StopChanneling(interruptionSource);
		}
	}

	public virtual void StopChanneling(object interruptionSource = null)
	{
		if (channelingAbility != null)
		{
			channelingAbility.isRemoved = true;
			channelingAbility.Finish(this, channelingTargets);
			UnityEngine.Object.Destroy(channelingAbility.gameObject);
			EventMessenger.Instance.Raise(new AbilityInterruptedEvent(this, channelingAbility, channelingAbilityData, interruptionSource));
			channelingAbility = null;
			channelingAbilityData = null;
			channelingTargets = null;
			deadChannelingTargets = null;
			EventMessenger.Instance.RemoveListener<FormationChangedEvent>(HandleFormationChanged);
			EventMessenger.Instance.RemoveListener<FormationChangeStartedEvent>(HandleFormationChangeStarted);
			EventMessenger.Instance.RemoveListener<BaseCharacterDeathEvent>(Channeling_BaseCharacterDeathEvent);
			EventMessenger.Instance.RemoveListener<PlayerReviveEvent>(Channeling_PlayerReviveEvent);
		}
	}

	public void ForceTick(string id = "")
	{
		if (channelingAbility != null)
		{
			channelingAbility.Tick(this, channelingTargets);
			EventMessenger.Instance.Raise(new ChannelingTickedEvent(this, channelingAbility, isForced: true, id));
		}
	}

	private void HandleFormationChangeStarted(FormationChangeStartedEvent e)
	{
		if (channelingAbility != null)
		{
			channelingAbility.OnFormationChangeStarted(this, channelingTargets);
		}
	}

	private void HandleFormationChanged(FormationChangedEvent e)
	{
		if (channelingAbility != null)
		{
			channelingAbility.OnFormationChanged(this, channelingTargets);
		}
	}

	private void Channeling_BaseCharacterDeathEvent(BaseCharacterDeathEvent evt)
	{
		if (channelingTargets.Contains(evt.BaseCharacter))
		{
			channelingTargets.Remove(evt.BaseCharacter);
			deadChannelingTargets.Add(evt.BaseCharacter);
		}
	}

	private void Channeling_PlayerReviveEvent(PlayerReviveEvent evt)
	{
		if (deadChannelingTargets.Contains(evt.Character))
		{
			deadChannelingTargets.Remove(evt.Character);
			channelingTargets.Add(evt.Character);
		}
	}

	public void EnterCastingState(CastAbility castAbility, CastAbilityData castAbilityData, List<ITargetable> castTargets, TargetSystemResult targetSystemResult, int castDuration)
	{
		this.castAbility = castAbility;
		this.castAbilityData = castAbilityData;
		this.castTargets = new List<ITargetable>(castTargets);
		castTargetSystemResult = ((targetSystemResult != null) ? new TargetSystemResult(targetSystemResult) : null);
		castTurnsRemaining = castDuration;
		castTargetPositions = null;
	}

	public virtual void EnterCastingState(CastAbility castAbility, CastAbilityData castAbilityData, List<BattlePosition> castTargetPositions, TargetSystemResult targetSystemResult, int castDuration)
	{
		this.castAbility = castAbility;
		this.castAbilityData = castAbilityData;
		this.castTargetPositions = new List<BattlePosition>(castTargetPositions);
		castTargetSystemResult = ((targetSystemResult != null) ? new TargetSystemResult(targetSystemResult) : null);
		castTurnsRemaining = castDuration;
		castTargets = null;
	}

	public bool UpdateCastingState(out CastResult castResult)
	{
		if (castAbilityData != null)
		{
			if (castTargetPositions != null)
			{
				castResult = new CastResult(this, castAbility, castAbilityData, castTargetPositions, castTargetSystemResult);
			}
			else
			{
				castResult = new CastResult(this, castAbility, castAbilityData, castTargets, castTargetSystemResult);
			}
			castTurnsRemaining--;
			if (castTurnsRemaining <= 0)
			{
				castAbility = null;
				castAbilityData = null;
				castTargets = null;
				castTargetPositions = null;
				castTargetSystemResult = null;
				OnCastEnded(castResult);
				return true;
			}
		}
		else
		{
			castResult = null;
		}
		return false;
	}

	public virtual void InterruptCasting(bool force = false)
	{
		if (this.castAbilityData != null)
		{
			this.castAbility.PreInterrupt(this);
			if (this.castAbility.canInterrupt | force)
			{
				CastAbility castAbility = this.castAbility;
				CastAbilityData castAbilityData = this.castAbilityData;
				List<ITargetable> targets = castTargets;
				List<BattlePosition> list = castTargetPositions;
				TargetSystemResult targetSystemResult = castTargetSystemResult;
				this.castAbility = null;
				this.castAbilityData = null;
				castTargets = null;
				castTargetPositions = null;
				castTargetSystemResult = null;
				castAbility.InterruptCasting(this);
				CastResult castResult = ((list == null) ? new CastResult(this, castAbility, castAbilityData, targets, targetSystemResult) : new CastResult(this, castAbility, castAbilityData, list, targetSystemResult));
				OnCastEnded(castResult);
				EventMessenger.Instance.Raise(new AbilityInterruptedEvent(this, castAbility, castAbilityData, null));
				UnityEngine.Object.Destroy(castAbility.gameObject);
			}
		}
	}

	protected virtual void OnCastEnded(CastResult castResult)
	{
	}

	public void AddVisualEffect(int uid)
	{
		if (!activeVisualEffects.ContainsKey(uid))
		{
			BCVisualEffectDefinition record = GameResources.Instance.bcVisualEffectDatabase.GetRecord(uid);
			if (record != null)
			{
				activeVisualEffects.Add(uid, null);
				LoadVisualEffect(record);
			}
		}
	}

	public void RemoveVisualEffect(int uid)
	{
		if (activeVisualEffects.TryGetValue(uid, out var value))
		{
			activeVisualEffects.Remove(uid);
			if (value != null)
			{
				value.Remove();
				OnVisualEffectRemoved(value);
			}
		}
	}

	public bool HasVisualEffect(int uid)
	{
		return activeVisualEffects.ContainsKey(uid);
	}

	public BCVisualEffect GetVisualEffect(int uid)
	{
		if (activeVisualEffects.ContainsKey(uid))
		{
			return activeVisualEffects[uid];
		}
		return null;
	}

	public List<BCVisualEffect> GetAllVisualEffects()
	{
		return new List<BCVisualEffect>(activeVisualEffects.Values);
	}

	private async void LoadVisualEffect(BCVisualEffectDefinition effectDefinition)
	{
		await LoadVisualEffectAsync(effectDefinition);
	}

	private async Task LoadVisualEffectAsync(BCVisualEffectDefinition effectDefinition)
	{
		GameObject gameObject = await UTLAssetManager.Instance.GetPrefabInstantiatedAsync(effectDefinition.EffectPrefab);
		if (HasVisualEffect(effectDefinition.Uid) && gameObject != null)
		{
			BCVisualEffect component = gameObject.GetComponent<BCVisualEffect>();
			if (component != null)
			{
				activeVisualEffects[effectDefinition.Uid] = component;
				component.Init(this);
				OnVisualEffectAdded(component);
			}
		}
	}

	protected virtual void OnVisualEffectAdded(BCVisualEffect visualEffect)
	{
		VisualEffectAdded?.Invoke(visualEffect);
	}

	protected virtual void OnVisualEffectRemoved(BCVisualEffect visualEffect)
	{
		VisualEffectRemoved?.Invoke(visualEffect);
	}

	public virtual CharacterAnimationNamePair GetIdleAnimation()
	{
		if (!stunnedAnim.isNullOrEmpty && (StatusEffectManager.HasStatusEffect(StatusEffectName.Stun) || StatusEffectManager.HasStatusEffect(StatusEffectName.Shock)))
		{
			return stunnedAnim;
		}
		if (isCasting)
		{
			return castAbilityData.castLoopAnim;
		}
		if (isChanneling)
		{
			return channelingAbilityData.channelLoopAnim;
		}
		if (!isInBattle || idleBattleAnim.isNullOrEmpty)
		{
			return idleAnim;
		}
		return idleBattleAnim;
	}

	public virtual CharacterAnimationNamePair GetRunAnimation()
	{
		if (!isInBattle || runBattleAnim.isNullOrEmpty)
		{
			return runAnim;
		}
		return runBattleAnim;
	}

	public virtual CharacterAnimationNamePair GetHitAnimation()
	{
		return hitAnim;
	}

	public virtual CharacterAnimationNamePair GetDeathAnimation()
	{
		return deathAnim;
	}

	public virtual CharacterAnimationNamePair GetBlockAnimation()
	{
		return blockAnim;
	}

	public virtual CharacterAnimationNamePair GetReviveAnimation()
	{
		if (!isInBattle || reviveBattleAnim.isNullOrEmpty)
		{
			return reviveAnim;
		}
		return reviveBattleAnim;
	}

	public virtual bool IsIdleAnimation(CharacterAnimationNamePair anim)
	{
		if (!anim.isNullOrEmpty)
		{
			if (anim == idleAnim)
			{
				return true;
			}
			if (anim == idleBattleAnim)
			{
				return true;
			}
			if (anim == stunnedAnim)
			{
				return true;
			}
			if (castAbilityData != null && anim == castAbilityData.castLoopAnim)
			{
				return true;
			}
			if (channelingAbilityData != null && anim == channelingAbilityData.channelLoopAnim)
			{
				return true;
			}
		}
		return false;
	}

	public virtual bool IsCurrentAnimationIdle()
	{
		if (!characterAnimator.CurrentAnimation.isNullOrEmpty)
		{
			if (characterAnimator.CurrentAnimation == idleAnim)
			{
				return true;
			}
			if (characterAnimator.CurrentAnimation == idleBattleAnim)
			{
				return true;
			}
			if (characterAnimator.CurrentAnimation == stunnedAnim)
			{
				return true;
			}
			if (isCasting && characterAnimator.CurrentAnimation == castAbilityData.castLoopAnim)
			{
				return true;
			}
			if (isChanneling && characterAnimator.CurrentAnimation == channelingAbilityData.channelLoopAnim)
			{
				return true;
			}
		}
		return false;
	}

	public void RefreshIdlesInQueue()
	{
		for (int i = 0; i < characterAnimator.Queue.Count; i++)
		{
			if (IsIdleAnimation(characterAnimator.Queue[i]))
			{
				characterAnimator.Queue[i] = GetIdleAnimation();
			}
		}
	}

	public void SetCurrentHealth(int health, bool allowOverheal = false, float overhealPercentageAllowed = 0f)
	{
		if (health < CurrentHealthValue)
		{
			health = Mathf.Max(health, healthClampMin);
		}
		else if (health >= CurrentHealthValue)
		{
			health = ((!allowOverheal) ? Mathf.Clamp(health, healthClampMin, Stats.MaxHealthStat.Value) : Mathf.Min(health, Mathf.Max(Mathf.RoundToInt((float)Stats.MaxHealthStat.Value * (1f + overhealPercentageAllowed)), CurrentHealthValue)));
		}
		if (health != CurrentHealthValue)
		{
			int delta = health - CurrentHealthValue;
			Character.CurrentHitPoints = health;
			OnHealthUpdated(delta);
			if (IsDead)
			{
				OnDeath();
			}
		}
		else
		{
			Character_HealthUpdated();
		}
	}

	public void SetCurrentArmor(int armor)
	{
		if (armor == CurrentArmorValue)
		{
			return;
		}
		int num = armor - CurrentArmorValue;
		Character.CurrentArmor = armor;
		if (armorFX != null && armorFX.activeInHierarchy)
		{
			ObjectPool.PoolObject(armorFX);
		}
		armorFX = ObjectPool.GetObject("ArmorPack_FX", CenterPosition);
		if (armorFX != null)
		{
			armorFX.transform.SetParent(base.transform);
			armorFX.transform.localRotation = Quaternion.identity;
			armorFX.transform.localScale = Vector3.one;
			Animator componentInChildren = armorFX.GetComponentInChildren<Animator>();
			if (armor > 0)
			{
				componentInChildren.Play((num > 0) ? "activate" : "hit");
			}
			else
			{
				componentInChildren.Play("break");
			}
		}
		OnArmorUpdated(num);
	}

	public void AddArmor(int armor)
	{
		SetCurrentArmor(CurrentArmorValue + armor);
	}

	public void RemoveArmor(int armor)
	{
		SetCurrentArmor(CurrentArmorValue - armor);
	}

	public BaseAbilityData GetAbilityDataByName(string abilityName)
	{
		for (int i = 0; i < abilityData.Length; i++)
		{
			if (abilityData[i].name == abilityName)
			{
				return abilityData[i];
			}
		}
		return null;
	}

	public T GetAbilityDataByType<T>() where T : BaseAbilityData
	{
		for (int i = 0; i < abilityData.Length; i++)
		{
			if (abilityData[i] is T result)
			{
				return result;
			}
		}
		return null;
	}

	protected virtual void HandleDamageResult(DamageResult damageResult)
	{
		if (damageResult.totalDamage > 0 && !damageResult.isMiss)
		{
			if (IsAlive || (!damageResult.allowDeath && !isPlayingDeath))
			{
				if (damageResult.totalDamage > 0 && isChanneling && channelingAbilityData.isInterruptible && (!channelingAbilityData.canBlockInterruption || damageResult.starBonusType != BonusStarResultType.Perfect))
				{
					InterruptChanneling(damageResult);
				}
				if (damageResult.totalDamage > 0 && isCasting && castAbilityData.isInterruptible && (!castAbilityData.canBlockInterruption || (damageResult.starBonusType != BonusStarResultType.Normal && damageResult.starBonusType != BonusStarResultType.Perfect)))
				{
					InterruptCasting();
				}
				IBattleState currentBattleState = GameController.Instance.battleController.currentBattleState;
				bool flag = (this is EnemyCharacter && currentBattleState is WaitingForEnemyTurnState waitingForEnemyTurnState && waitingForEnemyTurnState.actingCharacter == this) || (this is PlayerCharacter && currentBattleState is WaitingForActionState waitingForActionState && waitingForActionState.actingCharacter == this);
				Shielded shielded = StatusEffectManager.GetStatusEffect(StatusEffectName.Shielded) as Shielded;
				if ((shielded == null || shielded.ShieldOwner != this) && !flag && damageResult.direction != Direction.Null)
				{
					if (damageResult.source is Projectile projectile)
					{
						characterDirection.FaceTarget(projectile.shooter.gameObject.transform);
					}
					else if (damageResult.source != null)
					{
						characterDirection.FaceTarget(damageResult.source.gameObject.transform);
					}
				}
				if ((damageResult.isDefensiveStarBonus && CanBlock) || (damageResult.sourceAbility is PurpleBoi_ThousandSlapsAbility && StatusEffectManager.HasStatusEffect(StatusEffectName.Counter)))
				{
					if (!flag)
					{
						characterAnimator.PlayFromFrame(GetBlockAnimation(), 0, clearQueue: true);
						characterAnimator.AddToQueue(GetIdleAnimation(), autoPlay: false, StatusEffectManager.HasStatusEffect(StatusEffectName.Counter));
					}
					if (damageResult.starBonusType == BonusStarResultType.Perfect)
					{
						perfectBlockSound.Play(base.transform.position);
					}
					else
					{
						blockSound.Play(base.transform.position);
					}
					return;
				}
				if (!flag || (damageResult.allowAbilityInterruption && (!(this is PlayerCharacter) || (currentBattleState is WaitingForActionState waitingForActionState2 && waitingForActionState2.abilityData.isCancellable))))
				{
					characterAnimator.PlayFromFrame(GetHitAnimation(), 0, clearQueue: true);
					characterAnimator.AddToQueue(GetIdleAnimation(), autoPlay: false, StatusEffectManager.HasStatusEffect(StatusEffectName.Counter));
				}
				hurtSound.Play(base.transform.position);
				if (hurtEffectPrefab != null)
				{
					ObjectPool.GetObject(hurtEffectPrefab, CenterPosition);
				}
			}
			else if (damageResult.allowDeath)
			{
				if (hurtEffectPrefab != null)
				{
					ObjectPool.GetObject(hurtEffectPrefab, CenterPosition);
				}
				Kill(damageResult.source);
			}
			return;
		}
		if (damageResult.isDefensiveStarBonus && CanBlock && !damageResult.isMiss)
		{
			characterDirection.FaceTarget(damageResult.source?.gameObject.transform);
			characterAnimator.PlayFromFrame(GetBlockAnimation(), 0, clearQueue: true);
			characterAnimator.AddToQueue(GetIdleAnimation());
			if (damageResult.starBonusType == BonusStarResultType.Perfect)
			{
				perfectBlockSound.Play(base.transform.position);
			}
			else
			{
				blockSound.Play(base.transform.position);
			}
		}
		if (damageResult.isMiss)
		{
			missSound.Play(base.transform.position);
		}
	}

	protected void AddLowHealthTween()
	{
		if (allowLowHealthTween && lowHealthTween == null)
		{
			Sequence sequence = DOTween.Sequence().SetLoops(-1, LoopType.Yoyo).OnKill(() =>
			{
				FillColor = new Color(1f, 1f, 1f, 0f);
			});
			sequence.Append(DOTween.To(() => FillColor, (Color x) =>
			{
				FillColor = x;
			}, new Color(1f, 0f, 0f, 0f), 0f));
			sequence.Append(DOTween.To(() => FillColor, (Color x) =>
			{
				FillColor = x;
			}, new Color(1f, 0f, 0f, 0.5f), 1f).SetEase(Ease.Linear));
			sequence.Append(DOTween.To(() => FillColor, (Color x) =>
			{
				FillColor = x;
			}, new Color(1f, 0f, 0f, 0f), 1f).SetEase(Ease.Linear));
			lowHealthTween = AddFillTween(sequence, FillTween.TweenType.Default, "LowHealthTween");
		}
	}

	protected void RemoveLowHealthTween()
	{
		if (lowHealthTween != null)
		{
			RemoveFillTween(lowHealthTween);
			lowHealthTween = null;
		}
	}

	protected virtual void HandleHealResult(HealResult healResult)
	{
	}

	protected virtual IEnumerator PlayDeath()
	{
		if (!isPlayingDeath)
		{
			isPlayingDeath = true;
			CharacterAnimationNamePair curDeathAnim = GetDeathAnimation();
			characterAnimator.Play(curDeathAnim, clearQueue: true);
			deathSound.Play(base.transform.position);
			yield return new WaitWhile(() => characterAnimator.IsPlaying(curDeathAnim));
			isPlayingDeath = false;
			OnDeathCompleted();
			OnDeathCompletedCharacter();
		}
	}

	protected void OnDeathCompleted()
	{
		DeathCompleted?.Invoke();
	}

	protected void OnDeathCompletedCharacter()
	{
		DeathCompletedCharacter?.Invoke(this);
	}

	public FillTween AddFillTween(Tween fillTween, FillTween.TweenType tweenType = FillTween.TweenType.Default, string id = null)
	{
		if (fillTween == null)
		{
			return null;
		}
		FillTween fillTween2 = new FillTween(fillTween, tweenType, id);
		fillTweens.Add(fillTween2);
		UpdateCurrentFillTween();
		return fillTween2;
	}

	public void RemoveFillTween(FillTween fillTween, bool forceCompleteTween = false)
	{
		if (fillTween == null)
		{
			return;
		}
		for (int num = fillTweens.Count - 1; num >= 0; num--)
		{
			FillTween fillTween2 = fillTweens[num];
			if (fillTween2 == fillTween)
			{
				fillTween2.tween.Kill(forceCompleteTween);
				fillTweens.RemoveAt(num);
				UpdateCurrentFillTween();
			}
		}
	}

	public void RemoveFillTween(string id, bool forceCompleteTween = false)
	{
		if (!string.IsNullOrWhiteSpace(id))
		{
			List<FillTween> list = fillTweens.FindAll((FillTween x) => x.id == id);
			while (list.Count > 0)
			{
				RemoveFillTween(list.Pop(), forceCompleteTween);
			}
		}
	}

	public bool HasFillTween(string id)
	{
		if (!string.IsNullOrWhiteSpace(id))
		{
			for (int i = 0; i < fillTweens.Count; i++)
			{
				if (fillTweens[i].id == id)
				{
					return true;
				}
			}
		}
		return false;
	}

	private void UpdateCurrentFillTween()
	{
		if (fillTweens.Count > 0)
		{
			fillTweens.Sort((FillTween a, FillTween b) => b.tweenType.CompareTo(a.tweenType));
			if (curFillTween != fillTweens[0])
			{
				curFillTween = fillTweens[0];
				curFillTween.tween.Play();
			}
			for (int num = 0; num < fillTweens.Count; num++)
			{
				FillTween fillTween = fillTweens[num];
				if (fillTween != curFillTween)
				{
					fillTween.tween.Pause();
				}
			}
		}
		else
		{
			curFillTween = null;
		}
	}

	public void UpdateRendererMaterials(Material mainMaterial, Material newMaterial)
	{
		Material cachedMaterial = SharedMaterialReinstantiater.GetCachedMaterial(mainMaterial);
		if (!(cachedMaterial != null))
		{
			return;
		}
		List<Renderer> list = mainRenderers[cachedMaterial];
		for (int i = 0; i < list.Count; i++)
		{
			Renderer renderer = list[i];
			if (!rendererMaterialIndices.ContainsKey(renderer) || !rendererMaterialIndices[renderer].ContainsKey(cachedMaterial))
			{
				continue;
			}
			List<int> list2 = rendererMaterialIndices[renderer][cachedMaterial];
			if (list2.Count > 0)
			{
				Material[] sharedMaterials = renderer.sharedMaterials;
				for (int j = 0; j < list2.Count; j++)
				{
					sharedMaterials[list2[j]] = newMaterial;
				}
				renderer.materials = sharedMaterials;
			}
		}
	}

	public Material GetCachedMaterialByIndex(Renderer renderer, int materialIndex)
	{
		if (rendererMaterialIndices.ContainsKey(renderer))
		{
			Dictionary<Material, List<int>> dictionary = rendererMaterialIndices[renderer];
			foreach (Material key in dictionary.Keys)
			{
				if (dictionary[key].Contains(materialIndex))
				{
					return key;
				}
			}
		}
		return null;
	}

	private bool V3Equal(Vector3 a, Vector3 b)
	{
		return (double)Vector3.SqrMagnitude(a - b) < 0.0001;
	}

	public void Kill(IDamageSender source)
	{
		StopChanneling();
		InterruptCasting();
		StatusEffectManager.RemoveAllStatusEffects();
		RemoveLowHealthTween();
		Death?.Invoke();
		DeathCharacter?.Invoke(this);
		EventMessenger.Instance.Raise(new BaseCharacterDeathEvent(this, source));
		StartCoroutine(PlayDeath());
	}

	public Vector3 GetClosestSidePosition(Vector3 fromPosition)
	{
		Vector3 vector = FrontPosition;
		Vector3 vector2 = BackPosition;
		float num = Vector3.Distance(vector, fromPosition);
		float num2 = Vector3.Distance(vector2, fromPosition);
		if (!(num < num2))
		{
			return vector2;
		}
		return vector;
	}

	public bool CanBeTargetedByAbility(BaseAbility ability)
	{
		return true;
	}

	public virtual void OnOutgoingDamage(DamageResult damageResult)
	{
		OutgoingDamage?.Invoke(damageResult);
		EventMessenger.Instance.Raise(new OutgoingDamageEvent(this, damageResult));
	}

	public virtual void OnDamageDealt(DamageResult damageResult)
	{
		DamageDealt?.Invoke(damageResult);
	}

	public virtual void OnHealthUpdated(int delta)
	{
		HealthUpdated?.Invoke(delta);
	}

	public void OnArmorUpdated(int delta)
	{
		ArmorUpdated?.Invoke(delta);
	}

	public void OnIncomingDamage(DamageResult damageResult)
	{
		IncomingDamage?.Invoke(damageResult);
	}

	public virtual void OnDamageReceived(DamageResult damageResult)
	{
		DamageReceived?.Invoke(damageResult);
	}

	public virtual void OnDamageReceivedLate(DamageResult damageResult)
	{
		DamageReceivedLate?.Invoke(damageResult);
	}

	public void OnIncomingHeal(HealResult healResult)
	{
		IncomingHeal?.Invoke(healResult);
	}

	public void OnHealReceived(HealResult healResult)
	{
		HealReceived?.Invoke(healResult);
	}

	public void OnDeath()
	{
		Died?.Invoke(this);
	}

	public virtual void DoDamage(DamageResult damageResult)
	{
		damageResult.source?.OnOutgoingDamage(damageResult);
		OnIncomingDamage(damageResult);
		if (!damageResult.isMiss)
		{
			if (damageResult.target != this)
			{
				damageResult.target.DoDamage(damageResult);
				return;
			}
			int num = damageResult.totalDamage;
			if (CurrentArmorValue > 0)
			{
				int num2 = CurrentArmorValue - num;
				SetCurrentArmor(num2);
				num = ((num2 < 0) ? Mathf.Abs(num2) : 0);
			}
			if (num > 0)
			{
				SetCurrentHealth(CurrentHealthValue - num);
			}
			OnDamageReceived(damageResult);
			damageResult.source?.OnDamageDealt(damageResult);
		}
		EventMessenger.Instance.Raise(new DamageResultEvent(damageResult));
		HandleDamageResult(damageResult);
		if (!damageResult.isMiss)
		{
			OnDamageReceivedLate(damageResult);
		}
	}

	public void DoHeal(HealResult healResult)
	{
		int currentHealthValue = CurrentHealthValue;
		if (healResult.source != null)
		{
			healResult.source.OnOutgoingHeal(healResult);
		}
		OnIncomingHeal(healResult);
		HealModifier.BaseValue = healResult.baseHealAmount;
		int baseHealAmount = (int)HealModifier.Value;
		HealModifier.BaseValue = healResult.criticalHealAmount;
		int criticalHealAmount = (int)HealModifier.Value;
		healResult.baseHealAmount = baseHealAmount;
		healResult.criticalHealAmount = criticalHealAmount;
		SetCurrentHealth(CurrentHealthValue + healResult.totalHealAmount, healResult.canOverheal, healResult.overhealPercentageAllowed);
		OnHealReceived(healResult);
		EventMessenger.Instance.Raise(new HealResultEvent(healResult, CurrentHealthValue - currentHealthValue));
		HandleHealResult(healResult);
	}

	public virtual RangedFloat ModifyTargetAOERange(RangedFloat initialRange)
	{
		return initialRange;
	}

	public virtual void OnOutgoingHeal(HealResult healResult)
	{
		if (OutgoingHeal != null)
		{
			OutgoingHeal(healResult);
		}
	}

	public virtual void ResetObject()
	{
		base.transform.localScale = new Vector3(defaultScale, defaultScale, defaultScale);
		characterAnimator.AnimatorRootTransform.gameObject.SetActive(value: true);
		characterAnimator.AnimatorRootTransform.localPosition = new Vector3(0f, 0.1f, 0f);
		if (AllRenderers != null)
		{
			FillColor = new Color(1f, 1f, 1f, 0f);
		}
		SetCurrentHealth(MaxHealthValue);
		SetCurrentArmor(0);
		isInBattle = false;
		skipDeathPooling = false;
		RemoveLowHealthTween();
		if (healthBarDisplayer != null)
		{
			healthBarDisplayer.SetActiveSkin("");
		}
	}
}
