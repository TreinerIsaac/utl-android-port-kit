using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using AssetBundles;
using Grumpyface;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;

public class UTLAssetManager : MonoBehaviour, IDebugGUI
{
    private static UTLAssetManager instance;
    private static bool staticAtlasHooked = false;

    public int debugFontSize = 10;

    private AssetBundleManager bundleManager;

    private static readonly Dictionary<string, SpriteAtlas> cachedSpriteAtlases = new Dictionary<string, SpriteAtlas>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, AssetBundle> directLoadedBundles = new Dictionary<string, AssetBundle>(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> _loadingBundlesGuard = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static AssetBundleManifest directManifest;
    private static bool directInitialized = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterEarlyAtlasHook()
    {
        if (!staticAtlasHooked)
        {
            staticAtlasHooked = true;
            SpriteAtlasManager.atlasRequested += OnStaticAtlasRequested;
        }
    }

    private static void OnStaticAtlasRequested(string atlasTag, Action<SpriteAtlas> callback)
    {
        if (string.IsNullOrEmpty(atlasTag) || callback == null) return;
        Debug.LogFormat("[UTL Port] Atlas Requested: {0}", atlasTag);

        if (cachedSpriteAtlases.TryGetValue(atlasTag, out SpriteAtlas cached) && cached != null)
        {
            callback(cached);
            return;
        }

        InitDirectManifestStatic();

        int idx = atlasTag.IndexOf("_SpriteAtlas", StringComparison.OrdinalIgnoreCase);
        string bundleName = idx > 0 ? atlasTag.Substring(0, idx).ToLower() : atlasTag.ToLower();

        AssetBundle bundle = LoadBundleDirectSyncStatic(bundleName);
        SpriteAtlas atlas = ResolveSpriteAtlasFromBundleStatic(bundle, atlasTag);

        // Verifica bundles ja carregados na RAM sem travar a CPU carregando todos os 9 GUI bundles
        if (atlas == null)
        {
            foreach (AssetBundle loadedAb in AssetBundle.GetAllLoadedAssetBundles())
            {
                if (loadedAb == null || loadedAb.isStreamedSceneAssetBundle) continue;
                atlas = ResolveSpriteAtlasFromBundleStatic(loadedAb, atlasTag);
                if (atlas != null) break;
            }
        }

        if (atlas == null && !string.Equals(bundleName, "gui", StringComparison.OrdinalIgnoreCase))
        {
            AssetBundle guiAb = LoadBundleDirectSyncStatic("gui");
            atlas = ResolveSpriteAtlasFromBundleStatic(guiAb, atlasTag);
        }

        if (atlas != null)
        {
            cachedSpriteAtlases[atlasTag] = atlas;
            callback(atlas);
        }
        else
        {
            Debug.LogWarningFormat("[UTL Port] SpriteAtlas nao encontrado: {0} (bundle {1})", atlasTag, bundleName);
        }
    }

    public static Sprite TryFindLoadedAtlasSprite(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;
        foreach (SpriteAtlas atlas in cachedSpriteAtlases.Values)
        {
            if (atlas == null) continue;
            Sprite sp = atlas.GetSprite(spriteName);
            if (sp != null && sp.texture != null && sp.texture.width > 4)
                return sp;
        }
        return null;
    }

    public static UTLAssetManager Instance
    {
        get
        {
            if (!DidApplicationQuit && instance == null)
            {
                instance = new GameObject("UTLAssetManager").AddComponent<UTLAssetManager>();
            }
            return instance;
        }
    }

    public static bool DidApplicationQuit { get; private set; }

    public bool IsPreloading { get; private set; }

    public float PreloadProgress { get; private set; }

    public bool IsInitialized
    {
        get
        {
            if (directInitialized) return true;
            if (bundleManager != null)
            {
                return bundleManager.Initialized;
            }
            return false;
        }
    }

    public AssetBundleManifest Manifest
    {
        get
        {
            if (directManifest != null) return directManifest;
            return bundleManager != null ? bundleManager.Manifest : null;
        }
    }

    public string HeaderName => "UTL Asset Manager";

    private static bool _loggedCacheDir = false;
    private static string GetAndroidCacheDir()
    {
        string priv = "/data/user/0/" + Application.identifier + "/files/utl_bundles";
        string p = Path.Combine(Application.persistentDataPath, "utl_bundles");
        string pub = "/storage/emulated/0/UTL_Bundles";
        string ext = "/storage/emulated/0/Android/data/" + Application.identifier + "/files/utl_bundles";
        string chosen = Directory.Exists(priv) ? priv : (Directory.Exists(p) ? p : (Directory.Exists(pub) ? pub : (Directory.Exists(ext) ? ext : p)));
        if (!_loggedCacheDir)
        {
            _loggedCacheDir = true;
            Debug.Log("[UTLAssetManager] CacheDir=" + chosen);
        }
        return chosen;
    }

    private static AssetBundle LoadBundleWithAndroidFallback(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        path = path.Replace('\\', '/');
        if (File.Exists(path))
        {
            AssetBundle ab = AssetBundle.LoadFromFile(path);
            if (ab != null) return ab;
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        if (path.Contains("!/assets/"))
        {
            AssetBundle apkAb = AssetBundle.LoadFromFile(path);
            if (apkAb != null) return apkAb;

            string fileName = Path.GetFileName(path);
            string cacheRoot = Path.Combine(Application.persistentDataPath, "utl_bundles_cache");
            if (!Directory.Exists(cacheRoot)) Directory.CreateDirectory(cacheRoot);
            string localCache = Path.Combine(cacheRoot, fileName);

            if (File.Exists(localCache))
            {
                AssetBundle cachedAb = AssetBundle.LoadFromFile(localCache);
                if (cachedAb != null) return cachedAb;
                try { File.Delete(localCache); } catch { }
            }

            string url = path.StartsWith("jar:") ? path : ("jar:file://" + path);
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                req.downloadHandler = new DownloadHandlerFile(localCache);
                req.SendWebRequest();
                float deadline = Time.realtimeSinceStartup + 10f;
                while (!req.isDone && Time.realtimeSinceStartup < deadline) { }
                if (req.result == UnityWebRequest.Result.Success && File.Exists(localCache))
                {
                    AssetBundle streamedAb = AssetBundle.LoadFromFile(localCache);
                    if (streamedAb != null) return streamedAb;
                }
            }
        }
#endif
        return null;
    }

    private static string GetBundlesFolderStatic()
    {
        // UTL_BYOG_EXTERNAL_BUNDLES_FIRST: usa AssetBundles importados pelo Launcher Android se existirem
        if (UTLAndroidBYOGLauncher.HasValidExternalBundles())
            return UTLAndroidBYOGLauncher.ExternalBundlesDir;
#if UNITY_ANDROID && !UNITY_EDITOR
        string cacheDir = GetAndroidCacheDir();
        if (Directory.Exists(cacheDir) && File.Exists(Path.Combine(cacheDir, "stage_common"))) return cacheDir;
        return Application.dataPath + "!/assets/utl_bundles";
#else
        string standalonePath = Path.Combine(Application.streamingAssetsPath, "AssetBundles", "StandaloneWindows");
        if (Directory.Exists(standalonePath)) return standalonePath;
        string winEditorPath = Path.Combine(Application.streamingAssetsPath, "AssetBundles", "WindowsEditor");
        if (Directory.Exists(winEditorPath)) return winEditorPath;
        return standalonePath;
#endif
    }

    private static bool PreferSdVariant()
    {
        return UTLAndroidPerformanceOptimizer.IsVeryLowRam
            || UTLAndroidPerformanceOptimizer.IsLowEnd
            || (Screen.width * Screen.height > 0 && Screen.width * Screen.height < 2073600);
    }

    private static string StripVariantSuffix(string name)
    {
        if (string.IsNullOrEmpty(name)) return "";
        if (name.EndsWith(".hd", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".sd", StringComparison.OrdinalIgnoreCase))
        {
            return name.Substring(0, name.Length - 3);
        }
        return name;
    }

    private static void AddUniqueCandidate(List<string> list, string candidate)
    {
        if (string.IsNullOrEmpty(candidate)) return;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], candidate, StringComparison.OrdinalIgnoreCase)) return;
        }
        list.Add(candidate);
    }

    private static AssetBundle LoadBundleDirectSyncStatic(string bundleName)
    {
        if (string.IsNullOrWhiteSpace(bundleName)) return null;
        string cleanName = bundleName.ToLowerInvariant();
        string baseName = StripVariantSuffix(cleanName);

        if (directLoadedBundles.TryGetValue(cleanName, out AssetBundle existing) && existing != null)
        {
            return existing;
        }
        if (baseName != cleanName && directLoadedBundles.TryGetValue(baseName, out AssetBundle baseExisting) && baseExisting != null)
        {
            directLoadedBundles[cleanName] = baseExisting;
            return baseExisting;
        }

        foreach (AssetBundle ab in AssetBundle.GetAllLoadedAssetBundles())
        {
            if (ab == null) continue;
            string loadedBase = StripVariantSuffix(ab.name);
            if (loadedBase.Equals(baseName, StringComparison.OrdinalIgnoreCase))
            {
                directLoadedBundles[cleanName] = ab;
                directLoadedBundles[baseName] = ab;
                return ab;
            }
        }

        if (!_loadingBundlesGuard.Add(baseName))
        {
            Debug.LogWarning("[UTL_LOAD_ERR] Ciclo de dependencia detectado ao carregar bundle: " + baseName);
            return null;
        }

        try
        {
            string folder = GetBundlesFolderStatic();
            bool preferSd = PreferSdVariant();
            List<string> candidates = new List<string>(5);
            if (preferSd)
            {
                AddUniqueCandidate(candidates, Path.Combine(folder, baseName + ".sd"));
                if (!cleanName.EndsWith(".hd", StringComparison.OrdinalIgnoreCase))
                {
                    AddUniqueCandidate(candidates, Path.Combine(folder, bundleName));
                    AddUniqueCandidate(candidates, Path.Combine(folder, cleanName));
                }
                AddUniqueCandidate(candidates, Path.Combine(folder, baseName));
                AddUniqueCandidate(candidates, Path.Combine(folder, baseName + ".hd"));
            }
            else
            {
                AddUniqueCandidate(candidates, Path.Combine(folder, bundleName));
                AddUniqueCandidate(candidates, Path.Combine(folder, cleanName));
                AddUniqueCandidate(candidates, Path.Combine(folder, baseName + ".hd"));
                AddUniqueCandidate(candidates, Path.Combine(folder, baseName));
                AddUniqueCandidate(candidates, Path.Combine(folder, baseName + ".sd"));
            }

            foreach (string path in candidates)
            {
                if (File.Exists(path) || path.Contains("!/assets/"))
                {
                    if (directManifest != null)
                    {
                        string[] deps = directManifest.GetDirectDependencies(Path.GetFileName(path));
                        if (deps != null)
                        {
                            for (int i = 0; i < deps.Length; i++)
                            {
                                if (!string.IsNullOrEmpty(deps[i]) && !StripVariantSuffix(deps[i]).Equals(baseName, StringComparison.OrdinalIgnoreCase))
                                {
                                    LoadBundleDirectSyncStatic(deps[i]);
                                }
                            }
                        }
                    }

                    AssetBundle loaded = LoadBundleWithAndroidFallback(path);
                    if (loaded != null)
                    {
                        directLoadedBundles[cleanName] = loaded;
                        directLoadedBundles[baseName] = loaded;
                        RebindShadersInBundleStatic(loaded);
                        return loaded;
                    }
                }
            }
            return null;
        }
        finally
        {
            _loadingBundlesGuard.Remove(baseName);
        }
    }

    private static void RebindPrefabShaders(GameObject go)
    {
        if (go == null) return;
        Shader uiFallback = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        Shader opaqueFallback = Shader.Find("Unlit/Texture") ?? Shader.Find("Mobile/Unlit (Supports Lightmap)") ?? Shader.Find("Standard");

        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rs.Length; i++)
        {
            Material[] mats = rs[i].sharedMaterials;
            for (int j = 0; j < mats.Length; j++)
            {
                FixSingleMaterialShader(mats[j], uiFallback, opaqueFallback);
            }
            ParticleSystemRenderer psr = rs[i] as ParticleSystemRenderer;
            if (psr != null && psr.trailMaterial != null)
            {
                FixSingleMaterialShader(psr.trailMaterial, uiFallback, opaqueFallback);
            }
        }

        // Safely fix custom materials on UI.Image (skipping TMP_SubMeshUI to avoid TMP crash)
        UnityEngine.UI.Image[] imgs = go.GetComponentsInChildren<UnityEngine.UI.Image>(true);
        for (int i = 0; i < imgs.Length; i++)
        {
            try
            {
                if (imgs[i] != null && imgs[i].material != null && imgs[i].material != UnityEngine.UI.Graphic.defaultGraphicMaterial)
                {
                    FixSingleMaterialShader(imgs[i].material, uiFallback, opaqueFallback);
                }
            }
            catch { }
        }

        TMPro.TMP_Text[] tmps = go.GetComponentsInChildren<TMPro.TMP_Text>(true);
        for (int i = 0; i < tmps.Length; i++)
        {
            try
            {
                if (tmps[i] == null) continue;
                if (tmps[i].font != null && tmps[i].font.material != null)
                {
                    FixSingleMaterialShader(tmps[i].font.material, uiFallback, opaqueFallback);
                }
                if (tmps[i].fontSharedMaterial != null)
                {
                    FixSingleMaterialShader(tmps[i].fontSharedMaterial, uiFallback, opaqueFallback);
                    tmps[i].SetMaterialDirty();
                }
            }
            catch { }
        }

        TMPro.TMP_SubMeshUI[] subMeshes = go.GetComponentsInChildren<TMPro.TMP_SubMeshUI>(true);
        for (int i = 0; i < subMeshes.Length; i++)
        {
            try
            {
                if (subMeshes[i] == null) continue;
                if (subMeshes[i].sharedMaterial != null)
                {
                    FixSingleMaterialShader(subMeshes[i].sharedMaterial, uiFallback, opaqueFallback);
                }
                if (subMeshes[i].spriteAsset != null && subMeshes[i].spriteAsset.material != null)
                {
                    FixSingleMaterialShader(subMeshes[i].spriteAsset.material, uiFallback, opaqueFallback);
                }
            }
            catch { }
        }

        Projector[] projs = go.GetComponentsInChildren<Projector>(true);
        for (int i = 0; i < projs.Length; i++)
        {
            try
            {
                if (projs[i] != null && projs[i].material != null)
                {
                    FixProjectorMaterial(projs[i].material);
                }
            }
            catch { }
        }
    }

        private static System.Collections.Generic.Dictionary<string, string> _utlMatShaderMap;

    private static string UTLResolveMaterialShaderName(Material mat)
    {
        if (mat == null) return "";
        if (_utlMatShaderMap == null)
        {
            _utlMatShaderMap = new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
            TextAsset ta = Resources.Load<TextAsset>("utl_material_shaders");
            if (ta != null)
            {
                string[] lines = ta.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    int sep = lines[i].IndexOf('=');
                    if (sep <= 0) sep = lines[i].IndexOf('\t');
                    if (sep > 0 && sep < lines[i].Length - 1)
                    {
                        string k = lines[i].Substring(0, sep).Trim();
                        string v = lines[i].Substring(sep + 1).Trim();
                        if (!string.IsNullOrEmpty(k) && !string.IsNullOrEmpty(v))
                            _utlMatShaderMap[k] = v;
                    }
                }
            }
        }
        string cleanMatName = mat.name;
        if (cleanMatName.EndsWith(" (Instance)"))
            cleanMatName = cleanMatName.Substring(0, cleanMatName.Length - 11);
        if (_utlMatShaderMap.TryGetValue(cleanMatName, out string mapped))
            return mapped;
        return (mat.shader != null) ? mat.shader.name : "";
    }

    public static void FixMaterialShaderPublic(Material mat)
    {
        if (mat == null) return;
        Shader uiFb = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        Shader opFb = Shader.Find("Unlit/Texture") ?? Shader.Find("Mobile/Unlit (Supports Lightmap)") ?? Shader.Find("Standard");
        FixSingleMaterialShader(mat, uiFb, opFb);
    }

    public static void FixTmpHierarchy(GameObject root, bool ensureReadableOnDark = false)
    {
        if (root == null) return;
        EnsureUTLFallbackShaders();
        if (_nativeApkShaders == null) CacheNativeApkShaders();

        Shader uiFb = _utlFbAlpha ?? Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        Shader opFb = _utlFbOpaque ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Mobile/Unlit (Supports Lightmap)");

        UnityEngine.UI.Image[] images = root.GetComponentsInChildren<UnityEngine.UI.Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            UnityEngine.UI.Image img = images[i];
            if (img == null) continue;
            try
            {
                if (img.material != null)
                {
                    FixSingleMaterialShader(img.material, uiFb, opFb);
                }
            }
            catch { }
        }

        TMPro.TMP_Text[] tmps = root.GetComponentsInChildren<TMPro.TMP_Text>(true);
        for (int i = 0; i < tmps.Length; i++)
        {
            TMPro.TMP_Text t = tmps[i];
            if (t == null) continue;
            try
            {
                if (t.font != null && t.font.material != null)
                {
                    FixSingleMaterialShader(t.font.material, uiFb, opFb);
                }
                if (t.fontSharedMaterial != null)
                {
                    FixSingleMaterialShader(t.fontSharedMaterial, uiFb, opFb);
                }
                else if (t.font != null && t.font.material != null)
                {
                    t.fontSharedMaterial = t.font.material;
                }

                if (ensureReadableOnDark)
                {
                    bool onDarkBg = false;
                    bool onBrightBg = false;
                    Transform p = t.transform.parent;
                    for (int depth = 0; depth < 5 && p != null; depth++, p = p.parent)
                    {
                        UnityEngine.UI.Image img = p.GetComponent<UnityEngine.UI.Image>();
                        if (img != null && img.enabled && img.color.a > 0.5f)
                        {
                            float imgLum = img.color.r * 0.299f + img.color.g * 0.587f + img.color.b * 0.114f;
                            if (imgLum > 0.72f)
                            {
                                onBrightBg = true;
                                break;
                            }
                            if (imgLum < 0.45f)
                            {
                                onDarkBg = true;
                                break;
                            }
                        }
                    }

                    if (!onBrightBg)
                    {
                        Color c = t.color;
                        float cLum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
                        if (c.a > 0.05f && cLum < 0.50f && (onDarkBg || cLum < 0.45f))
                        {
                            t.color = new Color(1f, 1f, 1f, c.a);
                        }

                        Material fm = t.fontSharedMaterial;
                        if (fm != null && fm.HasProperty("_FaceColor"))
                        {
                            Color fc = fm.GetColor("_FaceColor");
                            float fLum = fc.r * 0.299f + fc.g * 0.587f + fc.b * 0.114f;
                            if (fLum < 0.50f && (onDarkBg || fLum < 0.48f))
                            {
                                Material inst = t.fontMaterial;
                                if (inst != null)
                                {
                                    FixSingleMaterialShader(inst, uiFb, opFb);
                                    if (inst.HasProperty("_FaceColor"))
                                    {
                                        Color lifted = Color.Lerp(fc, new Color(1f, 1f, 1f, fc.a > 0.05f ? fc.a : 1f), 0.85f);
                                        inst.SetColor("_FaceColor", lifted);
                                    }
                                }
                            }
                        }
                    }
                }

                t.SetMaterialDirty();
            }
            catch { }
        }

        TMPro.TMP_SubMesh[] subMeshes = root.GetComponentsInChildren<TMPro.TMP_SubMesh>(true);
        for (int i = 0; i < subMeshes.Length; i++)
        {
            if (subMeshes[i] == null) continue;
            try
            {
                if (subMeshes[i].sharedMaterial != null) FixSingleMaterialShader(subMeshes[i].sharedMaterial, uiFb, opFb);
                if (subMeshes[i].spriteAsset != null && subMeshes[i].spriteAsset.material != null) FixSingleMaterialShader(subMeshes[i].spriteAsset.material, uiFb, opFb);
            }
            catch { }
        }

        TMPro.TMP_SubMeshUI[] subMeshUIs = root.GetComponentsInChildren<TMPro.TMP_SubMeshUI>(true);
        for (int i = 0; i < subMeshUIs.Length; i++)
        {
            if (subMeshUIs[i] == null) continue;
            try
            {
                if (subMeshUIs[i].sharedMaterial != null) FixSingleMaterialShader(subMeshUIs[i].sharedMaterial, uiFb, opFb);
                if (subMeshUIs[i].spriteAsset != null && subMeshUIs[i].spriteAsset.material != null) FixSingleMaterialShader(subMeshUIs[i].spriteAsset.material, uiFb, opFb);
            }
            catch { }
        }
    }

    public static System.Action OnBundleLoadedSweep;
    private static Shader _utlFbOpaque;
    private static Shader _utlFbAlpha;
    private static Shader _utlFbAdditive;
    private static Dictionary<string, Shader> _nativeApkShaders;
    private static HashSet<Shader> _nativeApkShaderSet;

    private static void CacheNativeApkShaders()
    {
        if (_nativeApkShaders != null) return;
        _nativeApkShaders = new Dictionary<string, Shader>(StringComparer.OrdinalIgnoreCase);
        _nativeApkShaderSet = new HashSet<Shader>();
        EnsureUTLFallbackShaders();

        Shader[] resShaders = Resources.LoadAll<Shader>("Shaders");
        for (int i = 0; i < resShaders.Length; i++)
        {
            Shader s = resShaders[i];
            if (s != null && s.isSupported && s.name != "Hidden/InternalErrorShader")
            {
                s.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                _nativeApkShaders[s.name] = s;
                _nativeApkShaderSet.Add(s);
            }
        }

        Shader[] loaded = Resources.FindObjectsOfTypeAll<Shader>();
        for (int i = 0; i < loaded.Length; i++)
        {
            Shader s = loaded[i];
            if (s != null && s.isSupported && s.name != "Hidden/InternalErrorShader")
            {
                _nativeApkShaders[s.name] = s;
                _nativeApkShaderSet.Add(s);
            }
        }

        string[] builtins = new string[] {
            "Sprites/Default", "UI/Default", "Unlit/Texture", "Unlit/Transparent", "Unlit/Transparent Cutout", "Unlit/Color",
            "Grayscale",
            "TextMeshPro/Distance Field", "TextMeshPro/Mobile/Distance Field", "TextMeshPro/Sprite",
            "Mobile/Particles/Alpha Blended", "Mobile/Particles/Additive",
            "Legacy Shaders/Particles/Alpha Blended", "Legacy Shaders/Particles/Alpha Blended Premultiply",
            "Legacy Shaders/Particles/Additive", "Legacy Shaders/Particles/Multiply",
            "UTL/Fallback/Opaque", "UTL/Fallback/Alpha", "UTL/Fallback/Additive", "Projector/BlendVertexColor", "ASESampleShaders/Projectors/ProjectorShadow", "ASE/Projector/Projector Outline", "Unlit/Transparent Color", "Unlit/Unlit Texture Tint", "VertexColor_Alpha"
        };
        for (int i = 0; i < builtins.Length; i++)
        {
            Shader s = Shader.Find(builtins[i]);
            if (s != null && s.isSupported && s.name != "Hidden/InternalErrorShader")
            {
                _nativeApkShaders[s.name] = s;
                _nativeApkShaderSet.Add(s);
            }
        }

        // Pre-resolve every shader name listed in utl_material_shaders.txt BEFORE any bundle loads
        try
        {
            TextAsset ta = Resources.Load<TextAsset>("utl_material_shaders");
            if (ta != null && !string.IsNullOrEmpty(ta.text))
            {
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string[] lines = ta.text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    int eq = lines[i].IndexOf('=');
                    if (eq <= 0 || eq >= lines[i].Length - 1) continue;
                    string sn = lines[i].Substring(eq + 1).Trim();
                    if (string.IsNullOrEmpty(sn) || !seen.Add(sn)) continue;
                    if (_nativeApkShaders.ContainsKey(sn)) continue;
                    Shader s = Shader.Find(sn);
                    if (s != null && s.isSupported && s.name != "Hidden/InternalErrorShader")
                    {
                        _nativeApkShaders[sn] = s;
                        _nativeApkShaderSet.Add(s);
                    }
                }
            }
        }
        catch { }

        // UTL_RES_SHADERS_FINAL_WIN: our Resources/Shaders ALWAYS override stripped/old copies!
        Shader[] finalRes = Resources.LoadAll<Shader>("Shaders");
        for (int i = 0; i < finalRes.Length; i++)
        {
            Shader s = finalRes[i];
            if (s != null && s.isSupported && s.name != "Hidden/InternalErrorShader")
            {
                s.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                _nativeApkShaders[s.name] = s;
                _nativeApkShaderSet.Add(s);
            }
        }
    }

    private static Shader GetNativeApkShader(string shaderName)
    {
        if (string.IsNullOrEmpty(shaderName)) return null;
        if (_nativeApkShaders == null) CacheNativeApkShaders();
        if (_nativeApkShaders.TryGetValue(shaderName, out Shader s) && s != null && s.isSupported)
            return s;
        return null;
    }

    private static void EnsureUTLFallbackShaders()
    {
        if (_utlFbOpaque == null)
        {
            _utlFbOpaque = Resources.Load<Shader>("Shaders/UTL_Fallback_Opaque") ?? Shader.Find("UTL/Fallback/Opaque") ?? Shader.Find("Unlit/Texture");
            if (_utlFbOpaque != null) _utlFbOpaque.hideFlags |= HideFlags.DontUnloadUnusedAsset;
        }
        if (_utlFbAlpha == null)
        {
            _utlFbAlpha = Resources.Load<Shader>("Shaders/UTL_Fallback_Alpha") ?? Shader.Find("UTL/Fallback/Alpha") ?? Shader.Find("Sprites/Default");
            if (_utlFbAlpha != null) _utlFbAlpha.hideFlags |= HideFlags.DontUnloadUnusedAsset;
        }
        if (_utlFbAdditive == null)
        {
            _utlFbAdditive = Resources.Load<Shader>("Shaders/UTL_Fallback_Additive") ?? Shader.Find("UTL/Fallback/Additive") ?? _utlFbAlpha;
            if (_utlFbAdditive != null) _utlFbAdditive.hideFlags |= HideFlags.DontUnloadUnusedAsset;
        }
        if (_nativeApkShaderSet != null)
        {
            if (_utlFbOpaque != null) _nativeApkShaderSet.Add(_utlFbOpaque);
            if (_utlFbAlpha != null) _nativeApkShaderSet.Add(_utlFbAlpha);
            if (_utlFbAdditive != null) _nativeApkShaderSet.Add(_utlFbAdditive);
        }
    }

    public static AssetBundle LoadBundleByNameSafe(string bundleName)
    {
        if (string.IsNullOrEmpty(bundleName)) return null;
        string clean = bundleName.ToLowerInvariant();
        string baseName = StripVariantSuffix(clean);
        foreach (AssetBundle loaded in AssetBundle.GetAllLoadedAssetBundles())
        {
            if (loaded != null && StripVariantSuffix(loaded.name).Equals(baseName, StringComparison.OrdinalIgnoreCase))
            {
                return loaded;
            }
        }
        try
        {
            string folder = GetBundlesFolderStatic();
            if (!string.IsNullOrEmpty(folder))
            {
                bool preferSd = PreferSdVariant();
                List<string> candidates = new List<string>(4);
                if (preferSd)
                {
                    AddUniqueCandidate(candidates, Path.Combine(folder, baseName + ".sd"));
                    if (!clean.EndsWith(".hd", StringComparison.OrdinalIgnoreCase))
                    {
                        AddUniqueCandidate(candidates, Path.Combine(folder, clean));
                    }
                    AddUniqueCandidate(candidates, Path.Combine(folder, baseName));
                    AddUniqueCandidate(candidates, Path.Combine(folder, baseName + ".hd"));
                }
                else
                {
                    AddUniqueCandidate(candidates, Path.Combine(folder, clean));
                    AddUniqueCandidate(candidates, Path.Combine(folder, baseName + ".hd"));
                    AddUniqueCandidate(candidates, Path.Combine(folder, baseName));
                    AddUniqueCandidate(candidates, Path.Combine(folder, baseName + ".sd"));
                }

                for (int i = 0; i < candidates.Count; i++)
                {
                    AssetBundle ab = LoadBundleWithAndroidFallback(candidates[i]);
                    if (ab != null)
                    {
                        directLoadedBundles[clean] = ab;
                        directLoadedBundles[baseName] = ab;
                        return ab;
                    }
                }
            }
        }
        catch { }
        return null;
    }

    private static void AssignFallbackWithTextureRescue(Material mat, Shader fallback)
    {
        if (mat == null || fallback == null) return;

        Texture rescuedTex = null;
        Vector2 scale = Vector2.one;
        Vector2 offset = Vector2.zero;
        bool hasScale = false;

        if (mat.HasProperty("_MainTex"))
        {
            rescuedTex = mat.GetTexture("_MainTex");
            if (rescuedTex != null)
            {
                scale = mat.GetTextureScale("_MainTex");
                offset = mat.GetTextureOffset("_MainTex");
                hasScale = true;
            }
        }

        if (rescuedTex == null)
        {
            try
            {
                string[] texProps = mat.GetTexturePropertyNames();
                for (int i = 0; i < texProps.Length; i++)
                {
                    string tp = texProps[i];
                    if (string.IsNullOrEmpty(tp)) continue;
                    string low = tp.ToLowerInvariant();
                    if (low.Contains("bump") || low.Contains("normal") || low.Contains("lut") || low.Contains("noise") || low.Contains("mask")) continue;
                    Texture candidate = mat.GetTexture(tp);
                    if (candidate != null)
                    {
                        rescuedTex = candidate;
                        scale = mat.GetTextureScale(tp);
                        offset = mat.GetTextureOffset(tp);
                        hasScale = true;
                        break;
                    }
                }
                if (rescuedTex == null)
                {
                    for (int i = 0; i < texProps.Length; i++)
                    {
                        Texture candidate = mat.GetTexture(texProps[i]);
                        if (candidate != null)
                        {
                            rescuedTex = candidate;
                            break;
                        }
                    }
                }
            }
            catch { }
        }

        Color rescuedColor = Color.white;
        string[] colorProps = new string[] { "_Color", "_TintColor", "_BaseColor", "_Color0", "_GlowColor", "_Tint" };
        for (int i = 0; i < colorProps.Length; i++)
        {
            if (mat.HasProperty(colorProps[i]))
            {
                Color c = mat.GetColor(colorProps[i]);
                if (c.a > 0.01f && (c.r + c.g + c.b) > 0.01f)
                {
                    rescuedColor = c;
                    break;
                }
            }
        }

        mat.shader = fallback;
        if (rescuedTex != null && mat.HasProperty("_MainTex"))
        {
            mat.SetTexture("_MainTex", rescuedTex);
            if (hasScale)
            {
                mat.SetTextureScale("_MainTex", scale);
                mat.SetTextureOffset("_MainTex", offset);
            }
        }
        if (mat.HasProperty("_Color"))
        {
            mat.SetColor("_Color", rescuedColor);
        }
    }

            public static bool IsNativeApkShader(Shader s)
    {
        if (s == null || !s.isSupported || s.name == "Hidden/InternalErrorShader") return false;
        if (_nativeApkShaderSet == null) CacheNativeApkShaders();
        return _nativeApkShaderSet != null && _nativeApkShaderSet.Contains(s);
    }

    public static void FixProjectorMaterial(Material mat)
    {
        if (mat == null) return;
        if (_nativeApkShaders == null) CacheNativeApkShaders();
        Shader projShader = GetNativeApkShader("Projector/BlendVertexColor")
            ?? Resources.Load<Shader>("Shaders/Projector_BlendVertexColor")
            ?? Shader.Find("Projector/BlendVertexColor");
        if (projShader == null) return;
        projShader.hideFlags |= HideFlags.DontUnloadUnusedAsset;

        bool isNative = (mat.shader != null && _nativeApkShaderSet != null && _nativeApkShaderSet.Contains(mat.shader));
        if (!isNative || mat.shader == null || !mat.shader.isSupported || mat.shader.name == "Hidden/InternalErrorShader")
        {
            Texture tex = null;
            if (mat.HasProperty("_ShadowTex")) tex = mat.GetTexture("_ShadowTex");
            if (tex == null && mat.HasProperty("_MainTex")) tex = mat.GetTexture("_MainTex");
            Color col = Color.white;
            if (mat.HasProperty("_Color")) col = mat.GetColor("_Color");
            else if (mat.HasProperty("_TintColor")) col = mat.GetColor("_TintColor");

            mat.shader = projShader;
            if (tex != null)
            {
                if (mat.HasProperty("_ShadowTex")) mat.SetTexture("_ShadowTex", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        }
    }

    private static readonly Dictionary<string, Texture> _nativeTmpAtlases = new Dictionary<string, Texture>(StringComparer.OrdinalIgnoreCase);
    private static Texture _nativeTmpSpriteSheet;
    private static bool _nativeTmpSpriteSheetLoaded;

    private static Texture ResolveNativeTmpSpriteSheet()
    {
        if (!_nativeTmpSpriteSheetLoaded)
        {
            _nativeTmpSpriteSheetLoaded = true;
            try
            {
                TMPro.TMP_SpriteAsset sa = Resources.Load<TMPro.TMP_SpriteAsset>("sprites/TMProSpriteAtlas");
                if (sa != null)
                {
                    _nativeTmpSpriteSheet = sa.spriteSheet;
                    if (_nativeTmpSpriteSheet == null && sa.material != null && sa.material.HasProperty("_MainTex"))
                    {
                        _nativeTmpSpriteSheet = sa.material.GetTexture("_MainTex");
                    }
                }
            }
            catch { }
        }
        return _nativeTmpSpriteSheet;
    }

    private static Texture ResolveNativeTmpFontAtlas(string matName)
    {
        string key = "hiruko";
        string resPath = "fonts/HirukoBlack";
        if (!string.IsNullOrEmpty(matName))
        {
            if (matName.IndexOf("Chalk", StringComparison.OrdinalIgnoreCase) >= 0) { key = "chalk"; resPath = "fonts/Chalkduster"; }
            else if (matName.IndexOf("FRED", StringComparison.OrdinalIgnoreCase) >= 0) { key = "fred"; resPath = "fonts/FREDFREDBURGER-REGULAR SDF"; }
            else if (matName.IndexOf("George", StringComparison.OrdinalIgnoreCase) >= 0) { key = "george"; resPath = "fonts/George"; }
            else if (matName.IndexOf("Adobe", StringComparison.OrdinalIgnoreCase) >= 0) { key = "adobe"; resPath = "fonts/AdobeGothicStd-Bold SDF"; }
            else if (matName.IndexOf("Liberation", StringComparison.OrdinalIgnoreCase) >= 0) { key = "liberation"; resPath = "fonts & materials/LiberationSans SDF"; }
        }
        if (_nativeTmpAtlases.TryGetValue(key, out Texture cached) && cached != null)
            return cached;

        Texture tex = null;
        try
        {
            TMPro.TMP_FontAsset fa = Resources.Load<TMPro.TMP_FontAsset>(resPath);
            if (fa != null)
            {
                tex = fa.atlasTexture;
                if (tex == null && fa.material != null && fa.material.HasProperty("_MainTex"))
                {
                    tex = fa.material.GetTexture("_MainTex");
                }
            }
        }
        catch { }
        _nativeTmpAtlases[key] = tex;
        return tex;
    }

    public static void FixSingleMaterialShader(Material mat, Shader uiFallback, Shader opaqueFallback)
    {
        if (mat == null) return;
        EnsureUTLFallbackShaders();
        if (_nativeApkShaders == null) CacheNativeApkShaders();

        Shader safeOpaque = _utlFbOpaque ?? opaqueFallback;
        Shader safeAlpha = _utlFbAlpha ?? uiFallback;
        Shader safeAdditive = _utlFbAdditive ?? safeAlpha;

        string currentShaderName = (mat.shader != null) ? mat.shader.name : "";
        bool isNative = (mat.shader != null && _nativeApkShaderSet.Contains(mat.shader));
        bool currentlyBroken = (!isNative || mat.shader == null || !mat.shader.isSupported || currentShaderName == "Hidden/InternalErrorShader");
        string sName = UTLResolveMaterialShaderName(mat);

        // 1. TextMeshPro shaders: always bind to the APK's native Android TMP shader & rescue missing atlas texture
        if (!string.IsNullOrEmpty(sName) && sName.IndexOf("TextMeshPro", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            if (sName.IndexOf("Sprite", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Shader spriteShader = GetNativeApkShader("TextMeshPro/Sprite") ?? Shader.Find("TextMeshPro/Sprite");
                if (spriteShader != null && mat.shader != spriteShader)
                {
                    mat.shader = spriteShader;
                }
                if (mat.HasProperty("_MainTex"))
                {
                    Texture stex = mat.GetTexture("_MainTex");
                    if (stex == null || stex.width <= 4)
                    {
                        Texture nativeSheet = ResolveNativeTmpSpriteSheet();
                        if (nativeSheet != null) mat.SetTexture("_MainTex", nativeSheet);
                    }
                }
                return;
            }

            Shader nativeTmp = GetNativeApkShader(sName)
                ?? GetNativeApkShader("TextMeshPro/Mobile/Distance Field")
                ?? GetNativeApkShader("TextMeshPro/Distance Field");
            if (nativeTmp != null && mat.shader != nativeTmp)
            {
                mat.shader = nativeTmp;
            }
            if (mat.HasProperty("_MainTex"))
            {
                Texture curTex = mat.GetTexture("_MainTex");
                if (curTex == null || curTex.width <= 4)
                {
                    Texture atlas = ResolveNativeTmpFontAtlas(mat.name);
                    if (atlas != null)
                    {
                        mat.SetTexture("_MainTex", atlas);
                    }
                }
            }
            return;
        }

        // 2. ASE/Ch01_ground now handled natively by Resources/Shaders/ASE_Ch01_ground.shader
        // Redirect heavy Particles/Standard * shaders to Legacy Shaders/Particles/* to prevent 46k shader variant builds
        if (string.Equals(sName, "Particles/Standard Unlit", StringComparison.OrdinalIgnoreCase)
            || string.Equals(sName, "Particles/Standard Surface", StringComparison.OrdinalIgnoreCase))
        {
            string mProbe = mat.name ?? "";
            bool wantAdditive = mProbe.IndexOf("Add", StringComparison.OrdinalIgnoreCase) >= 0
                || mProbe.IndexOf("Glow", StringComparison.OrdinalIgnoreCase) >= 0
                || mProbe.IndexOf("Key", StringComparison.OrdinalIgnoreCase) >= 0
                || mProbe.IndexOf("Light", StringComparison.OrdinalIgnoreCase) >= 0;
            Shader pTarget = wantAdditive
                ? (GetNativeApkShader("Legacy Shaders/Particles/Additive") ?? safeAdditive)
                : (GetNativeApkShader("Legacy Shaders/Particles/Alpha Blended") ?? safeAlpha);
            if (pTarget != null && mat.shader != pTarget)
            {
                AssignFallbackWithTextureRescue(mat, pTarget);
            }
            return;
        }

        // 3. ONLY bind to a verified NATIVE APK Android shader (NEVER a DX11 bundle blob!)
        if (!string.IsNullOrEmpty(sName) && sName != "Hidden/InternalErrorShader")
        {
            Shader nativeFound = GetNativeApkShader(sName);
            if (nativeFound != null)
            {
                if (mat.shader != nativeFound) mat.shader = nativeFound;
                return;
            }
        }
        else if (!currentlyBroken)
        {
            return;
        }

        // 4. Guaranteed OpenGL ES / Mali fallback routing (zero DX11 bundle magenta!)
        string probe = (sName ?? "") + " " + (mat.name ?? "");
        bool isAdditive = probe.IndexOf("Additive", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Glow", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Heal", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Beam", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Flare", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Laser", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Flash", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Pulse", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Shine", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("GodRay", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("LightCone", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("LightBeam", StringComparison.OrdinalIgnoreCase) >= 0;

        bool isTransparent = isAdditive
            || mat.renderQueue >= 2500
            || probe.IndexOf("Particle", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Smoke", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Puff", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Cloud", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Dust", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Warp", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Alpha", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Trans", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Fade", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Trail", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Effect", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("VFX", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("AOE", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Portal", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("UI", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("Sprite", StringComparison.OrdinalIgnoreCase) >= 0
            || probe.IndexOf("tk2d", StringComparison.OrdinalIgnoreCase) >= 0;

        if (isAdditive && safeAdditive != null)
            AssignFallbackWithTextureRescue(mat, safeAdditive);
        else if (isTransparent && safeAlpha != null)
            AssignFallbackWithTextureRescue(mat, safeAlpha);
        else if (safeOpaque != null)
            AssignFallbackWithTextureRescue(mat, safeOpaque);
    }

    private static void RebindShadersInBundleStatic(AssetBundle bundle)
    {
        OnBundleLoadedSweep?.Invoke();
        if (bundle == null || bundle.isStreamedSceneAssetBundle) return;
        string bName = bundle.name ?? "";
        if (bName.StartsWith("music_", StringComparison.OrdinalIgnoreCase)
            || bName.StartsWith("vo_", StringComparison.OrdinalIgnoreCase)
            || bName.StartsWith("sfx_", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        try
        {
            Shader uiFallback = Shader.Find("UI/Default") ?? Shader.Find("Sprites/Default");
            Shader opaqueFallback = Shader.Find("Mobile/Unlit (Supports Lightmap)") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");
            Material[] mats = bundle.LoadAllAssets<Material>();
            if (mats != null && mats.Length > 0)
            {
                for (int i = 0; i < mats.Length; i++)
                {
                    FixSingleMaterialShader(mats[i], uiFallback, opaqueFallback);
                }
            }
            TMPro.TMP_FontAsset[] fonts = bundle.LoadAllAssets<TMPro.TMP_FontAsset>();
            if (fonts != null && fonts.Length > 0)
            {
                for (int i = 0; i < fonts.Length; i++)
                {
                    if (fonts[i] != null && fonts[i].material != null)
                    {
                        FixSingleMaterialShader(fonts[i].material, uiFallback, opaqueFallback);
                    }
                }
            }
            TMPro.TMP_SpriteAsset[] spriteAssets = bundle.LoadAllAssets<TMPro.TMP_SpriteAsset>();
            if (spriteAssets != null && spriteAssets.Length > 0)
            {
                for (int i = 0; i < spriteAssets.Length; i++)
                {
                    if (spriteAssets[i] != null && spriteAssets[i].material != null)
                    {
                        FixSingleMaterialShader(spriteAssets[i].material, uiFallback, opaqueFallback);
                    }
                }
            }
        }
        catch { }
    }

    public static void ResetDirectManifestForBYOG()
    {
        directInitialized = false;
        directManifest = null;
        InitDirectManifestStatic();
    }

    private static void InitDirectManifestStatic()
    {
        if (directInitialized) return;
        try
        {
            string folder = GetBundlesFolderStatic();
            AssetBundle mb = null;

            foreach (AssetBundle loaded in AssetBundle.GetAllLoadedAssetBundles())
            {
                if (loaded == null || loaded.isStreamedSceneAssetBundle) continue;
                string bn = loaded.name ?? "";
                if (bn.Equals("utl_bundles", StringComparison.OrdinalIgnoreCase)
                    || bn.Equals("StandaloneWindows", StringComparison.OrdinalIgnoreCase)
                    || bn.Equals("WindowsEditor", StringComparison.OrdinalIgnoreCase)
                    || loaded.Contains("AssetBundleManifest"))
                {
                    mb = loaded;
                    break;
                }
            }

            if (mb == null)
            {
                string manifestBundlePath = Path.Combine(folder, "utl_bundles");
                mb = LoadBundleWithAndroidFallback(manifestBundlePath);
            }
            if (mb == null)
            {
                string manifestBundlePath = Path.Combine(folder, "StandaloneWindows");
                mb = LoadBundleWithAndroidFallback(manifestBundlePath);
            }
            if (mb == null)
            {
                string manifestBundlePath = Path.Combine(folder, "WindowsEditor");
                mb = LoadBundleWithAndroidFallback(manifestBundlePath);
            }
            if (mb != null)
            {
                directManifest = mb.LoadAsset<AssetBundleManifest>("AssetBundleManifest");
            }
            directInitialized = true;
            Debug.Log("[UTL Port] Direct AssetBundle Loader inicializado! Folder=" + folder + " Manifest=" + (directManifest != null));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[UTL Port] Aviso ao iniciar Direct Manifest: " + e.Message);
            directInitialized = true;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            UnityEngine.Object.Destroy(base.gameObject);
            return;
        }
        instance = this;
        UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
        UTLAndroidPerformanceOptimizer.RefreshProfile();
        CacheNativeApkShaders();
        RegisterEarlyAtlasHook();
        InitDirectManifestStatic();
    }

    private IEnumerator Start()
    {
        bundleManager = new AssetBundleManager();
        InitializeSourceURI();
        InitDirectManifestStatic();
        yield break;
    }

    private void OnEnable()
    {
        RegisterEarlyAtlasHook();
        DebugGUIManager.AddDebugGUI(this);
    }

    private void OnDisable()
    {
        DebugGUIManager.RemoveDebugGUI(this);
    }

    private void OnApplicationQuit()
    {
        DidApplicationQuit = true;
    }

    public void Init()
    {
        InitDirectManifestStatic();
    }

    public void SetActiveVariants(string[] activeVariants)
    {
        if (bundleManager != null)
        {
            AssetBundleManager.ActiveVariants = activeVariants;
        }
    }

    public bool IsActiveVariant(string variantName)
    {
        if (AssetBundleManager.ActiveVariants == null) return true;
        for (int i = 0; i < AssetBundleManager.ActiveVariants.Length; i++)
        {
            if (AssetBundleManager.ActiveVariants[i] == variantName)
            {
                return true;
            }
        }
        return false;
    }

    public bool IsVersionCached(string bundleName)
    {
        return true;
    }

    private async Task InitDirectManifestAsync()
    {
        InitDirectManifestStatic();
        await Task.CompletedTask;
    }

    private async Task<AssetBundle> LoadBundleDirectAsync(string bundleName)
    {
        AssetBundle syncAb = LoadBundleDirectSyncStatic(bundleName);
        if (syncAb != null) return syncAb;
        return await Task.FromResult<AssetBundle>(null);
    }

    public async Task<AssetBundle> GetBundle(string bundleName)
    {
        await InitDirectManifestAsync();
        if (string.IsNullOrWhiteSpace(bundleName))
        {
            return null;
        }
        AssetBundle direct = await LoadBundleDirectAsync(bundleName);
        if (direct != null)
        {
            return direct;
        }
        if (bundleManager != null && bundleManager.Initialized)
        {
            return await bundleManager.GetBundle(bundleName);
        }
        return null;
    }

    public async Task<T> GetDataAsync<T>(string assetName) where T : ScriptableObject
    {
        return await GetDataAsync<T>("data", assetName);
    }

    public async Task<T> GetDataAsync<T>(BundleAsset bundleAsset) where T : ScriptableObject
    {
        return await GetDataAsync<T>(bundleAsset.BundleName, bundleAsset.AssetName);
    }

    public async Task<T> GetDataAsync<T>(string bundleName, string assetName) where T : ScriptableObject
    {
        if (string.IsNullOrEmpty(bundleName) || string.IsNullOrEmpty(assetName))
        {
            return null;
        }
        AssetBundle bundle = await GetBundle(bundleName);
        if (bundle != null)
        {
            return bundle.LoadAsset<T>(assetName);
        }
        return null;
    }

    public async Task<GameObject> GetPrefabInstantiatedAsync(BundleAsset bundleAsset, float delay = 0f)
    {
        return await GetPrefabInstantiatedAsync(bundleAsset.BundleName, bundleAsset.AssetName, delay);
    }

    public async Task<GameObject> GetPrefabInstantiatedAsync(string bundleName, string prefabName, float delay = 0f)
    {
        InitDirectManifestStatic();
        if (string.IsNullOrWhiteSpace(bundleName) || string.IsNullOrWhiteSpace(prefabName))
        {
            return null;
        }
        if (delay > 0f)
        {
            await new WaitForSecondsIndependent(delay);
        }
        GameObject prefabInstance = null;
        AssetBundle bundle = await GetBundle(bundleName);
        if (bundle != null)
        {
            GameObject gameObject = bundle.LoadAsset<GameObject>(prefabName);
            if (gameObject != null)
            {
                prefabInstance = UnityEngine.Object.Instantiate(gameObject);
                RebindPrefabShaders(prefabInstance);
                prefabInstance.name = gameObject.name;
            }
            else
            {
                Debug.LogErrorFormat("Prefab \"{0}\" could not be loaded from bundle \"{1}\".", prefabName, bundleName);
            }
        }
        return prefabInstance;
    }

    public async Task<T> GetAssetFromBundleAsync<T>(BundleAsset bundleAsset) where T : UnityEngine.Object
    {
        return await GetAssetFromBundleAsync<T>(bundleAsset.BundleName, bundleAsset.AssetName);
    }

    public async Task<T> GetAssetFromBundleAsync<T>(string bundleName, string assetName) where T : UnityEngine.Object
    {
        InitDirectManifestStatic();
        if (string.IsNullOrWhiteSpace(bundleName) || string.IsNullOrWhiteSpace(assetName))
        {
            return null;
        }
        AssetBundle bundle = await GetBundle(bundleName);
        if (bundle != null)
        {
            return bundle.LoadAsset<T>(assetName);
        }
        return null;
    }

    public async void LoadSpriteAtlas(string bundleName, string assetName)
    {
        await GetSpriteAtlasAsync(bundleName, assetName);
    }

    private static SpriteAtlas ResolveSpriteAtlasFromBundleStatic(AssetBundle bundle, string baseAtlasName)
    {
        if (bundle == null || string.IsNullOrEmpty(baseAtlasName)) return null;

        string[] candidates = PreferSdVariant()
            ? new string[]
            {
                baseAtlasName + "_SD",
                baseAtlasName + "_HD",
                baseAtlasName
            }
            : new string[]
            {
                baseAtlasName + "_HD",
                baseAtlasName,
                baseAtlasName + "_SD"
            };

        for (int i = 0; i < candidates.Length; i++)
        {
            SpriteAtlas sa = bundle.LoadAsset<SpriteAtlas>(candidates[i]);
            if (sa != null) return sa;
        }

        SpriteAtlas[] allAtlases = bundle.LoadAllAssets<SpriteAtlas>();
        if (allAtlases != null && allAtlases.Length > 0)
        {
            for (int i = 0; i < allAtlases.Length; i++)
            {
                if (allAtlases[i] != null && allAtlases[i].name.IndexOf(baseAtlasName, StringComparison.OrdinalIgnoreCase) >= 0)
                    return allAtlases[i];
            }
            return allAtlases[0];
        }
        return null;
    }

    public async Task<SpriteAtlas> GetSpriteAtlasAsync(string bundleName, string assetName)
    {
        InitDirectManifestStatic();
        if (string.IsNullOrWhiteSpace(bundleName) || string.IsNullOrWhiteSpace(assetName))
        {
            return null;
        }
        if (cachedSpriteAtlases.TryGetValue(assetName, out SpriteAtlas cached) && cached != null)
        {
            return cached;
        }
        AssetBundle bundle = await GetBundle(bundleName);
        SpriteAtlas spriteAtlas = ResolveSpriteAtlasFromBundleStatic(bundle, assetName);
        if (spriteAtlas != null)
        {
            cachedSpriteAtlases[assetName] = spriteAtlas;
        }
        return spriteAtlas;
    }

    public async void CacheSpriteAtlas(string bundleName, string atlasName)
    {
        await CacheSpriteAtlasAsync(bundleName, atlasName);
    }

    public async Task CacheSpriteAtlasAsync(string bundleName, string atlasName)
    {
        await GetSpriteAtlasAsync(bundleName, atlasName);
    }

    public void ClearCachedSpriteAtlas(string atlasName)
    {
        cachedSpriteAtlases.Remove(atlasName);
    }

    public void ClearCachedSpriteAtlases()
    {
        cachedSpriteAtlases.Clear();
    }

    public async Task<Sprite> GetSpriteAsync(BundleAsset bundleAsset, string atlasName)
    {
        return await GetSpriteAsync(bundleAsset.BundleName, bundleAsset.AssetName, atlasName);
    }

    public async Task<Sprite> GetSpriteAsync(string bundleName, string assetName, string atlasName)
    {
        // UTL_INSTANT_LOCAL_SPRITE_FIRST: retorna sprite limpo de UTL_Sprites/ em 0ms
        if (!string.IsNullOrEmpty(assetName))
        {
            Sprite instantLocal = UTLPortSpriteLookup(assetName);
            if (instantLocal != null && instantLocal.texture != null && instantLocal.texture.width > 4)
                return instantLocal;
        }

        InitDirectManifestStatic();
        if (string.IsNullOrWhiteSpace(bundleName) || string.IsNullOrWhiteSpace(assetName))
        {
            return null;
        }
        SpriteAtlas spriteAtlas = await GetSpriteAtlasAsync(bundleName, atlasName);
        if (spriteAtlas != null)
        {
            Sprite s = spriteAtlas.GetSprite(assetName);
            if (s != null) return s;
        }
        AssetBundle bundle = await GetBundle(bundleName);
        if (bundle != null)
        {
            Sprite directSprite = bundle.LoadAsset<Sprite>(assetName);
            if (directSprite != null) return directSprite;
        }
        return null;
    }

    public async void LoadSpriteForSpriteRenderer(BundleAsset bundleAsset, string atlasName, SpriteRenderer spriteRenderer)
    {
        await LoadSpriteForSpriteRendererAsync(bundleAsset.BundleName, bundleAsset.AssetName, atlasName, spriteRenderer);
    }

    public async void LoadSpriteForSpriteRenderer(string bundleName, string assetName, string atlasName, SpriteRenderer spriteRenderer)
    {
        await LoadSpriteForSpriteRendererAsync(bundleName, assetName, atlasName, spriteRenderer);
    }

    public async Task LoadSpriteForSpriteRendererAsync(string bundleName, string assetName, string atlasName, SpriteRenderer spriteRenderer)
    {
        if (!string.IsNullOrWhiteSpace(bundleName) && !string.IsNullOrWhiteSpace(assetName) && spriteRenderer != null)
        {
            Sprite sp = await GetSpriteAsync(bundleName, assetName, atlasName);
            if (sp != null)
            {
                spriteRenderer.sprite = sp;
                spriteRenderer.enabled = true;
            }
        }
    }

    public async void LoadSpriteForImage(BundleAsset bundleAsset, string atlasName, Image image, bool useOverrideSprite = false)
    {
        await LoadSpriteForImageAysnc(bundleAsset.BundleName, bundleAsset.AssetName, atlasName, image, useOverrideSprite);
    }

    public async void LoadSpriteForImage(string bundleName, string assetName, string atlasName, Image image, bool useOverrideSprite = false)
    {
        await LoadSpriteForImageAysnc(bundleName, assetName, atlasName, image, useOverrideSprite);
    }

    public async Task LoadSpriteForImageAysnc(BundleAsset bundleAsset, string atlasName, Image image, bool useOverrideSprite = false)
    {
        await LoadSpriteForImageAysnc(bundleAsset.BundleName, bundleAsset.AssetName, atlasName, image, useOverrideSprite);
    }

    public async Task LoadSpriteForImageAysnc(string bundleName, string assetName, string atlasName, Image image, bool useOverrideSprite = false)
    {
        if (string.IsNullOrWhiteSpace(bundleName) || string.IsNullOrWhiteSpace(assetName) || image == null)
        {
            return;
        }
        Sprite sp = await GetSpriteAsync(bundleName, assetName, atlasName);
        if (sp != null)
        {
            if (useOverrideSprite) image.overrideSprite = sp;
            else image.sprite = sp;
            image.enabled = true;
        }
    }

    public async void LoadSpriteForImages(BundleAsset bundleAsset, string atlasName, bool useOverrideSprite, params Image[] images)
    {
        await LoadSpriteForImagesAsync(bundleAsset.BundleName, bundleAsset.AssetName, atlasName, useOverrideSprite, images);
    }

    public async void LoadSpriteForImages(string bundleName, string assetName, string atlasName, bool useOverrideSprite, params Image[] images)
    {
        await LoadSpriteForImagesAsync(bundleName, assetName, atlasName, useOverrideSprite, images);
    }

    public async Task LoadSpriteForImagesAsync(string bundleName, string assetName, string atlasName, bool useOverrideSprite, params Image[] images)
    {
        if (string.IsNullOrWhiteSpace(bundleName) || string.IsNullOrWhiteSpace(assetName))
        {
            return;
        }
        Sprite sp = await GetSpriteAsync(bundleName, assetName, atlasName);
        if (sp != null)
        {
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] != null)
                {
                    if (useOverrideSprite) images[i].overrideSprite = sp;
                    else images[i].sprite = sp;
                    images[i].enabled = true;
                }
            }
        }
    }

    public async void LoadTextureForRawImage(BundleAsset bundleAsset, RawImage rawImage)
    {
        await LoadTextureForRawImageAsync(bundleAsset.BundleName, bundleAsset.AssetName, rawImage);
    }

    public async Task LoadTextureForRawImageAsync(BundleAsset bundleAsset, RawImage rawImage)
    {
        await LoadTextureForRawImageAsync(bundleAsset.BundleName, bundleAsset.AssetName, rawImage);
    }

    public async Task LoadTextureForRawImageAsync(string bundleName, string assetName, RawImage rawImage)
    {
        if (!string.IsNullOrWhiteSpace(bundleName) && !string.IsNullOrWhiteSpace(assetName) && rawImage != null)
        {
            Texture2D texture2D = await GetAssetFromBundleAsync<Texture2D>(bundleName, assetName);
            if (texture2D != null)
            {
                rawImage.texture = texture2D;
                rawImage.enabled = true;
            }
        }
    }

    public async void LoadTextureForRawImages(BundleAsset bundleAsset, params RawImage[] rawImages)
    {
        await LoadTextureForRawImagesAsync(bundleAsset.BundleName, bundleAsset.AssetName, rawImages);
    }

    public async Task LoadTextureForRawImagesAsync(string bundleName, string assetName, params RawImage[] rawImages)
    {
        if (string.IsNullOrWhiteSpace(bundleName) || string.IsNullOrWhiteSpace(assetName))
        {
            return;
        }
        Texture2D texture2D = await GetAssetFromBundleAsync<Texture2D>(bundleName, assetName);
        if (texture2D != null)
        {
            for (int i = 0; i < rawImages.Length; i++)
            {
                if (rawImages[i] != null)
                {
                    rawImages[i].texture = texture2D;
                    rawImages[i].enabled = true;
                }
            }
        }
    }

    public async void LoadLevel(string bundleName, string levelName, LoadSceneMode loadSceneMode)
    {
        await LoadLevelAsync(bundleName, levelName, loadSceneMode);
    }

    public async Task<AsyncOperation> LoadLevelAsync(string bundleName, string levelName, LoadSceneMode loadSceneMode)
    {
        if (UTLAndroidPerformanceOptimizer.IsVeryLowRam && loadSceneMode == LoadSceneMode.Single)
        {
            TrimMemoryForLowRam((bundleName ?? "") + " " + (levelName ?? ""));
        }
        AssetBundle sceneAb = await GetBundle(bundleName);
        if (sceneAb == null)
        {
            string folder = GetBundlesFolderStatic();
            string candidate = string.IsNullOrEmpty(bundleName) ? "" : Path.Combine(folder, bundleName.ToLower());
            bool exists = !string.IsNullOrEmpty(candidate) && File.Exists(candidate);
            Debug.LogError("[UTL_LOAD_ERR] GetBundle retornou NULL para bundle=" + bundleName + " level=" + levelName + " folder=" + folder + " exists=" + exists);
        }
        else if (sceneAb.isStreamedSceneAssetBundle)
        {
            string[] paths = sceneAb.GetAllScenePaths();
            if (paths != null && paths.Length > 0)
            {
                // 1. Exact scene filename match first (prevents "Stage_1-1" from matching "Stage_1-10")
                for (int i = 0; i < paths.Length; i++)
                {
                    if (Path.GetFileNameWithoutExtension(paths[i]).Equals(levelName, StringComparison.OrdinalIgnoreCase))
                    {
                        AsyncOperation opExact = SceneManager.LoadSceneAsync(paths[i], loadSceneMode);
                        if (opExact != null) return opExact;
                    }
                }
                // 2. Fallback to substring match if exact filename wasn't found
                for (int i = 0; i < paths.Length; i++)
                {
                    if (paths[i].IndexOf(levelName, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        AsyncOperation opPath = SceneManager.LoadSceneAsync(paths[i], loadSceneMode);
                        if (opPath != null) return opPath;
                    }
                }
                AsyncOperation opFirst = SceneManager.LoadSceneAsync(paths[0], loadSceneMode);
                if (opFirst != null) return opFirst;
            }
            else
            {
                Debug.LogError("[UTL_LOAD_ERR] SceneAssetBundle sem paths para bundle=" + bundleName + " level=" + levelName);
            }
        }
        else
        {
            Debug.LogError("[UTL_LOAD_ERR] Bundle nao e streamedSceneAssetBundle: bundle=" + bundleName + " level=" + levelName);
        }

        AsyncOperation op = SceneManager.LoadSceneAsync(levelName, loadSceneMode);
        if (op == null)
        {
            int pathCount = (sceneAb != null && sceneAb.isStreamedSceneAssetBundle && sceneAb.GetAllScenePaths() != null)
                ? sceneAb.GetAllScenePaths().Length
                : 0;
            Debug.LogError("[UTL_LOAD_ERR] LoadSceneAsync retornou NULL para bundle=" + bundleName + " level=" + levelName + " sceneAb=" + (sceneAb != null) + " isStreamed=" + (sceneAb != null && sceneAb.isStreamedSceneAssetBundle) + " paths=" + pathCount);
        }
        return op;
    }

    public async Task<AsyncOperation> UnloadLevelAsync(string levelName)
    {
        AsyncOperation op = SceneManager.UnloadSceneAsync(levelName);
        if (op != null && UTLAndroidPerformanceOptimizer.IsVeryLowRam)
        {
            op.completed += delegate
            {
                TrimMemoryForLowRam(SceneManager.GetActiveScene().name);
            };
        }
        else if (SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize <= 2500)
        {
            Resources.UnloadUnusedAssets();
        }
        return op;
    }

    private static bool IsProtectedCoreBundle(string bundleName)
    {
        if (string.IsNullOrEmpty(bundleName)) return true;
        string n = bundleName.ToLowerInvariant();
        if (n.StartsWith("gui_") || n.StartsWith("char_common") || n.StartsWith("enemy_common")) return true;
        return n == "data" || n == "gui" || n == "stage_common" || n == "prefabs" || n == "main"
            || n == "characters" || n == "fonts" || n == "shaders" || n == "audio"
            || n == "music_common" || n == "sfx_common" || n == "tutorial" || n == "conversations"
            || n == "utl_bundles" || n == "manifest";
    }

    private static bool IsBundleNeededForScene(string bundleName, string sceneName)
    {
        if (string.IsNullOrEmpty(bundleName) || IsProtectedCoreBundle(bundleName)) return true;
        string b = bundleName.ToLowerInvariant();
        string s = (sceneName ?? "").ToLowerInvariant();

        if (b == "gui_titlescreen" && s.Contains("title")) return true;
        if (b.StartsWith("gui_stageselect") && s.Contains("stage")) return true;
        if ((b == "rosesroom" || b == "gui_rosesroom") && s.Contains("rose")) return true;
        if (!string.IsNullOrEmpty(s) && s.Contains(b)) return true;
        return false;
    }

    private static float _lastLowRamTrimTime = -10f;

    public static void TrimMemoryForLowRam(string activeSceneName)
    {
        if (!UTLAndroidPerformanceOptimizer.IsVeryLowRam) return;
        float now = Time.unscaledTime;
        if (now - _lastLowRamTrimTime < 6.0f) return;
        _lastLowRamTrimTime = now;

        _utlPortSpriteCache.Clear();

        List<string> keysToRemove = null;
        HashSet<AssetBundle> bundlesToUnload = null;
        foreach (KeyValuePair<string, AssetBundle> kv in directLoadedBundles)
        {
            AssetBundle ab = kv.Value;
            if (ab == null) continue;
            string b = (kv.Key ?? "").ToLowerInvariant();
            bool isLeafUnloadable = ab.isStreamedSceneAssetBundle
                || (b.StartsWith("enemy_") && !b.StartsWith("enemy_common"))
                || b.StartsWith("boss_")
                || b.StartsWith("chapter")
                || b == "pol"
                || b == "blackhole";
            if (!isLeafUnloadable) continue;
            if (IsBundleNeededForScene(kv.Key, activeSceneName)) continue;

            if (bundlesToUnload == null) bundlesToUnload = new HashSet<AssetBundle>();
            bundlesToUnload.Add(ab);
            if (keysToRemove == null) keysToRemove = new List<string>();
            keysToRemove.Add(kv.Key);
        }

        if (bundlesToUnload != null)
        {
            // Also remove any alias keys (e.g. .hd/.sd or stripped baseName) pointing to the unloaded AssetBundles
            foreach (KeyValuePair<string, AssetBundle> kv in directLoadedBundles)
            {
                if (kv.Value != null && bundlesToUnload.Contains(kv.Value) && !keysToRemove.Contains(kv.Key))
                {
                    keysToRemove.Add(kv.Key);
                }
            }

            for (int i = 0; i < keysToRemove.Count; i++)
            {
                directLoadedBundles.Remove(keysToRemove[i]);
            }

            foreach (AssetBundle ab in bundlesToUnload)
            {
                if (ab != null)
                {
                    try { ab.Unload(false); } catch { }
                }
            }
        }

        Resources.UnloadUnusedAssets();
    }

    public void UnloadBundle(AssetBundle bundle)
    {
        UnloadBundle(bundle, false);
    }

    public void UnloadBundle(AssetBundle bundle, bool unloadAllLoadedObjects)
    {
        if (bundle == null) return;
        string bName = bundle.name;
        if (IsProtectedCoreBundle(bName)) return;
        // Only unload non-core stage bundles on low-RAM devices, and NEVER with unloadAllLoadedObjects=true
        if (SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize <= 2500)
        {
            if (!string.IsNullOrEmpty(bName)) directLoadedBundles.Remove(bName.ToLower());
            bundle.Unload(false);
        }
    }

    public void UnloadBundle(string bundleName, bool unloadAllLoadedObjects, bool force)
    {
        if (string.IsNullOrEmpty(bundleName)) return;
        string clean = bundleName.ToLower();
        if (IsProtectedCoreBundle(clean)) return;
        if (SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize <= 2500)
        {
            if (directLoadedBundles.TryGetValue(clean, out AssetBundle ab))
            {
                directLoadedBundles.Remove(clean);
                if (ab != null) ab.Unload(false);
            }
        }
    }

    public string[] GetAllAssetBundles()
    {
        if (Manifest != null)
        {
            return Manifest.GetAllAssetBundles();
        }
        return new string[0];
    }

    private void InitializeSourceURI()
    {
        if (bundleManager != null)
        {
            bundleManager.SetBaseUri("file:///" + GetBundlesFolderStatic() + "/");
        }
    }

    public async void PlayAudioEvent(BundleAsset bundleAsset, float delay = 0f)
    {
        await PlayAudioEventAsync(bundleAsset.BundleName, bundleAsset.AssetName, delay);
    }

    public async void PlayAudioEvent(string bundleName, string assetName, float delay = 0f)
    {
        await PlayAudioEventAsync(bundleName, assetName, delay);
    }

    public async void PlayAudioEvent(BundleAsset bundleAsset, Vector3 position, float delay = 0f)
    {
        await PlayAudioEventAsync(bundleAsset.BundleName, bundleAsset.AssetName, position, delay);
    }

    public async void PlayAudioEvent(string bundleName, string assetName, Vector3 position, float delay = 0f)
    {
        await PlayAudioEventAsync(bundleName, assetName, position, delay);
    }

    public async Task PlayAudioEventAsync(string bundleName, string assetName, float delay = 0f)
    {
        if (string.IsNullOrEmpty(bundleName) || string.IsNullOrEmpty(assetName)) return;
        AssetBundle bundle = await GetBundle(bundleName);
        if (bundle != null)
        {
            AudioEvent audioEvent = bundle.LoadAsset<AudioEvent>(assetName);
            if (audioEvent != null)
            {
                audioEvent.Play(delay);
            }
        }
    }

    public async Task PlayAudioEventAsync(string bundleName, string assetName, Vector3 position, float delay = 0f)
    {
        if (string.IsNullOrEmpty(bundleName) || string.IsNullOrEmpty(assetName)) return;
        AssetBundle bundle = await GetBundle(bundleName);
        if (bundle != null)
        {
            AudioEvent audioEvent = bundle.LoadAsset<AudioEvent>(assetName);
            if (audioEvent != null)
            {
                audioEvent.Play(position, delay);
            }
        }
    }

    public async void PreloadBundles(string[] bundleNames)
    {
        await PreloadBundlesAsync(bundleNames);
    }

    public async Task PreloadBundlesAsync(string[] bundleNames)
    {
        if (IsPreloading || bundleNames == null) return;
        IsPreloading = true;
        PreloadProgress = 0f;
        for (int i = 0; i < bundleNames.Length; i++)
        {
            LoadBundleDirectSyncStatic(bundleNames[i]);
            PreloadProgress = Mathf.Clamp01((float)(i + 1) / (float)bundleNames.Length);
        }
        IsPreloading = false;
        await Task.CompletedTask;
    }

    public async void DownloadMissingBundles()
    {
        await DownloadMissingBundlesAsync();
    }

    public async Task DownloadMissingBundlesAsync()
    {
        await Task.CompletedTask;
    }

    public void DrawDebugGUI(Rect screenRect) { }

    private static Dictionary<string, string> _utlPortNameMap;
    private static Dictionary<string, Sprite> _utlPortSpriteCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

    public static Sprite UTLPortSpriteLookup(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;
        if (spriteName.EndsWith("(Clone)")) spriteName = spriteName.Substring(0, spriteName.Length - 7);

        if (_utlPortSpriteCache.TryGetValue(spriteName, out Sprite cached)) return cached;

        if (_utlPortNameMap == null)
        {
            _utlPortNameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            TextAsset idx = Resources.Load<TextAsset>("utl_sprite_index");
            if (idx != null)
            {
                string[] lines = idx.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    string n = lines[i].Trim();
                    if (!string.IsNullOrEmpty(n) && !_utlPortNameMap.ContainsKey(n))
                        _utlPortNameMap[n] = n;
                }
            }
        }

        if (!_utlPortNameMap.TryGetValue(spriteName, out string exactName))
            exactName = spriteName;

        Sprite loaded = Resources.Load<Sprite>("UTL_Sprites/" + exactName);
        if (loaded != null) _utlPortSpriteCache[spriteName] = loaded;
        return loaded;
    }
}
