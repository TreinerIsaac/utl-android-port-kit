using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ResolutionManager : MonoBehaviour
{
	public static ResolutionManager Instance;

	public static bool FixedAspectRatio = true;

	public static float TargetAspectRatio = 1.7777778f;

	public static float WindowedAspectRatio = 1.7777778f;

	private int[] resolutions = new int[4] { 1280, 1400, 1600, 1920 };

	public Resolution DisplayResolution;

	public List<Vector2> WindowedResolutions;

	public List<Vector2> FullscreenResolutions;

	private int currWindowedRes;

	private int currFullscreenRes;

	public Vector2 CurrentResolution
	{
		get
		{
			if (!Screen.fullScreen)
			{
				return WindowedResolutions[currWindowedRes];
			}
			return FullscreenResolutions[currFullscreenRes];
		}
	}

	private void Awake()
	{
		Instance = this;
	}

	private void Start()
	{
		StartCoroutine(StartRoutine());
	}

	private void printResolution()
	{
		Debug.Log("Current res: " + Screen.currentResolution.width + "x" + Screen.currentResolution.height);
	}

	private IEnumerator StartRoutine()
	{
		DisplayResolution = Screen.resolutions.GetLastElement();
		InitResolutions();
		yield break;
	}

	private void InitResolutions()
	{
#if UNITY_ANDROID && !UNITY_EDITOR
                // UTL_ANDROID_RES_LIST: popula opcoes reais de resolucao mantendo a proporcao da tela
                int nativeW = Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : Screen.currentResolution.width;
                int nativeH = Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : Screen.currentResolution.height;
                if (nativeW < nativeH) { int tmp = nativeW; nativeW = nativeH; nativeH = tmp; }
                float aspect = (nativeH > 0) ? ((float)nativeW / (float)nativeH) : (16f / 9f);
                WindowedResolutions = new List<Vector2>();
                FullscreenResolutions = new List<Vector2>();
                int[] targetHeights = (SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize <= 2500)
                    ? new int[] { 320, 360, 440, 480, 540, 600, 720, 900, nativeH }
                    : new int[] { 480, 540, 720, 900, 1080, nativeH };
                foreach (int th in targetHeights)
                {
                    if (th <= 0 || th > nativeH) continue;
                    int tw = Mathf.RoundToInt(th * aspect);
                    if (tw % 2 != 0) tw++;
                    Vector2 v = new Vector2(tw, th);
                    bool dup = false;
                    for (int k = 0; k < FullscreenResolutions.Count; k++)
                    {
                        if (Mathf.Abs(FullscreenResolutions[k].y - v.y) < 16f) { dup = true; break; }
                    }
                    if (!dup)
                    {
                        FullscreenResolutions.Add(v);
                        WindowedResolutions.Add(v);
                    }
                }
                if (FullscreenResolutions.Count == 0)
                {
                    Vector2 v = new Vector2(nativeW, nativeH);
                    FullscreenResolutions.Add(v);
                    WindowedResolutions.Add(v);
                }
                FullscreenResolutions = FullscreenResolutions.OrderBy((Vector2 r) => r.y).ToList();
                WindowedResolutions = WindowedResolutions.OrderBy((Vector2 r) => r.y).ToList();
                int current3DH = PlayerPrefs.GetInt("UTL_UserResHeight", UTLAndroidPerformanceOptimizer.Target3DHeight > 0 ? UTLAndroidPerformanceOptimizer.Target3DHeight : nativeH);
                int bestIdx = FullscreenResolutions.Count - 1;
                float bestDiff = 99999f;
                for (int k = 0; k < FullscreenResolutions.Count; k++)
                {
                    float d = Mathf.Abs(FullscreenResolutions[k].y - current3DH);
                    if (d < bestDiff) { bestDiff = d; bestIdx = k; }
                }
                currFullscreenRes = bestIdx;
                currWindowedRes = bestIdx;
                return;
#endif
		float num = (float)DisplayResolution.width / (float)DisplayResolution.height;
		WindowedResolutions = new List<Vector2>();
		FullscreenResolutions = new List<Vector2>();
		int[] array = resolutions;
		foreach (int num2 in array)
		{
			if (num2 < DisplayResolution.width && (float)num2 < (float)DisplayResolution.width * 0.8f)
			{
				Vector2 item = new Vector2(num2, Mathf.Round((float)num2 / (FixedAspectRatio ? TargetAspectRatio : WindowedAspectRatio)));
				if (item.y < (float)DisplayResolution.height * 0.8f)
				{
					WindowedResolutions.Add(item);
				}
				FullscreenResolutions.Add(new Vector2(num2, Mathf.Round((float)num2 / num)));
			}
		}
		FullscreenResolutions.Add(new Vector2(DisplayResolution.width, DisplayResolution.height));
		Vector2 item2 = new Vector2((float)DisplayResolution.width * 0.5f, (float)DisplayResolution.height * 0.5f);
		if (item2.x > (float)resolutions[0] && FullscreenResolutions.IndexOf(item2) == -1)
		{
			FullscreenResolutions.Add(item2);
		}
		FullscreenResolutions = FullscreenResolutions.OrderBy((Vector2 resolution) => resolution.x).ToList();
		bool flag = false;
		if (Screen.fullScreen)
		{
			currWindowedRes = WindowedResolutions.Count - 1;
			for (int num3 = 0; num3 < FullscreenResolutions.Count; num3++)
			{
				if (FullscreenResolutions[num3].x == (float)Screen.width && FullscreenResolutions[num3].y == (float)Screen.height)
				{
					currFullscreenRes = num3;
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				SetResolution(FullscreenResolutions.Count - 1, fullscreen: true);
			}
			return;
		}
		currFullscreenRes = FullscreenResolutions.Count - 1;
		for (int num4 = 0; num4 < WindowedResolutions.Count; num4++)
		{
			if (WindowedResolutions[num4].x == (float)Screen.width && WindowedResolutions[num4].y == (float)Screen.height)
			{
				flag = true;
				currWindowedRes = num4;
				break;
			}
		}
		if (!flag)
		{
			SetResolution(WindowedResolutions.Count - 1, fullscreen: false);
		}
	}

	public void SetResolution(int index, bool fullscreen)
	{
#if UNITY_ANDROID && !UNITY_EDITOR
                if (FullscreenResolutions != null && FullscreenResolutions.Count > 0)
                {
                    int safeIdx = Mathf.Clamp(index, 0, FullscreenResolutions.Count - 1);
                    currFullscreenRes = safeIdx;
                    currWindowedRes = safeIdx;
                    Vector2 chosen = FullscreenResolutions[safeIdx];
                    PlayerPrefs.SetInt("UTL_UserResHeight", (int)chosen.y);
                    PlayerPrefs.Save();
                    UTLAndroidPerformanceOptimizer.SetUser3DResolutionHeight((int)chosen.y);
                }
                return;
#endif
		Vector2 vector = default;
		if (fullscreen)
		{
			currFullscreenRes = index;
			vector = FullscreenResolutions[currFullscreenRes];
		}
		else
		{
			currWindowedRes = index;
			vector = WindowedResolutions[currWindowedRes];
		}
		bool flag = Screen.fullScreen & !fullscreen;
		Debug.Log("Setting resolution to " + (int)vector.x + "x" + (int)vector.y + "     Fullscreen 2 Windowed: " + flag);
		Screen.SetResolution((int)vector.x, (int)vector.y, fullscreen);
		EventMessenger.Instance.Raise(new ScreenResolutionChangedEvent(vector));
		if (Application.platform == RuntimePlatform.OSXPlayer)
		{
			StopAllCoroutines();
			if (flag)
			{
				StartCoroutine(SetResolutionAfterResize(vector));
			}
		}
	}

	private IEnumerator SetResolutionAfterResize(Vector2 r)
	{
		int maxTime = 5;
		float time = Time.time;
		yield return null;
		yield return null;
		int lastW = Screen.width;
		int lastH = Screen.height;
		while (Time.time - time < (float)maxTime)
		{
			if (lastW != Screen.width || lastH != Screen.height)
			{
				Debug.Log("Resize! " + Screen.width + "x" + Screen.height);
				Screen.SetResolution((int)r.x, (int)r.y, Screen.fullScreen);
				EventMessenger.Instance.Raise(new ScreenResolutionChangedEvent(r));
				yield break;
			}
			yield return null;
		}
		Debug.Log("End waiting");
	}

	public void ToggleFullscreen()
	{
		SetResolution(Screen.fullScreen ? currWindowedRes : currFullscreenRes, !Screen.fullScreen);
	}
}
