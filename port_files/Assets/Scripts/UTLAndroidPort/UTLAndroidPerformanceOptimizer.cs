using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class UTLAndroidPerformanceOptimizer
{
    private static bool _hooked;
    private static bool _isVeryLowRam;
    private static bool _isLowEnd;
    private static int _targetMaxH = 900;
    private static readonly HashSet<int> _throttledParticleIds = new HashSet<int>();

    public static bool IsVeryLowRam
    {
        get { return _isVeryLowRam; }
    }

    public static bool IsLowEnd
    {
        get { return _isLowEnd; }
    }

    public static int Target3DHeight
    {
        get { return _targetMaxH; }
    }

    public static void SetUser3DResolutionHeight(int maxH)
    {
        _targetMaxH = maxH;
        ApplyResolutionHeight(maxH);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyAndroidPerformanceProfile()
    {
        RefreshProfile();
    }

    public static void RefreshProfile()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        int ramMB = SystemInfo.systemMemorySize;
        int cores = SystemInfo.processorCount;
        int perfPref = PlayerPrefs.GetInt("UTL_Launcher_PerfMode", 0); // 0=AUTO, 1=60FPS, 2=30FPS_2GB

        _isVeryLowRam = (perfPref == 2) || (perfPref == 0 && ramMB > 0 && ramMB <= 2300);
        _isLowEnd = _isVeryLowRam || (perfPref == 0 && ((ramMB > 0 && ramMB <= 3200) || (cores > 0 && cores <= 4)));

        ApplyQualityClamp();

        if (!_hooked)
        {
            _hooked = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
            UTLAssetManager.OnBundleLoadedSweep += OnBundleLoadedForLowEnd;
        }

        // Resolucao inicial inteligente (respeita escolha manual do usuario no menu)
        int maxH = _isVeryLowRam ? 360 : (_isLowEnd ? 480 : 900);
        if (PlayerPrefs.HasKey("UTL_UserResHeight"))
        {
            int savedH = PlayerPrefs.GetInt("UTL_UserResHeight", maxH);
            if (savedH >= 320 && savedH <= 2160)
            {
                if (perfPref != 2 || savedH <= 360)
                {
                    maxH = savedH;
                }
            }
        }
        _targetMaxH = maxH;
        ApplyResolutionHeight(maxH);
#endif
    }

    public static void ApplyResolutionHeight(int maxH)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        _targetMaxH = maxH;
        UTL3DResolutionScaler.EnsureNativeScreenResolution();
        UTL3DResolutionScaler.SetTarget3DHeight(maxH);
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private sealed class LowEndSceneWatcher : MonoBehaviour
    {
        private float _pendingAt = -1f;

        private void Update()
        {
            if (_pendingAt < 0f || Time.unscaledTime < _pendingAt) return;
            _pendingAt = -1f;
            OptimizeActiveScene();
        }

        public void TriggerSoon(float delay)
        {
            float target = Time.unscaledTime + delay;
            if (_pendingAt < 0f || target < _pendingAt)
            {
                _pendingAt = target;
            }
        }
    }

    private static LowEndSceneWatcher _watcher;
    private static float _lastAdditiveTrimTime = -20f;

    private static void EnsureWatcher(float delay)
    {
        if (!_isLowEnd) return;
        if (_watcher == null)
        {
            GameObject go = new GameObject("UTLLowEndOptimizerWatcher");
            Object.DontDestroyOnLoad(go);
            _watcher = go.AddComponent<LowEndSceneWatcher>();
        }
        _watcher.TriggerSoon(delay);
    }

    private static void OnBundleLoadedForLowEnd()
    {
        if (_isLowEnd && _watcher != null)
        {
            _watcher.TriggerSoon(1.5f);
        }
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _throttledParticleIds.Clear();
        ApplyQualityClamp();
        UTL3DResolutionScaler.EnsureNativeScreenResolution();
        UTL3DResolutionScaler.SetTarget3DHeight(_targetMaxH);
        UTL3DResolutionScaler.AttachToActive3DCameras();
        OptimizeActiveScene();
        EnsureWatcher(2.0f);
        if (_isVeryLowRam)
        {
            if (mode == LoadSceneMode.Single)
            {
                UTLAssetManager.TrimMemoryForLowRam(scene.name);
                UTLAndroidPort.AndroidTouchAndInputBridge.ClearLowRamCaches();
            }
            else if (Time.unscaledTime - _lastAdditiveTrimTime >= 10.0f)
            {
                _lastAdditiveTrimTime = Time.unscaledTime;
                UTLAssetManager.TrimMemoryForLowRam(scene.name);
                UTLAndroidPort.AndroidTouchAndInputBridge.ClearLowRamCaches();
            }
        }
    }

    private static void ApplyQualityClamp()
    {
        int perfPref = PlayerPrefs.GetInt("UTL_Launcher_PerfMode", 0);
        Debug.unityLogger.logEnabled = true;
        Debug.unityLogger.filterLogType = LogType.Error;

        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 0;
        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.pixelLightCount = 0;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
        QualitySettings.softParticles = false;
        QualitySettings.realtimeReflectionProbes = false;
        QualitySettings.particleRaycastBudget = _isLowEnd ? 4 : 64;
        QualitySettings.asyncUploadPersistentBuffer = true;

        if (perfPref == 1)
        {
            Application.targetFrameRate = 60;
            QualitySettings.masterTextureLimit = 0;
            QualitySettings.lodBias = 1.0f;
            QualitySettings.skinWeights = SkinWeights.TwoBones;
            QualitySettings.asyncUploadTimeSlice = 8;
            QualitySettings.asyncUploadBufferSize = 16;
            Time.fixedDeltaTime = 0.033333f;
        }
        else if (_isVeryLowRam)
        {
            Application.targetFrameRate = 30;
            QualitySettings.masterTextureLimit = 2;
            QualitySettings.lodBias = 0.45f;
            QualitySettings.skinWeights = SkinWeights.OneBone;
            QualitySettings.asyncUploadTimeSlice = 4;
            QualitySettings.asyncUploadBufferSize = 4;
            Time.fixedDeltaTime = 0.05f;
        }
        else if (_isLowEnd)
        {
            Application.targetFrameRate = 30;
            QualitySettings.masterTextureLimit = 1;
            QualitySettings.lodBias = 0.65f;
            QualitySettings.skinWeights = SkinWeights.OneBone;
            QualitySettings.asyncUploadTimeSlice = 8;
            QualitySettings.asyncUploadBufferSize = 16;
            Time.fixedDeltaTime = 0.04f;
        }
        else
        {
            Application.targetFrameRate = 60;
            QualitySettings.masterTextureLimit = 0;
            QualitySettings.lodBias = 1.0f;
            QualitySettings.skinWeights = SkinWeights.TwoBones;
            QualitySettings.asyncUploadTimeSlice = 8;
            QualitySettings.asyncUploadBufferSize = 16;
            Time.fixedDeltaTime = 0.033333f;
        }

        // CRITICO: manter true para que colliders 3D dos personagens em batalha acompanhem o movimento!
        Physics.autoSyncTransforms = true;
    }

    private static void OptimizeActiveScene()
    {
        Camera[] cams = Object.FindObjectsOfType<Camera>();
        for (int i = 0; i < cams.Length; i++)
        {
            Camera c = cams[i];
            if (c == null) continue;
            c.allowHDR = false;
            c.allowMSAA = false;
            c.allowDynamicResolution = false;
            c.depthTextureMode = DepthTextureMode.None;
        }

        Renderer[] renderers = Object.FindObjectsOfType<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (_isLowEnd)
            {
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            if (r is SkinnedMeshRenderer smr)
            {
                smr.updateWhenOffscreen = false;
            }
        }

        UTL3DResolutionScaler.AttachToActive3DCameras();

        if (!_isVeryLowRam) return;

        ParticleSystem[] pss = Object.FindObjectsOfType<ParticleSystem>();
        for (int i = 0; i < pss.Length; i++)
        {
            ParticleSystem ps = pss[i];
            if (ps == null) continue;
            int id = ps.GetInstanceID();
            if (_throttledParticleIds.Contains(id)) continue;
            _throttledParticleIds.Add(id);

            var main = ps.main;
            if (main.maxParticles > 8) main.maxParticles = 8;
            var em = ps.emission;
            if (em.enabled)
            {
                em.rateOverTimeMultiplier *= 0.30f;
            }
        }

        Light[] lights = Object.FindObjectsOfType<Light>();
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null) continue;
            l.shadows = LightShadows.None;
            if (l.type == LightType.Point || l.type == LightType.Spot)
            {
                l.enabled = false;
            }
        }
    }
#endif
}
