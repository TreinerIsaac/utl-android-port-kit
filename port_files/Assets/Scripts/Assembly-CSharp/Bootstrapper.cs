using System.Globalization;
using System.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstrapper : MonoBehaviour
{
	private static string[] preloadBundles = new string[12]
	{
		"gui_titlescreen", "gui", "gui_stageselect", "gui_stageselectpaper", "prefabs", "pol", "char_steven", "char_garnet", "char_pearl", "char_amethyst",
		"gui_dialogue", "gui_dialogue_svg"
	};

	private void Awake()
	{
	}

	private async void Start()
	{
        await UTLAndroidBYOGLauncher.WaitUntilReadyAsync();
		Debug.Log("DEVICE NAME: " + DeviceHelper.GetDeviceName());
		UTLAndroidBYOGLauncher.ApplySavedPerformanceProfile();
		CultureInfo.DefaultThreadCurrentUICulture = (CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("en-US"));
		Input.multiTouchEnabled = false;
		DOTween.Init();
		await new WaitUntil(() => UTLAssetManager.Instance.IsInitialized);
		string text = ((Screen.width * Screen.height >= 2073600) ? "hd" : "sd");
		UTLAssetManager.Instance.SetActiveVariants(new string[1] { text });
		GameResources.Instance.Init();
		await UTLAssetManager.Instance.GetBundle("main");
		PlayerGameSettings.Instance.Init();
		StartAssetDownloads();
        SceneManager.LoadScene(1);
	}

	private async void StartAssetDownloads()
	{
		await StartAssetDownloadsAsync();
	}

	private async Task StartAssetDownloadsAsync()
	{
		string guiAtlas = "GUI_SpriteAtlas";
		string atlasName = "GUI_TitleScreen_SpriteAtlas";
		string stageSelectAtlas = "GUI_StageSelect_SpriteAtlas";
		string stageSelectPaperAtlas = "GUI_StageSelectPaper_SpriteAtlas";
		await UTLAssetManager.Instance.CacheSpriteAtlasAsync("gui_titlescreen", atlasName);
		UTLAssetManager.Instance.CacheSpriteAtlas("gui_stageselect", stageSelectAtlas);
		UTLAssetManager.Instance.CacheSpriteAtlas("gui_stageselectpaper", stageSelectPaperAtlas);
		UTLAssetManager.Instance.CacheSpriteAtlas("gui", guiAtlas);
	}
}
