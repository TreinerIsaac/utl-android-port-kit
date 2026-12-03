using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Scales only 3D world cameras via a lower-resolution RenderTexture while keeping
/// the native Android screen resolution intact for crisp UI, TMP fonts, and accurate touch input.
/// </summary>
public static class UTL3DResolutionScaler
{
    private static int _nativeW;
    private static int _nativeH;
    private static int _target3DHeight = 900;
    private static RenderTexture _sharedRt;
    private static int _rtW;
    private static int _rtH;
    private static bool _hooked;
    private static UTL3DCameraWatcher _watcher;
    private static readonly Camera[] _cameraBuffer = new Camera[32];

    public static int Target3DHeight
    {
        get { return _target3DHeight; }
    }

    public static bool IsScalingActive
    {
        get
        {
            CaptureNativeResolution();
            return _target3DHeight > 0 && _nativeH > 0 && _target3DHeight < _nativeH;
        }
    }

    private static void CaptureNativeResolution()
    {
        if (_nativeW > 0 && _nativeH > 0) return;

        int w = Screen.width;
        int h = Screen.height;
        if (w <= 0 || h <= 0)
        {
            w = (Display.main != null && Display.main.systemWidth > 0) ? Display.main.systemWidth : Screen.currentResolution.width;
            h = (Display.main != null && Display.main.systemHeight > 0) ? Display.main.systemHeight : Screen.currentResolution.height;
        }
        if (w < h)
        {
            int tmp = w;
            w = h;
            h = tmp;
        }
        if (w > 0 && h > 0)
        {
            _nativeW = w;
            _nativeH = h;
        }
    }

    public static void EnsureNativeScreenResolution()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        CaptureNativeResolution();
        if (_nativeW <= 0 || _nativeH <= 0) return;

        int curW = Screen.width;
        int curH = Screen.height;
        if (curW < curH)
        {
            int tmp = curW;
            curW = curH;
            curH = tmp;
        }
        if (curW != _nativeW || curH != _nativeH)
        {
            Screen.SetResolution(_nativeW, _nativeH, true);
        }
#endif
    }

    public static void SetTarget3DHeight(int height)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        CaptureNativeResolution();
        int clamped = height;
        if (clamped < 240) clamped = 240;
        if (_nativeH > 0 && clamped > _nativeH) clamped = _nativeH;

        if (_target3DHeight != clamped)
        {
            _target3DHeight = clamped;
            ReleaseRenderTexture();
        }

        EnsureHookedAndWatcher();
        AttachToActive3DCameras();
#endif
    }

    public static void AttachToActive3DCameras()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        EnsureHookedAndWatcher();
        bool active = IsScalingActive;
        if (!active)
        {
            ReleaseRenderTexture();
        }

        int count = Camera.GetAllCameras(_cameraBuffer);
        for (int i = 0; i < count; i++)
        {
            Camera cam = _cameraBuffer[i];
            _cameraBuffer[i] = null;
            if (cam == null) continue;

            if (active && IsCameraEligible(cam))
            {
                if (cam.GetComponent<UTL3DCameraHook>() == null)
                {
                    cam.gameObject.AddComponent<UTL3DCameraHook>();
                }
            }
            else
            {
                UTL3DCameraHook hook = cam.GetComponent<UTL3DCameraHook>();
                if (hook != null && cam.targetTexture == _sharedRt && _sharedRt != null)
                {
                    cam.targetTexture = null;
                }
            }
        }
#endif
    }

    private static void EnsureHookedAndWatcher()
    {
        if (!_hooked)
        {
            _hooked = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        if (_watcher == null && IsScalingActive)
        {
            GameObject go = new GameObject("UTL3DResolutionWatcher");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _watcher = go.AddComponent<UTL3DCameraWatcher>();
        }
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachToActive3DCameras();
    }

    internal static bool IsCameraEligible(Camera cam)
    {
        if (cam == null || !cam.enabled || !cam.gameObject.activeInHierarchy) return false;
        if (!IsScalingActive) return false;
        if (cam.cullingMask == 0) return false;
        if ((cam.cullingMask & (1 << 5)) != 0) return false; // UI layer
        if (cam.clearFlags == CameraClearFlags.Depth || cam.clearFlags == CameraClearFlags.Nothing) return false;
        if (cam.targetTexture != null && cam.targetTexture != _sharedRt) return false;

        string camName = cam.name;
        if (!string.IsNullOrEmpty(camName))
        {
            if (camName.IndexOf("UI", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (camName.IndexOf("George", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (camName.IndexOf("CharacterCamera", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (camName.IndexOf("Overlay", StringComparison.OrdinalIgnoreCase) >= 0) return false;
        }
        return true;
    }

    internal static RenderTexture GetOrCreateRenderTexture()
    {
        if (!IsScalingActive) return null;

        int screenW = Screen.width > 0 ? Screen.width : _nativeW;
        int screenH = Screen.height > 0 ? Screen.height : _nativeH;
        if (screenW <= 0 || screenH <= 0) return null;

        int targetH = Mathf.Clamp(_target3DHeight, 240, screenH);
        if (targetH >= screenH - 8) return null;

        float aspect = (float)screenW / (float)screenH;
        int targetW = Mathf.Max(64, Mathf.RoundToInt(targetH * aspect));
        if ((targetW & 1) != 0) targetW++;
        if ((targetH & 1) != 0) targetH++;

        if (_sharedRt != null && _sharedRt.IsCreated() && _rtW == targetW && _rtH == targetH)
        {
            return _sharedRt;
        }

        ReleaseRenderTexture();

        _sharedRt = new RenderTexture(targetW, targetH, 24, RenderTextureFormat.Default);
        _sharedRt.name = "UTL_3DScaledRT_" + targetW + "x" + targetH;
        _sharedRt.antiAliasing = 1;
        _sharedRt.useMipMap = false;
        _sharedRt.autoGenerateMips = false;
        _sharedRt.filterMode = FilterMode.Bilinear;
        _sharedRt.wrapMode = TextureWrapMode.Clamp;
        _sharedRt.Create();

        _rtW = targetW;
        _rtH = targetH;
        return _sharedRt;
    }

    private static void ReleaseRenderTexture()
    {
        if (_sharedRt != null)
        {
            int count = Camera.GetAllCameras(_cameraBuffer);
            for (int i = 0; i < count; i++)
            {
                Camera cam = _cameraBuffer[i];
                _cameraBuffer[i] = null;
                if (cam != null && cam.targetTexture == _sharedRt)
                {
                    cam.targetTexture = null;
                }
            }

            if (RenderTexture.active == _sharedRt)
            {
                RenderTexture.active = null;
            }
            _sharedRt.Release();
            UnityEngine.Object.Destroy(_sharedRt);
            _sharedRt = null;
        }
        _rtW = 0;
        _rtH = 0;
    }

    private sealed class UTL3DCameraWatcher : MonoBehaviour
    {
        private float _nextScanTime;

        private void Update()
        {
            if (Time.unscaledTime < _nextScanTime) return;
            _nextScanTime = Time.unscaledTime + 1.0f;
            if (IsScalingActive)
            {
                AttachToActive3DCameras();
            }
        }
    }

    [DisallowMultipleComponent]
    private sealed class UTL3DCameraHook : MonoBehaviour
    {
        private Camera _cam;
        private bool _redirected;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        private void OnPreCull()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            if (!IsCameraEligible(_cam))
            {
                if (_redirected && _cam != null && _cam.targetTexture == _sharedRt)
                {
                    _cam.targetTexture = null;
                }
                _redirected = false;
                return;
            }

            RenderTexture rt = GetOrCreateRenderTexture();
            if (rt == null)
            {
                _redirected = false;
                return;
            }

            _cam.targetTexture = rt;
            _redirected = true;
        }

        private void OnPostRender()
        {
            if (!_redirected || _cam == null) return;
            _redirected = false;
            RenderTexture rt = _sharedRt;
            _cam.targetTexture = null;
            if (rt != null)
            {
                Graphics.Blit(rt, (RenderTexture)null);
                rt.DiscardContents(true, true);
            }
        }

        private void OnDisable()
        {
            if (_redirected && _cam != null && _cam.targetTexture == _sharedRt)
            {
                _cam.targetTexture = null;
            }
            _redirected = false;
        }

        private void OnDestroy()
        {
            if (_redirected && _cam != null && _cam.targetTexture == _sharedRt)
            {
                _cam.targetTexture = null;
            }
            _redirected = false;
        }
    }
}
