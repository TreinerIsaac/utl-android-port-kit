using System.Collections.Generic;
using System.Threading.Tasks;
using Grumpyface;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelLoaderController : MonoBehaviour
{
	public static LevelDefinition initLevelDefinition;

	public static int initStartPositionUid = -1;

	public static bool healOnLevelStart;

	public GameController gameController;

	public BattleController battleController;

	[Space]
	public UILoadingScreen loadingScreen;

	public UIRosesRoomLoadingScreen rrLoadingScreen;

	[Header("Debugging")]
	[LevelPopup]
	public int debugLevel = -1;

	private List<string> persistentBundles = new List<string>();

	public static LevelLoaderController Instance { get; private set; }

	public LevelDefinition ActiveLevelDefinition { get; private set; }

	public string ActiveBundleName { get; private set; }

	public string ActiveLevelName { get; private set; }

	public int ActiveStartPosition { get; private set; } = -1;

	public string ActiveBattleItemDataTag { get; private set; } = "";

	public string ActiveQuestItemDataTag { get; private set; } = "";

	public string ActiveCraftingItemDataTag { get; private set; } = "";

	public bool IsLoading { get; private set; }

	public int LoadStartFrame { get; private set; }

	public int LoadEndFrame { get; private set; }

	private void Awake()
	{
		Instance = this;
		loadingScreen.gameObject.SetActive(value: false);
		rrLoadingScreen.gameObject.SetActive(value: false);
	}

	private async void Start()
	{
		try
		{
			if (!UTLAssetManager.Instance.IsInitialized)
			{
				await new WaitUntil(() => UTLAssetManager.Instance.IsInitialized);
			}
			IsLoading = true;
			LoadStartFrame = Time.frameCount;
			ShowLoadingScreen(isReturningToTitle: false);

			string[] coreBundles = new string[] { "stage_common", "char_common", "enemy_common" };
			for (int i = 0; i < coreBundles.Length; i++)
			{
				AssetBundle cb = await UTLAssetManager.Instance.GetBundle(coreBundles[i]);
				if (cb != null)
				{
					persistentBundles.Add(cb.name);
				}
				else
				{
					Debug.LogError("[UTL_LOAD_ERR] Bundle essencial nulo em LevelLoaderController.Start: " + coreBundles[i]);
				}
			}

			await UTLAssetManager.Instance.CacheSpriteAtlasAsync("gui_ingame", "GUI_InGame_SpriteAtlas");
			Debug.Log("[LevelLoaderController] - Attempt to get LevelUI component");
			gameController.levelUI = Object.FindObjectOfType<LevelUI>();
			if (gameController.levelUI == null)
			{
				Debug.Log("[LevelLoaderController] - Load UICanvas from the prefabs bundle");
				GameObject gameObject = await UTLAssetManager.Instance.GetPrefabInstantiatedAsync("stage_common", "UICanvas");
				if (gameObject == null)
				{
					Debug.LogError("[UTL_LOAD_ERR] Falha ao instanciar UICanvas de stage_common");
					HideLoadingScreen();
					IsLoading = false;
					return;
				}
				gameController.levelUI = gameObject.GetComponent<LevelUI>();
			}
			gameController.levelUI.canvas.worldCamera = GameObject.Find("UICanvasCamera").GetComponent<Camera>();
			if (battleController.battleUI == null)
			{
				battleController.battleUI = GUICanvas.Instance.GetComponent<BattleUI>();
			}
			if (gameController.newUICanvas == null)
			{
				Debug.Log("[LevelLoaderController] - Load NewUICanvas from the prefabs bundle");
				GameObject gameObject = await UTLAssetManager.Instance.GetPrefabInstantiatedAsync("prefabs", "NewUICanvas");
				if (gameObject == null)
				{
					Debug.LogError("[UTL_LOAD_ERR] Falha ao instanciar NewUICanvas de prefabs");
					HideLoadingScreen();
					IsLoading = false;
					return;
				}
				gameController.newUICanvas = gameObject.GetComponent<NewUICanvas>();
			}
			gameController.newUICanvas.canvas.worldCamera = GameObject.Find("NewUICanvasCamera").GetComponent<Camera>();
			if (gameController.dialogueUI == null)
			{
				Debug.Log("[LevelLoaderController] - Load DialogueSystem from the prefabs bundle");
				GameObject gameObject = await UTLAssetManager.Instance.GetPrefabInstantiatedAsync("prefabs", "DialogueSystem");
				if (gameObject != null)
				{
					gameController.dialogueUI = gameObject.GetComponentInChildren<DialogueUI>();
				}
				else
				{
					Debug.LogError("[UTL_LOAD_ERR] Falha ao instanciar DialogueSystem de prefabs");
				}
			}
			Debug.Log("[LevelLoaderController] - Load the ObjectPool from the stage_common bundle");
			await UTLAssetManager.Instance.GetPrefabInstantiatedAsync("stage_common", "ObjectPool");
			if (initLevelDefinition != null && (initLevelDefinition is BlackHoleLevelDefinition || initLevelDefinition is RosesRoomLevelDefinition))
			{
				await LoadLevelAsync(initLevelDefinition, initStartPositionUid);
				initLevelDefinition = null;
				initStartPositionUid = -1;
			}
			else if (initLevelDefinition != null && initLevelDefinition.SceneAsset.HasBundleAndAssetNames)
			{
				Debug.Log("[LevelLoaderController] - Start loading \"" + initLevelDefinition.SceneAsset.AssetName + "\" from bundle \"" + initLevelDefinition.SceneAsset.BundleName + "\"");
				await LoadLevelAsync(initLevelDefinition, initStartPositionUid);
				initLevelDefinition = null;
				initStartPositionUid = -1;
			}
			else
			{
				LevelDefinition level = GameResources.Instance.levelDatabase.GetLevel(debugLevel);
				Debug.Log("[LevelLoaderController] - Start loading \"" + level.SceneAsset.AssetName + "\" from bundle \"" + level.SceneAsset.BundleName + "\"");
				await LoadLevelAsync(level);
			}
		}
		catch (System.Exception ex)
		{
			Debug.LogError("[UTL_LOAD_ERR] LevelLoaderController.Start exception: " + ex);
			HideLoadingScreen();
			IsLoading = false;
		}
	}

	private void OnDestroy()
	{
		Instance = null;
	}

	public async void LoadLevel(LevelDefinition levelDefinition, int startPosition = -1, bool save = false)
	{
		await LoadLevelAsync(levelDefinition, startPosition, save);
	}

	public async Task LoadLevelAsync(LevelDefinition levelDefinition, int startPosition = -1, bool save = false)
	{
		if (!UTLAssetManager.Instance.IsInitialized)
		{
			await new WaitUntil(() => UTLAssetManager.Instance.IsInitialized);
		}
		IsLoading = true;
		LoadStartFrame = Time.frameCount;
		if (save)
		{
			PlayerInfo.Save();
		}
		ShowLoadingScreen(isReturningToTitle: false);
		await new WaitForEndOfFrame();
		if (levelDefinition is RosesRoomLevelDefinition rosesRoomLevelDefinition)
		{
			await UnloadActiveLevelAsync(unloadBundle: true);
			SharedMaterialReinstantiater.ClearCache();
			if (rosesRoomLevelDefinition.Type == RosesRoomLevelDefinition.NodeType.CloudLobby || rosesRoomLevelDefinition.Type == RosesRoomLevelDefinition.NodeType.Boss)
			{
				string bundleName = levelDefinition.SceneAsset.BundleName;
				string assetName = levelDefinition.SceneAsset.AssetName;
				ActiveLevelDefinition = levelDefinition;
				ActiveBundleName = bundleName;
				ActiveLevelName = assetName;
				ActiveStartPosition = startPosition;
				ActiveBattleItemDataTag = "RosesRoom";
				ActiveQuestItemDataTag = "";
				ActiveCraftingItemDataTag = "";
				if (ActiveLevelDefinition != null)
				{
					PlayerInfo.Instance.StartLevel(ActiveLevelDefinition.Uid);
				}
				AsyncOperation loadOp = await UTLAssetManager.Instance.LoadLevelAsync(ActiveBundleName, ActiveLevelName, LoadSceneMode.Additive);
				if (loadOp != null)
				{
					await loadOp;
				}
				else
				{
					Debug.LogError("[UTL_LOAD_ERR] LoadLevelAsync op NULL for " + ActiveBundleName + "/" + ActiveLevelName);
				}
			}
			else
			{
				string activeBundleName = "";
				switch (rosesRoomLevelDefinition.Generator.LevelTheme.Uid)
				{
				case 0:
					activeBundleName = "chapter01";
					break;
				case 1:
					activeBundleName = "pol";
					break;
				case 2:
					activeBundleName = "chapter03";
					break;
				case 5:
					activeBundleName = "chapter02";
					break;
				case 6:
					activeBundleName = "chapter04";
					break;
				}
				ActiveLevelDefinition = levelDefinition;
				ActiveBundleName = activeBundleName;
				ActiveLevelName = "ProceduralLevel";
				ActiveStartPosition = startPosition;
				ActiveBattleItemDataTag = "RosesRoom";
				ActiveQuestItemDataTag = "";
				ActiveCraftingItemDataTag = "";
				if (ActiveLevelDefinition != null)
				{
					PlayerInfo.Instance.StartLevel(ActiveLevelDefinition.Uid);
				}
				await SceneManager.LoadSceneAsync(ActiveLevelName, LoadSceneMode.Additive);
				await Object.FindObjectOfType<GeneratorTest>().GenerateLevelAsync(rosesRoomLevelDefinition.Generator, PlayerInfo.Instance.RosesRoomModeProgress.IsFeatureUnlocked(RosesRoomFeatureName.SpawnBreakables), spawnChromaNodes: false, spawnGoo: false);
				if (rosesRoomLevelDefinition.Generator.LevelTheme.Uid == 6)
				{
					Shader.SetGlobalFloat("TextureSwitchCh4", 0f);
					Shader.SetGlobalFloat("TextureSwitchCh4Boss", 0f);
				}
				UIBonusStar.hideDefensiveStars = RosesRoomGameManager.Instance.Mode.HideDefensiveStars;
				RosesRoomGameManager.Instance.Init((RosesRoomModeNormalLevel)((RosesRoomLevelDefinition)ActiveLevelDefinition).Generator.NormalLevel);
			}
		}
		else if (levelDefinition is BlackHoleLevelDefinition blackHoleLevelDefinition)
		{
			await UnloadActiveLevelAsync(unloadBundle: true);
			SharedMaterialReinstantiater.ClearCache();
			if (blackHoleLevelDefinition.Type == BlackHoleLevelDefinition.NodeType.Boss)
			{
				string bundleName2 = levelDefinition.SceneAsset.BundleName;
				string assetName2 = levelDefinition.SceneAsset.AssetName;
				ActiveLevelDefinition = levelDefinition;
				ActiveBundleName = bundleName2;
				ActiveLevelName = assetName2;
				ActiveStartPosition = startPosition;
				ActiveBattleItemDataTag = (blackHoleLevelDefinition.Mode.AllowOutsideBattleItems ? "" : "BlackHole");
				ActiveQuestItemDataTag = "";
				ActiveCraftingItemDataTag = "";
				if (ActiveLevelDefinition != null)
				{
					PlayerInfo.Instance.StartLevel(ActiveLevelDefinition.Uid);
				}
				AsyncOperation loadOp = await UTLAssetManager.Instance.LoadLevelAsync(ActiveBundleName, ActiveLevelName, LoadSceneMode.Additive);
				if (loadOp != null)
				{
					await loadOp;
				}
				else
				{
					Debug.LogError("[UTL_LOAD_ERR] LoadLevelAsync op NULL for " + ActiveBundleName + "/" + ActiveLevelName);
				}
				BlackHoleModeBossLevel blackHoleModeBossLevel = blackHoleLevelDefinition.Mode.BossLevels[blackHoleLevelDefinition.BossLevelIndex];
				TreasureChest[] array = Object.FindObjectsOfType<TreasureChest>();
				for (int num = 0; num < array.Length; num++)
				{
					int num2 = 0;
					for (int num3 = 0; num3 < blackHoleModeBossLevel.treasureChestLootTables.Length; num3++)
					{
						num2 += blackHoleModeBossLevel.treasureChestLootTables[num3].weight;
					}
					LootTable lootTable = null;
					float num4 = Random.Range(0, num2);
					float num5 = 0f;
					for (int num6 = 0; num6 < blackHoleModeBossLevel.treasureChestLootTables.Length; num6++)
					{
						if (blackHoleModeBossLevel.treasureChestLootTables[num6].weight != 0)
						{
							num5 += (float)blackHoleModeBossLevel.treasureChestLootTables[num6].weight;
							if (num4 <= num5)
							{
								lootTable = blackHoleModeBossLevel.treasureChestLootTables[num6].lootTable;
								break;
							}
						}
					}
					array[num].lootTable = lootTable;
					array[num].RollAllLootItems = true;
				}
				EncounterEvent[] array2 = Object.FindObjectsOfType<EncounterEvent>();
				for (int num7 = 0; num7 < array2.Length; num7++)
				{
					for (int num8 = 0; num8 < array2[num7].encounter.enemies.Count; num8++)
					{
						array2[num7].encounter.enemies[num8].levelMode = blackHoleModeBossLevel.enemyLevelMode;
						array2[num7].encounter.enemies[num8].level = blackHoleModeBossLevel.enemyLevel;
						array2[num7].encounter.enemies[num8].levelRange = blackHoleModeBossLevel.enemyLevelRange;
					}
				}
				if (array2.Length != 0)
				{
					PostBlackHoleBossRoomEvent component = array2[0].GetComponent<PostBlackHoleBossRoomEvent>();
					if (component == null)
					{
						component = array2[0].gameObject.AddComponent<PostBlackHoleBossRoomEvent>();
						array2[0].GetComponent<Room>().onEnterRoomEvents.Add(component);
					}
				}
				if (ActiveLevelName.Contains("BH_Ch04"))
				{
					Shader.SetGlobalFloat("TextureSwitchCh4", 0f);
					Shader.SetGlobalFloat("TextureSwitchCh4Boss", 0f);
				}
			}
			else
			{
				string activeBundleName2 = "";
				switch (blackHoleLevelDefinition.Generator.LevelTheme.Uid)
				{
				case 0:
					activeBundleName2 = "chapter01";
					break;
				case 1:
					activeBundleName2 = "pol";
					break;
				case 2:
					activeBundleName2 = "chapter03";
					break;
				case 5:
					activeBundleName2 = "chapter02";
					break;
				case 6:
					activeBundleName2 = "chapter04";
					break;
				}
				ActiveLevelDefinition = levelDefinition;
				ActiveBundleName = activeBundleName2;
				ActiveLevelName = "ProceduralLevel";
				ActiveStartPosition = startPosition;
				ActiveBattleItemDataTag = (blackHoleLevelDefinition.Mode.AllowOutsideBattleItems ? "" : "BlackHole");
				ActiveQuestItemDataTag = "";
				ActiveCraftingItemDataTag = "";
				if ((blackHoleLevelDefinition.Mode.Uid == 1 || blackHoleLevelDefinition.Mode.Uid == 2) && blackHoleLevelDefinition.recordName.Text.Contains("BH-1") && !PlayerInfo.Instance.HasStartedLevel(ActiveLevelDefinition.Uid))
				{
					for (int num9 = 0; num9 < PlayerInfo.Instance.Party.Count; num9++)
					{
						PlayerInfo.Instance.Party[num9].CurrentHitPoints = PlayerInfo.Instance.Party[num9].MaxHitPoints;
					}
				}
				if (ActiveLevelDefinition != null)
				{
					PlayerInfo.Instance.StartLevel(ActiveLevelDefinition.Uid);
				}
				await SceneManager.LoadSceneAsync(ActiveLevelName, LoadSceneMode.Additive);
				await Object.FindObjectOfType<GeneratorTest>().GenerateLevelAsync(blackHoleLevelDefinition.Generator);
				if (blackHoleLevelDefinition.Generator.LevelTheme.Uid == 6)
				{
					Shader.SetGlobalFloat("TextureSwitchCh4", 0f);
					Shader.SetGlobalFloat("TextureSwitchCh4Boss", 0f);
				}
			}
			UIBonusStar.hideDefensiveStars = GameResources.Instance.BlackHoleModeDatabase.GetRecord(PlayerInfo.Instance.ActiveBlackHoleProgress.modeUid).HideDefensiveStars;
			AbilityEventController.instance.SetFirstHiddenDefensiveStar(!PlayerInfo.Instance.GetSwitchState(34) && UIBonusStar.hideDefensiveStars);
			SceneManager.MoveGameObjectToScene(new GameObject("BlackHoleGameManager", typeof(BlackHoleGameManager)), Object.FindObjectOfType<LevelRoot>().gameObject.scene);
		}
		else
		{
			string bundleName3 = levelDefinition.SceneAsset.BundleName;
			string levelName = levelDefinition.SceneAsset.AssetName;
			await UnloadActiveLevelAsync(!string.IsNullOrEmpty(ActiveBundleName) && ActiveBundleName != bundleName3);
			SharedMaterialReinstantiater.ClearCache();
			ActiveLevelDefinition = levelDefinition;
			ActiveBundleName = bundleName3;
			ActiveLevelName = levelName;
			ActiveStartPosition = startPosition;
			ActiveBattleItemDataTag = "";
			ActiveQuestItemDataTag = "";
			ActiveCraftingItemDataTag = "";
			if (ActiveLevelDefinition != null)
			{
				PlayerInfo.Instance.StartLevel(ActiveLevelDefinition.Uid);
			}
			Debug.Log("LOAD LEVEL");
			AsyncOperation loadOp = await UTLAssetManager.Instance.LoadLevelAsync(ActiveBundleName, ActiveLevelName, LoadSceneMode.Additive);
			if (loadOp != null)
			{
				await loadOp;
			}
			else
			{
				Debug.LogError("[UTL_LOAD_ERR] LoadLevelAsync op NULL for " + ActiveBundleName + "/" + ActiveLevelName);
			}
			UIBonusStar.hideDefensiveStars = false;
			AbilityEventController.instance.SetFirstHiddenDefensiveStar(active: false);
		}
		await SetUpGameController();
	}

	public async void DelayedLoadLevel(LevelDefinition levelDefinition, float delay, int startPositionUid = -1, bool save = false)
	{
		await DelayedLoadLevelAsync(levelDefinition, delay, startPositionUid, save);
	}

	public async Task DelayedLoadLevelAsync(LevelDefinition levelDefinition, float delay, int startPositionUid = -1, bool save = false)
	{
		if (delay > 0f)
		{
			await new WaitForSeconds(delay);
		}
		await LoadLevelAsync(levelDefinition, startPositionUid, save);
	}

	public async void UnloadActiveLevel(bool unloadBundle)
	{
		await UnloadActiveLevelAsync(unloadBundle);
	}

	public async Task UnloadActiveLevelAsync(bool unloadBundle)
	{
		if (!UTLAssetManager.Instance.IsInitialized)
		{
			await new WaitUntil(() => UTLAssetManager.Instance.IsInitialized);
		}
		if (string.IsNullOrEmpty(ActiveLevelName))
		{
			return;
		}
		ObjectPool.PoolAllActive(instant: true);
		ObjectPool.RemoveAllNonPermanentTypes();
		await UTLAssetManager.Instance.UnloadLevelAsync(ActiveLevelName);
		if (unloadBundle)
		{
			UTLAssetManager.Instance.UnloadBundle(ActiveBundleName, unloadAllLoadedObjects: true, force: true);
			if (ActiveLevelName.Contains("BH") && ActiveLevelName.Contains("Boss"))
			{
				string bundleName = (ActiveLevelName.Contains("Ch01") ? "chapter01" : (ActiveLevelName.Contains("Ch02") ? "chapter02" : (ActiveLevelName.Contains("Ch03") ? "chapter03" : (ActiveLevelName.Contains("Ch04") ? "chapter04" : "pol"))));
				UTLAssetManager.Instance.UnloadBundle(bundleName, unloadAllLoadedObjects: true, force: true);
			}
		}
		EventMessenger.Instance.Raise(new LevelUnloadedEvent(ActiveLevelDefinition));
		ActiveLevelDefinition = null;
		ActiveBundleName = string.Empty;
		ActiveLevelName = string.Empty;
		ActiveStartPosition = -1;
		await Resources.UnloadUnusedAssets();
		gameController.ResetController();
		PlayerInfo.ResetToLastSaveState();
	}

	public async void ReloadLevel(bool healOnReload = false)
	{
		await ReloadLevelAsync(healOnReload);
	}

	public async Task ReloadLevelAsync(bool healOnReload = false)
	{
		ShowLoadingScreen(isReturningToTitle: false);
		LevelDefinition levelDefinitionRef = ActiveLevelDefinition;
		int startPositionUidRef = ActiveStartPosition;
		await UnloadActiveLevelAsync(unloadBundle: true);
		SharedMaterialReinstantiater.ClearCache();
		for (int i = 0; i < persistentBundles.Count; i++)
		{
			UTLAssetManager.Instance.UnloadBundle(persistentBundles[i], unloadAllLoadedObjects: true, force: false);
		}
		UTLAssetManager.Instance.ClearCachedSpriteAtlas("GUI_InGame_SpriteAtlas");
		initLevelDefinition = levelDefinitionRef;
		initStartPositionUid = startPositionUidRef;
		healOnLevelStart = healOnReload;
		SceneManager.LoadScene("LevelLoader");
	}

	public async void ExitToTitleScreen(bool resetSelectedSave = true)
	{
		await ExitToTitleScreenAsync(resetSelectedSave);
	}

	public async Task ExitToTitleScreenAsync(bool resetSelectedSave = true)
	{
		ShowLoadingScreen(isReturningToTitle: true);
		await UnloadActiveLevelAsync(unloadBundle: true);
		SharedMaterialReinstantiater.ClearCache();
		for (int i = 0; i < persistentBundles.Count; i++)
		{
			UTLAssetManager.Instance.UnloadBundle(persistentBundles[i], unloadAllLoadedObjects: true, force: false);
		}
		UTLAssetManager.Instance.ClearCachedSpriteAtlas("GUI_InGame_SpriteAtlas");
		RosesRoomRunProgress runProgress = null;
		PlayerInfoData playerInfoData = null;
		if (GameModeManager.Instance.ActiveMode == GameMode.RosesRoom)
		{
			if (RosesRoomGameManager.Instance != null)
			{
				runProgress = RosesRoomGameManager.Instance.RunProgress;
				Object.Destroy(RosesRoomGameManager.Instance.gameObject);
			}
			playerInfoData = PlayerInfo.Instance.GetPlayerInfoData();
		}
		PlayerInfo.Instance.ResetRosesRoom();
		if (resetSelectedSave)
		{
			UITitleScreen.IsSaveSlotSelected = false;
		}
		PlayerInfo.ResetToLastSaveState();
		if (runProgress != null && !runProgress.isAbandoned)
		{
			RosesRoomModeProgress rosesRoomModeProgress = PlayerInfo.Instance.RosesRoomModeProgress;
			RosesRoomModeCharacterData characterData = rosesRoomModeProgress.GetCharacterData(runProgress.startingCharacterUid);
			PlayerCharacterDefinition record = GameResources.Instance.characterDatabase.GetRecord<PlayerCharacterDefinition>(runProgress.startingCharacterUid);
			if (runProgress.numRoomsExplored > characterData.stats.roomsExploredRecord)
			{
				characterData.stats.roomsExploredRecord = runProgress.numRoomsExplored;
			}
			if (runProgress.numRoomsExplored > rosesRoomModeProgress.Stats.roomsExploredRecord)
			{
				rosesRoomModeProgress.Stats.roomsExploredRecord = runProgress.numRoomsExplored;
			}
			if (runProgress.numEnemiesDefeated > characterData.stats.enemiesDefeatedRecord)
			{
				characterData.stats.enemiesDefeatedRecord = runProgress.numEnemiesDefeated;
			}
			if (runProgress.numEnemiesDefeated > rosesRoomModeProgress.Stats.enemiesDefeatedRecord)
			{
				rosesRoomModeProgress.Stats.enemiesDefeatedRecord = runProgress.numEnemiesDefeated;
			}
			if (runProgress.numBattlesWon > characterData.stats.battlesWonRecord)
			{
				characterData.stats.battlesWonRecord = runProgress.numBattlesWon;
			}
			if (runProgress.numBattlesWon > rosesRoomModeProgress.Stats.battlesWonRecord)
			{
				rosesRoomModeProgress.Stats.battlesWonRecord = runProgress.numBattlesWon;
			}
			if (runProgress.numPerfects > characterData.stats.perfectsRecord)
			{
				characterData.stats.perfectsRecord = runProgress.numPerfects;
			}
			if (runProgress.numPerfects > rosesRoomModeProgress.Stats.perfectsRecord)
			{
				rosesRoomModeProgress.Stats.perfectsRecord = runProgress.numPerfects;
			}
			if (runProgress.TotalScore > characterData.stats.totalScoreRecord)
			{
				characterData.stats.totalScoreRecord = runProgress.TotalScore;
			}
			if (runProgress.TotalScore > rosesRoomModeProgress.Stats.totalScoreRecord)
			{
				rosesRoomModeProgress.Stats.totalScoreRecord = runProgress.TotalScore;
			}
			characterData.stats.numRuns++;
			rosesRoomModeProgress.Stats.numRuns++;
			if (runProgress.isRunComplete)
			{
				characterData.stats.numMissions++;
			}
			RosesRoomModeCharacterData rosesRoomModeCharacterData = playerInfoData.rosesRoomModeProgress.chars.Find((RosesRoomModeCharacterData x) => x.uid == runProgress.startingCharacterUid);
			characterData.rp = rosesRoomModeCharacterData.rp;
			characterData.rank = rosesRoomModeCharacterData.rank;
			for (int num = 0; num < playerInfoData.characters.Count; num++)
			{
				PlayerCharacterData playerCharacterData = playerInfoData.characters[num];
				RosesRoomModeCharacterData characterData2 = rosesRoomModeProgress.GetCharacterData(playerCharacterData.uid);
				characterData2.costumeUid = playerCharacterData.costumeUid;
				characterData2.costumePerkUid = playerCharacterData.costumePerkUid;
				characterData2.costumePerk2Uid = playerCharacterData.costumePerk2Uid;
			}
			rosesRoomModeProgress.AddNeatoPoints(playerInfoData.rosesRoomModeProgress.np - rosesRoomModeProgress.NeatoPoints);
			if (characterData.stats.numMissions == 1)
			{
				for (int num2 = 0; num2 < record.RosesRoomData.FirstMissionCompleteRewards.Length; num2++)
				{
					RosesRoomRankReward reward = record.RosesRoomData.FirstMissionCompleteRewards[num2];
					rosesRoomModeProgress.ProcessReward(reward);
				}
			}
			rosesRoomModeProgress.SetItems(playerInfoData.rosesRoomModeProgress.items);
			PlayerInfo.Instance.AchievementsData.Clear();
			PlayerInfo.Instance.AchievementsData.AddRange(playerInfoData.achievementsData.ConvertAll((AchievementData x) => x.Copy()));
			PlayerInfo.Instance.ActiveRosesRoomRunProgress.Reset();
			PlayerInfo.Save();
		}
		SceneManager.LoadScene("TitleScreen");
	}

	public async void ExitToCreditsScreen(bool resetSelectedSave = true)
	{
		await ExitToCreditsScreenAsync(resetSelectedSave);
	}

	public async Task ExitToCreditsScreenAsync(bool resetSelectedSave = true)
	{
		await UnloadActiveLevelAsync(unloadBundle: true);
		SharedMaterialReinstantiater.ClearCache();
		for (int i = 0; i < persistentBundles.Count; i++)
		{
			UTLAssetManager.Instance.UnloadBundle(persistentBundles[i], unloadAllLoadedObjects: true, force: false);
		}
		UTLAssetManager.Instance.ClearCachedSpriteAtlas("GUI_InGame_SpriteAtlas");
		if (resetSelectedSave)
		{
			UITitleScreen.IsSaveSlotSelected = false;
		}
		PlayerInfo.ResetToLastSaveState();
		SceneManager.LoadScene("Credits");
	}

	private async Task SetUpGameController()
	{
		LevelRoot levelRoot = Object.FindObjectOfType<LevelRoot>();
		for (int attempt = 0; attempt < 5 && levelRoot == null; attempt++)
		{
			await new WaitForEndOfFrame();
			levelRoot = Object.FindObjectOfType<LevelRoot>();
		}
		if (levelRoot == null)
		{
			Debug.LogError("[UTL_LOAD_ERR] LevelRoot nao encontrado apos carregar cena: " + ActiveLevelName + " (bundle=" + ActiveBundleName + ")");
			HideLoadingScreen();
			IsLoading = false;
			return;
		}
		gameController.levelRoot = levelRoot;
		gameController.explorationMusic = levelRoot.levelMusic;
		gameController.battleMusic = levelRoot.battleMusic;
		gameController.party.Clear();
		for (int i = 0; i < PlayerInfo.Instance.Party.Count; i++)
		{
			Character character = PlayerInfo.Instance.Party[i];
			PlayerCharacter playerCharacter = await gameController.GetPlayerCharacterAsync(character);
			gameController.party.Add(playerCharacter);
			await playerCharacter.InitAsync(character);
		}
		gameController.Initialize(ActiveStartPosition);
		PlayerInfo.Instance.SetLastLevel(ActiveLevelDefinition, ActiveStartPosition);
		if (ActiveLevelDefinition != null)
		{
			await new WaitForEndOfFrame();
			LevelProgress levelProgress = PlayerInfo.Instance.GetLevelProgress(ActiveLevelDefinition.Uid);
			if (levelProgress != null)
			{
				for (int j = 0; j < levelProgress.DroppedItems.Count; j++)
				{
					DroppedItemData droppedItemData = levelProgress.DroppedItems[j];
					Room roomAtGridPosition = gameController.levelRoot.zones[droppedItemData.zoneIndex].roomMap.GetRoomAtGridPosition(droppedItemData.gridPosY, droppedItemData.gridPosX);
					List<RoomWaypoint> validWaypoints = droppedItemData.GetValidWaypoints(roomAtGridPosition);
					ItemDropper itemDropper = roomAtGridPosition.GetItemDropper(droppedItemData.dropperGuid);
					if (droppedItemData.itemType == ItemType.Keepsake)
					{
						KeepsakePickup keepsakePickup = ObjectPool.GetObject<KeepsakePickup>("KeepsakePickup");
						keepsakePickup.Init(droppedItemData.keepsakeData);
						keepsakePickup.transform.position = new Vector3(droppedItemData.positionX, droppedItemData.positionY, droppedItemData.positionZ);
						keepsakePickup.DroppedItemUid = droppedItemData.uid;
						roomAtGridPosition.AddInteractiveObjectToRoom(keepsakePickup, validWaypoints);
					}
					else if (droppedItemData.itemType == ItemType.LightDoorKey)
					{
						LightDoorKeyPickup lightDoorKeyPickup = ObjectPool.GetObject<LightDoorKeyPickup>("LightDoorKeyPickup");
						lightDoorKeyPickup.ColorType = droppedItemData.lightKeyColor;
						lightDoorKeyPickup.transform.position = new Vector3(droppedItemData.positionX, droppedItemData.positionY, droppedItemData.positionZ);
						lightDoorKeyPickup.DroppedItemUid = droppedItemData.uid;
						lightDoorKeyPickup.guid = ((itemDropper != null) ? itemDropper.guid : null);
						roomAtGridPosition.AddInteractiveObjectToRoom(lightDoorKeyPickup, validWaypoints);
					}
					else
					{
						ItemPickup itemPickup = ObjectPool.GetObject<ItemPickup>("ItemPickup");
						itemPickup.Init(droppedItemData.itemUid);
						itemPickup.transform.position = new Vector3(droppedItemData.positionX, droppedItemData.positionY, droppedItemData.positionZ);
						itemPickup.DroppedItemUid = droppedItemData.uid;
						roomAtGridPosition.AddInteractiveObjectToRoom(itemPickup, validWaypoints);
					}
				}
			}
		}
		battleController.IgnoreItemUserRequirement = GameModeManager.Instance.ActiveMode == GameMode.RosesRoom;
		HideLoadingScreen();
		EventMessenger.Instance.Raise(new LevelLoadedEvent(ActiveLevelDefinition));
		IsLoading = false;
		LoadEndFrame = Time.frameCount;
		await gameController.EnterFirstRoom();
	}

	private void ShowLoadingScreen(bool isReturningToTitle)
	{
		if (GameModeManager.Instance.ActiveMode == GameMode.RosesRoom)
		{
			rrLoadingScreen.Init(isReturningToTitle);
			rrLoadingScreen.gameObject.SetActive(value: true);
		}
		else
		{
			loadingScreen.gameObject.SetActive(value: true);
		}
	}

	private void HideLoadingScreen()
	{
		loadingScreen.gameObject.SetActive(value: false);
		rrLoadingScreen.gameObject.SetActive(value: false);
	}
}
