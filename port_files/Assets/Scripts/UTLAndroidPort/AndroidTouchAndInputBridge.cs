using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UTLAndroidPort
{
    public class AndroidTouchAndInputBridge : MonoBehaviour
    {
        private static readonly Dictionary<string, Sprite> restoredSpritesCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> missingSpriteNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<int> patchedMaterialInstanceIds = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoCreateBridge()
        {
            Application.runInBackground = true;
            Time.timeScale = 1f;
            GameObject go = new GameObject("UTL_AndroidInputBridge");
            DontDestroyOnLoad(go);
            go.AddComponent<AndroidTouchAndInputBridge>();
        }

        private static bool IsBrokenSprite(Sprite s)
        {
            return s != null && (s.texture == null || s.texture.width <= 4);
        }

        public static Sprite LoadRestoredSprite(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return null;
            if (spriteName.EndsWith("(Clone)")) spriteName = spriteName.Substring(0, spriteName.Length - 7);
            string cleanName = spriteName.Replace("(Clone)", "").Trim();
            if (string.IsNullOrEmpty(cleanName)) return null;
            if (restoredSpritesCache.TryGetValue(cleanName, out Sprite cached) && cached != null)
            {
                return cached;
            }
            if (missingSpriteNames.Contains(cleanName))
            {
                return null;
            }
            Sprite loaded = Resources.Load<Sprite>("UTL_Sprites/" + cleanName);
            if (loaded == null)
            {
                loaded = UTLAssetManager.TryFindLoadedAtlasSprite(cleanName);
            }
            if (loaded != null && loaded.texture != null && loaded.texture.width > 4)
            {
                restoredSpritesCache[cleanName] = loaded;
                return loaded;
            }
            missingSpriteNames.Add(cleanName);
            return null;
        }

        private void Awake()
        {
            Application.runInBackground = true;
            Time.timeScale = 1f;
            Input.simulateMouseWithTouches = true;
            Input.multiTouchEnabled = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        public static void ClearLowRamCaches()
        {
            restoredSpritesCache.Clear();
            missingSpriteNames.Clear();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureStandardEventSystem();
            FixSceneVisualsAndSprites();
            _utlNextLaneScanTime = 0f;
            _spriteBurstUntil = Time.unscaledTime + 1.6f;
            _nextSpriteFixTime = 0f;
        }

        private float timer = 0f;
        private static float _utlTapBurstUntil = 0f;
        private static float _utlNextLightMatSweep = 0f;

        private void Update()
        {
            if (PauseManager.instance != null && !PauseManager.instance.isPaused && Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }
            if (EventSystem.current == null)
            {
                EnsureStandardEventSystem();
            }

            float now = Time.unscaledTime;
            bool lowEnd = UTLAndroidPerformanceOptimizer.IsLowEnd;

            // Burst instantaneo ao tocar/clicar (Mapa da Galaxia, Save, Fabricar, Quarto da Rose, Popups)
            if (Input.GetMouseButtonUp(0))
            {
                _utlTapBurstUntil = now + 0.75f;
                _nextSpriteFixTime = 0f;
                FixSpritesInScene(true);
            }

            // Apenas sprites ativos no tick periodico (sem varredura pesada com includeInactive=true)
            if (now >= _nextSpriteFixTime)
            {
                bool inBurst = (now <= _utlTapBurstUntil || now < _spriteBurstUntil);
                float interval = inBurst ? (lowEnd ? 0.35f : 0.18f) : (lowEnd ? 2.0f : 0.75f);
                _nextSpriteFixTime = now + interval;
                FixActiveSpritesFast();
            }
            if (now >= _utlNextLightMatSweep)
            {
                bool hasBurst = _utlSceneBurstRemaining > 0;
                if (hasBurst)
                {
                    _utlSceneBurstRemaining--;
                    _utlNextLightMatSweep = now + 0.35f;
                }
                else
                {
                    _utlNextLightMatSweep = now + (lowEnd ? 15.0f : 2.5f);
                }
                SweepBrokenMaterialsInScene(hasBurst);
            }
        }

        public static void EnsureStandardEventSystem()
        {
            EventSystem es = EventSystem.current ?? FindObjectOfType<EventSystem>();
            if (es == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
                return;
            }

            int dragPx = Screen.dpi > 0f ? Mathf.Max(60, Mathf.RoundToInt(Screen.dpi * 0.18f)) : 60;
            if (es.pixelDragThreshold < dragPx) es.pixelDragThreshold = dragPx;
            BaseInputModule[] modules = es.GetComponents<BaseInputModule>();
            bool hasStandalone = false;
            for (int i = 0; i < modules.Length; i++)
            {
                if (modules[i] is StandaloneInputModule sim)
                {
                    sim.enabled = true;
                    hasStandalone = true;
                }
                else if (modules[i] != null && modules[i].GetType().Name.Contains("Rewired"))
                {
                    modules[i].enabled = false;
                }
            }
            if (!hasStandalone)
            {
                es.gameObject.AddComponent<StandaloneInputModule>();
            }
        }

        public static void FixActiveSpritesFast()
        {
            FixSpritesInScene(false);
        }

        private static void FixSpritesInScene(bool includeInactive)
        {
            Image[] images = FindObjectsOfType<Image>(includeInactive);
            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                if (img == null) continue;

                if (IsBrokenSprite(img.sprite))
                {
                    Sprite realSp = LoadRestoredSprite(img.sprite.name);
                    if (realSp != null)
                    {
                        img.sprite = realSp;
                        img.SetAllDirty();
                    }
                }
                if (IsBrokenSprite(img.overrideSprite))
                {
                    Sprite realOvr = LoadRestoredSprite(img.overrideSprite.name);
                    if (realOvr != null)
                    {
                        img.overrideSprite = realOvr;
                        img.SetAllDirty();
                    }
                }
            }

            SpriteRenderer[] srs = FindObjectsOfType<SpriteRenderer>(includeInactive);
            for (int i = 0; i < srs.Length; i++)
            {
                SpriteRenderer sr = srs[i];
                if (sr == null) continue;
                if (IsBrokenSprite(sr.sprite))
                {
                    Sprite realSp = LoadRestoredSprite(sr.sprite.name);
                    if (realSp != null)
                    {
                        sr.sprite = realSp;
                    }
                }
                if ((sr.sprite == null || sr.sprite.texture == null) && sr.drawMode != SpriteDrawMode.Simple)
                {
                    sr.drawMode = SpriteDrawMode.Simple;
                }
            }
        }

        private static void FixLaneTargetSprites()
        {
            LaneTargetSystemGraphic[] lanes = FindObjectsOfType<LaneTargetSystemGraphic>(true);
            for (int i = 0; i < lanes.Length; i++)
            {
                var l = lanes[i];
                if (l == null) continue;
                if (l.whiteStarSprite != null) { var s = LoadRestoredSprite(l.whiteStarSprite.name); if (s != null) l.whiteStarSprite = s; }
                if (l.yellowStarSprite != null) { var s = LoadRestoredSprite(l.yellowStarSprite.name); if (s != null) l.yellowStarSprite = s; }
                if (l.purpleStarSprite != null) { var s = LoadRestoredSprite(l.purpleStarSprite.name); if (s != null) l.purpleStarSprite = s; }
                if (l.critAreaRendererPrototype != null && l.critAreaRendererPrototype.sprite != null)
                {
                    var s = LoadRestoredSprite(l.critAreaRendererPrototype.sprite.name);
                    if (s != null) l.critAreaRendererPrototype.sprite = s;
                }
            }
        }

        public static void FixSceneVisualsAndSprites()
        {
            missingSpriteNames.Clear();
            FixSpritesInScene(true);
            FixLaneTargetSprites();

            Renderer[] renderers = FindObjectsOfType<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = renderers[i].sharedMaterials;
                for (int j = 0; j < mats.Length; j++)
                {
                    Material m = mats[j];
                    if (m != null && patchedMaterialInstanceIds.Add(m.GetInstanceID()))
                    {
                        UTLAssetManager.FixMaterialShaderPublic(m);
                    }
                }
            }

            Projector[] projs = FindObjectsOfType<Projector>(true);
            for (int i = 0; i < projs.Length; i++)
            {
                try
                {
                    if (projs[i] != null && projs[i].material != null)
                    {
                        UTLAssetManager.FixProjectorMaterial(projs[i].material);
                    }
                }
                catch { }
            }

            Graphic[] uiGraphics = FindObjectsOfType<Graphic>(true);
            for (int i = 0; i < uiGraphics.Length; i++)
            {
                var g = uiGraphics[i];
                if (g == null) continue;
                try
                {
                    if (g is TMPro.TMP_SubMeshUI sub)
                    {
                        if (sub.sharedMaterial != null)
                            UTLAssetManager.FixMaterialShaderPublic(sub.sharedMaterial);
                        continue;
                    }
                    Material m = g.material;
                    if (m != null && (m.shader == null || !m.shader.isSupported || m.shader.name.Contains("InternalErrorShader") || m.shader.name.Contains("Unlit/Vector")))
                    {
                        UTLAssetManager.FixMaterialShaderPublic(m);
                    }
                }
                catch { }
            }

            TMPro.TMP_Text[] allTmps = FindObjectsOfType<TMPro.TMP_Text>(true);
            for (int i = 0; i < allTmps.Length; i++)
            {
                try
                {
                    var t = allTmps[i];
                    if (t != null && t.fontSharedMaterial != null)
                    {
                        UTLAssetManager.FixMaterialShaderPublic(t.fontSharedMaterial);
                        t.SetMaterialDirty();
                    }
                }
                catch { }
            }
        }
    
        private static Sprite _utlCritBarFallbackSprite;
        public static Sprite GetLapisCritBarFallbackSprite()
        {
            if (_utlCritBarFallbackSprite != null) return _utlCritBarFallbackSprite;
            int w = 24, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = (x < 3 || x >= w - 3 || y < 3 || y >= h - 3);
                    bool core = (x >= 7 && x < w - 7 && y >= 6 && y < h - 6);
                    Color c = border
                        ? new Color(0.10f, 0.55f, 1.0f, 1.0f)
                        : (core ? new Color(1.0f, 1.0f, 1.0f, 1.0f) : new Color(0.45f, 0.92f, 1.0f, 0.95f));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            _utlCritBarFallbackSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
            _utlCritBarFallbackSprite.name = "UTL_LapisCritBar_Fallback";
            return _utlCritBarFallbackSprite;
        }

        private LaneTargetSystemGraphic[] _utlCachedLanes;
        private static float _utlNextLaneScanTime;

        private void LateUpdate()
        {
            // Garante que nenhum SpriteRenderer de LaneTargetSystemGraphic renderize com sprite sem textura (evita crash no PERFECT!)
            if (Time.unscaledTime >= _utlNextLaneScanTime)
            {
                _utlNextLaneScanTime = Time.unscaledTime + 2.5f;
                _utlCachedLanes = FindObjectsOfType<LaneTargetSystemGraphic>();
            }
            LaneTargetSystemGraphic[] lanes = _utlCachedLanes;
            if (lanes == null || lanes.Length == 0) return;
            for (int i = 0; i < lanes.Length; i++)
            {
                var l = lanes[i];
                if (l == null) continue;
                if (l.critGraphicRenderer != null && l.critGraphicRenderer.sprite != null && l.critGraphicRenderer.sprite.texture == null)
                {
                    var s = LoadRestoredSprite(l.critGraphicRenderer.sprite.name);
                    if (s != null) l.critGraphicRenderer.sprite = s;
                    else { l.critGraphicRenderer.sprite = GetLapisCritBarFallbackSprite(); l.critGraphicRenderer.enabled = true; }
                }
                if (l.graphicRenderer != null && l.graphicRenderer.sprite != null && l.graphicRenderer.sprite.texture == null)
                {
                    var s = LoadRestoredSprite(l.graphicRenderer.sprite.name);
                    if (s != null) l.graphicRenderer.sprite = s;
                }
            }
        }


    // UTL_RUNTIME_UI_SWEEP_V2
    private float _nextVisualSweepTime = 0f;
    private static readonly System.Collections.Generic.HashSet<int> _utlFixedMatIds = new System.Collections.Generic.HashSet<int>();

    private static bool _utlStageDiagLogged;
    private static Texture2D _utlChalkAtlas;
    private static string _utlLastSceneName;
    private static Sprite _utlBlackHoleSprite;
    private static bool _utlBlackHoleTriedLoad;
    private static TMPro.TMP_FontAsset _utlChalkFont;
    private static int _utlSceneBurstRemaining = 4;
    private static float _nextSweepTime = 0f;
    private static float _nextSpriteFixTime = 0f;
    private static float _spriteBurstUntil = 0f;
    private static System.Collections.Generic.HashSet<int> _utlScaledStarTmpIds = new System.Collections.Generic.HashSet<int>();
    private static System.Collections.Generic.HashSet<int> _utlStyledStarIds = new System.Collections.Generic.HashSet<int>();
    private static System.Collections.Generic.Dictionary<int, Material> _utlFredClones = new System.Collections.Generic.Dictionary<int, Material>();
    private static bool _utlChalkAtlasLoaded;

    private static Material CloneChalkMaterialPreservingStyle(Material orig)
    {
        if (_utlChalkFont == null || _utlChalkFont.material == null) return orig;
        int key = (orig != null) ? orig.GetInstanceID() : 0;
        if (_utlFredClones.TryGetValue(key, out Material cached) && cached != null)
            return cached;

        Material clone = new Material(_utlChalkFont.material);
        clone.name = (orig != null ? orig.name : "Chalk") + "_UTLClone";
        if (_utlChalkAtlas != null && clone.HasProperty("_MainTex"))
            clone.SetTexture("_MainTex", _utlChalkAtlas);

        if (orig != null)
        {
            if (orig.HasProperty("_FaceTex") && clone.HasProperty("_FaceTex"))
            {
                Texture ft = orig.GetTexture("_FaceTex");
                if (ft != null)
                {
                    clone.SetTexture("_FaceTex", ft);
                    clone.SetTextureScale("_FaceTex", orig.GetTextureScale("_FaceTex"));
                    clone.SetTextureOffset("_FaceTex", orig.GetTextureOffset("_FaceTex"));
                }
            }
            string[] colorProps = new string[] { "_FaceColor", "_OutlineColor", "_UnderlayColor" };
            for (int i = 0; i < colorProps.Length; i++)
            {
                if (orig.HasProperty(colorProps[i]) && clone.HasProperty(colorProps[i]))
                    clone.SetColor(colorProps[i], orig.GetColor(colorProps[i]));
            }
            string[] floatProps = new string[] {
                "_FaceDilate", "_OutlineWidth", "_OutlineSoftness",
                "_UnderlayOffsetX", "_UnderlayOffsetY", "_UnderlayDilate", "_UnderlaySoftness",
                "_Stencil", "_StencilComp", "_StencilOp", "_StencilReadMask", "_StencilWriteMask", "_ColorMask"
            };
            for (int i = 0; i < floatProps.Length; i++)
            {
                if (orig.HasProperty(floatProps[i]) && clone.HasProperty(floatProps[i]))
                    clone.SetFloat(floatProps[i], orig.GetFloat(floatProps[i]));
            }
            if (clone.HasProperty("_OutlineWidth") && clone.GetFloat("_OutlineWidth") > 0.001f)
                clone.EnableKeyword("OUTLINE_ON");
            if (clone.HasProperty("_UnderlayColor") && clone.GetColor("_UnderlayColor").a > 0.01f)
                clone.EnableKeyword("UNDERLAY_ON");
        }

        _utlFredClones[key] = clone;
        return clone;
    }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void HookBundleSweep() { UTLAssetManager.OnBundleLoadedSweep += TriggerBurstSweep; }

    // UTL_SCENELOADED_BURST: fires AFTER every scene (including Rose's Room additive stages) activates!
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLoadedBurstHook()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) =>
        {
            _utlFixedMatIds.Clear();
            TriggerBurstSweep();
            AndroidTouchAndInputBridge.FixSceneVisualsAndSprites();
        };
    }

    public static void TriggerBurstSweep()
    {
        missingSpriteNames.Clear();
        float now = Time.unscaledTime;
        if (_utlSceneBurstRemaining <= 0 || now + 0.25f < _utlNextLightMatSweep)
        {
            _utlSceneBurstRemaining = 4;
            _utlNextLightMatSweep = now + 0.35f;
        }
        _nextSweepTime = now + 0.35f;
        _nextSpriteFixTime = 0f;
        _utlNextLaneScanTime = 0f;
    }

    private static Shader _cachedUiFb;
    private static Shader _cachedOpFb;

    private void SweepBrokenMaterialsInScene(bool includeInactive)
    {
        if (_cachedUiFb == null) _cachedUiFb = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        if (_cachedOpFb == null) _cachedOpFb = Shader.Find("Unlit/Texture") ?? Shader.Find("Mobile/Unlit (Supports Lightmap)") ?? Shader.Find("Standard");
        Shader uiFb = _cachedUiFb;
        Shader opFb = _cachedOpFb;

        string curScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (curScene != _utlLastSceneName)
        {
            _utlLastSceneName = curScene;
            _utlFixedMatIds.Clear();
            _utlSceneBurstRemaining = 4;
            _spriteBurstUntil = Time.unscaledTime + 1.6f;
            _nextSpriteFixTime = 0f;
            _utlNextLaneScanTime = 0f;
            _nextSweepTime = Time.unscaledTime + 0.35f;
        }

        if (includeInactive)
        {
            FixLaneTargetSprites();
        }
        // UTL_STAGESELECT_DIAG
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.IndexOf("Stage", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            try
            {
                UIGalaxyMapBlackHoleChapterButton[] bhs = UnityEngine.Object.FindObjectsOfType<UIGalaxyMapBlackHoleChapterButton>(true);
                if (bhs != null && bhs.Length > 0)
                {
                    if (_utlBlackHoleSprite == null && !_utlBlackHoleTriedLoad)
                    {
                        _utlBlackHoleTriedLoad = true;
                        AssetBundle paperAb = UTLAssetManager.LoadBundleByNameSafe("gui_stageselectpaper");
                        if (paperAb != null)
                        {
                            UnityEngine.U2D.SpriteAtlas paperAtlas = paperAb.LoadAsset<UnityEngine.U2D.SpriteAtlas>("GUI_StageSelectPaper_SpriteAtlas");
                            if (paperAtlas != null) _utlBlackHoleSprite = paperAtlas.GetSprite("Ch_BlackHole");
                            if (_utlBlackHoleSprite == null)
                            {
                                Sprite[] allSp = paperAb.LoadAllAssets<Sprite>();
                                for (int s = 0; s < allSp.Length; s++)
                                {
                                    if (allSp[s] != null && allSp[s].name.IndexOf("BlackHole", System.StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        _utlBlackHoleSprite = allSp[s];
                                        break;
                                    }
                                }
                            }
                        }
                    }
                    for (int k = 0; k < bhs.Length; k++)
                    {
                        if (bhs[k] != null && bhs[k].backing != null)
                        {
                            if (_utlBlackHoleSprite != null && bhs[k].backing.sprite != _utlBlackHoleSprite)
                            {
                                bhs[k].backing.sprite = _utlBlackHoleSprite;
                                bhs[k].backing.SetVerticesDirty();
                            }
                            bhs[k].backing.material = null;
                            bhs[k].backing.color = Color.white;
                            bhs[k].backing.enabled = true;
                            bhs[k].transform.SetAsLastSibling();
                        }
                    }
                }
            }
            catch { }
        }
        if (!_utlChalkAtlasLoaded)
        {
            _utlChalkAtlasLoaded = true;
            _utlChalkFont = null; // UTL_KEEP_ORIGINAL_FREDFRED_FONT (Chalkduster desativado)
            _utlChalkAtlas = null; // UTL_KEEP_ORIGINAL_FREDFRED_FONT
            if (_utlChalkAtlas == null && _utlChalkFont != null)
            {
                _utlChalkAtlas = _utlChalkFont.atlasTexture;
            }
        }

        Renderer[] rs = UnityEngine.Object.FindObjectsOfType<Renderer>(includeInactive);
        for (int i = 0; i < rs.Length; i++)
        {
            Material[] mats = rs[i].sharedMaterials;
            for (int j = 0; j < mats.Length; j++)
            {
                Material m = mats[j];
                if (m == null) continue;
                int id = m.GetInstanceID();
                if (_utlFixedMatIds.Contains(id)) continue;
                UTLAssetManager.FixSingleMaterialShader(m, uiFb, opFb);
                if (m.shader != null && m.shader.isSupported && m.shader.name != "Hidden/InternalErrorShader")
                    _utlFixedMatIds.Add(id);
            }
            ParticleSystemRenderer psr = rs[i] as ParticleSystemRenderer;
            if (psr != null && psr.trailMaterial != null)
            {
                Material tm = psr.trailMaterial;
                int tid = tm.GetInstanceID();
                if (!_utlFixedMatIds.Contains(tid))
                {
                    UTLAssetManager.FixSingleMaterialShader(tm, uiFb, opFb);
                    if (tm.shader != null && tm.shader.isSupported && tm.shader.name != "Hidden/InternalErrorShader")
                        _utlFixedMatIds.Add(tid);
                }
            }
        }

        Projector[] projs = UnityEngine.Object.FindObjectsOfType<Projector>(includeInactive);
        for (int i = 0; i < projs.Length; i++)
        {
            try
            {
                if (projs[i] == null || projs[i].material == null) continue;
                int pid = projs[i].material.GetInstanceID();
                if (_utlFixedMatIds.Contains(pid)) continue;
                UTLAssetManager.FixProjectorMaterial(projs[i].material);
                _utlFixedMatIds.Add(pid);
            }
            catch { }
        }

        TMPro.TMP_Text[] tmps = UnityEngine.Object.FindObjectsOfType<TMPro.TMP_Text>(includeInactive);
        for (int i = 0; i < tmps.Length; i++)
        {
            try
            {
                TMPro.TMP_Text t = tmps[i];
                if (t == null) continue;
                int tid = t.GetInstanceID();
                // UTL_STAR_OUTLINE_GUARD: keep Star Point numbers (1..6) outlined & scaled even after material swap
                string goN = t.gameObject != null ? t.gameObject.name : "";
                string parN = (t.transform != null && t.transform.parent != null) ? t.transform.parent.name : "";
                string matN = (t.fontSharedMaterial != null) ? t.fontSharedMaterial.name : "";
                bool isStarCounter = matN.IndexOf("StarMeter", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || matN.IndexOf("StarCost", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || matN.IndexOf("UpgradeStar", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || goN.IndexOf("Star", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || goN.IndexOf("ActionPoint", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || goN.IndexOf("Cost", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || parN.IndexOf("Star", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || parN.IndexOf("ActionPoint", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || parN.IndexOf("Cost", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (isStarCounter && t.text != null)
                {
                    string sTrim = t.text.Trim();
                    bool digitsOnly = sTrim.Length > 0 && sTrim.Length <= 2;
                    for (int di = 0; di < sTrim.Length && digitsOnly; di++)
                        if (!char.IsDigit(sTrim[di])) digitsOnly = false;
                    if (digitsOnly)
                    {
                        if (_utlScaledStarTmpIds.Add(tid))
                        {
                            if (t.enableAutoSizing) { t.fontSizeMax *= 0.78f; t.fontSizeMin *= 0.78f; }
                            else { t.fontSize *= 0.78f; }
                        }
                        Material sm = t.fontSharedMaterial;
                        if (sm != null && sm.HasProperty("_OutlineWidth") && sm.GetFloat("_OutlineWidth") < 0.18f)
                        {
                            Material inst = t.fontMaterial;
                            if (inst != null)
                            {
                                inst.SetFloat("_OutlineWidth", 0.18f);
                                if (inst.HasProperty("_OutlineColor")) inst.SetColor("_OutlineColor", new Color(0.45f, 0.10f, 0.12f, 1f));
                                inst.EnableKeyword("OUTLINE_ON");
                                t.UpdateMeshPadding();
                                t.SetMaterialDirty();
                            }
                        }
                    }
                }
                // UTL_STAR_STYLE_BEFORE_CONTINUE: estilo exato do PC no StarMeter e StarCost antes do continue
                if (!_utlStyledStarIds.Contains(tid) && t.fontSharedMaterial != null)
                {
                    Material sm = t.fontSharedMaterial;
                    string smn = sm.name ?? "";
                    string sgn = (t.gameObject != null) ? t.gameObject.name : "";
                    bool isEnemyStar = smn.IndexOf("StarMeterEnemy", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isPlayerStar = !isEnemyStar && smn.IndexOf("StarMeter", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isStarCost = !isPlayerStar && !isEnemyStar && (
                        smn.IndexOf("StarCost", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || sgn.IndexOf("StarCost", System.StringComparison.OrdinalIgnoreCase) >= 0
                    );
                    if (isPlayerStar || isStarCost)
                    {
                        _utlStyledStarIds.Add(tid);
                        if (sm.HasProperty("_FaceColor")) sm.SetColor("_FaceColor", Color.white);
                        if (sm.HasProperty("_OutlineColor")) sm.SetColor("_OutlineColor", new Color(0.702f, 0.043f, 0.043f, 1f));
                        if (sm.HasProperty("_OutlineWidth")) sm.SetFloat("_OutlineWidth", isPlayerStar ? 0.22f : 0.20f);
                        if (sm.HasProperty("_FaceDilate")) sm.SetFloat("_FaceDilate", 0.0f);
                        t.SetMaterialDirty();
                    }
                    else if (isEnemyStar)
                    {
                        _utlStyledStarIds.Add(tid);
                        if (sm.HasProperty("_FaceColor")) sm.SetColor("_FaceColor", new Color(0.984f, 0.894f, 0.902f, 1f));
                        if (sm.HasProperty("_OutlineColor")) sm.SetColor("_OutlineColor", new Color(0.174f, 0.095f, 0.491f, 1f));
                        if (sm.HasProperty("_OutlineWidth")) sm.SetFloat("_OutlineWidth", 0.24f);
                        if (sm.HasProperty("_FaceDilate")) sm.SetFloat("_FaceDilate", 0.0f);
                        t.SetMaterialDirty();
                    }
                }
                bool missingAtlas = (t.fontSharedMaterial != null && t.fontSharedMaterial.HasProperty("_MainTex") && (t.fontSharedMaterial.GetTexture("_MainTex") == null || t.fontSharedMaterial.GetTexture("_MainTex").width <= 4));
                if (!missingAtlas && _utlFixedMatIds.Contains(tid) && (t.fontSharedMaterial == null || (t.fontSharedMaterial.shader != null && t.fontSharedMaterial.shader.isSupported && t.fontSharedMaterial.shader.name != "Hidden/InternalErrorShader"))) continue;

                Material m = t.fontSharedMaterial;
                // UTL_PC_STAR_STYLE_EXACT: estilo exato do PC para Contador de Estrelas e Custos de Estrela
                if (m != null)
                {
                    string mn = m.name ?? "";
                    string gn = (t.gameObject != null) ? t.gameObject.name : "";
                    bool isEnemyStar = mn.IndexOf("StarMeterEnemy", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isPlayerStar = !isEnemyStar && mn.IndexOf("StarMeter", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isStarCost = !isPlayerStar && !isEnemyStar && (
                        mn.IndexOf("StarCost", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || gn.IndexOf("StarCost", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || gn.IndexOf("starCost", System.StringComparison.OrdinalIgnoreCase) >= 0
                    );
                    if (isPlayerStar || isStarCost)
                    {
                        UTLAssetManager.FixSingleMaterialShader(m, uiFb, opFb);
                        if (m.HasProperty("_FaceColor")) m.SetColor("_FaceColor", Color.white);
                        if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", new Color(0.702f, 0.043f, 0.043f, 1f));
                        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", isPlayerStar ? 0.28f : 0.25f);
                        if (m.HasProperty("_FaceDilate")) m.SetFloat("_FaceDilate", isPlayerStar ? 0.14f : 0.10f);
                    }
                    else if (isEnemyStar)
                    {
                        UTLAssetManager.FixSingleMaterialShader(m, uiFb, opFb);
                        if (m.HasProperty("_FaceColor")) m.SetColor("_FaceColor", new Color(0.984f, 0.894f, 0.902f, 1f));
                        if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", new Color(0.174f, 0.095f, 0.491f, 1f));
                        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0.30f);
                        if (m.HasProperty("_FaceDilate")) m.SetFloat("_FaceDilate", 0.14f);
                    }
                }
                bool isFred = (t.font != null && t.font.name.IndexOf("FREDFRED", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    || (m != null && m.name.IndexOf("FREDFRED", System.StringComparison.OrdinalIgnoreCase) >= 0);

                if (false && isFred && _utlChalkFont != null) // UTL_KEEP_ORIGINAL_FREDFRED_FONT
                {
                Material styled = CloneChalkMaterialPreservingStyle(m);
                    // UTL_STAR_FONT_SCALE: Chalkduster numerals are ~35% larger than FREDFRED
                    string txtTrim = (t.text != null) ? t.text.Trim() : "";
                    string goName = t.gameObject != null ? t.gameObject.name : "";
                    string parentName = (t.transform != null && t.transform.parent != null) ? t.transform.parent.name : "";
                    bool isNumericBadge = (txtTrim.Length > 0 && txtTrim.Length <= 3);
                    if (isNumericBadge)
                    {
                        for (int ci = 0; ci < txtTrim.Length; ci++)
                        {
                            char ch = txtTrim[ci];
                            if (!(char.IsDigit(ch) || ch == '+' || ch == '-' || ch == 'x' || ch == 'X'))
                            {
                                isNumericBadge = false;
                                break;
                            }
                        }
                    }
                    bool isStarNamed = goName.IndexOf("Star", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || goName.IndexOf("Cost", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || goName.IndexOf("Point", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || parentName.IndexOf("Star", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || parentName.IndexOf("Cost", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isNumericBadge || isStarNamed)
                    {
                        if (t.enableAutoSizing)
                        {
                            t.fontSizeMax *= 0.72f;
                            t.fontSizeMin *= 0.72f;
                        }
                        else
                        {
                            t.fontSize *= 0.72f;
                        }
                    }
                    if (txtTrim.IndexOf("PERFEITO", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || txtTrim.IndexOf("PERFECT", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Color pc = t.color;
                        if (pc.r > 0.85f && pc.g > 0.85f && pc.b > 0.85f)
                            t.color = new Color(0.76f, 0.36f, 1.0f, 1.0f);
                    }
                    t.font = _utlChalkFont;
                    if (styled != null) t.fontSharedMaterial = styled;
                    m = t.fontSharedMaterial;
                    if (m != null)
                    {
                        UTLAssetManager.FixSingleMaterialShader(m, uiFb, opFb);
                        if (_utlChalkAtlas != null && m.HasProperty("_MainTex")) m.SetTexture("_MainTex", _utlChalkAtlas);
                        t.UpdateMeshPadding();
                        t.SetMaterialDirty();
                        t.ForceMeshUpdate(true, true);
                    }
                }
                else if (m != null)
                {
                    UTLAssetManager.FixSingleMaterialShader(m, uiFb, opFb);
                    t.SetMaterialDirty();
                    if (missingAtlas) t.ForceMeshUpdate(false, false);
                }
                _utlFixedMatIds.Add(tid);
            }
            catch { }
        }

        TMPro.TMP_SubMeshUI[] subMeshes = UnityEngine.Object.FindObjectsOfType<TMPro.TMP_SubMeshUI>(includeInactive);
        for (int i = 0; i < subMeshes.Length; i++)
        {
            try
            {
                var sub = subMeshes[i];
                if (sub == null || sub.sharedMaterial == null) continue;
                Material sm = sub.sharedMaterial;
                bool broken = (sm.shader == null || !sm.shader.isSupported || sm.shader.name == "Hidden/InternalErrorShader");
                bool missingTex = sm.HasProperty("_MainTex") && (sm.GetTexture("_MainTex") == null || sm.GetTexture("_MainTex").width <= 4);
                int sid = sub.GetInstanceID();
                if (!broken && !missingTex && _utlFixedMatIds.Contains(sid)) continue;
                UTLAssetManager.FixSingleMaterialShader(sm, uiFb, opFb);
                sub.SetMaterialDirty();
                _utlFixedMatIds.Add(sid);
            }
            catch { }
        }

        UnityEngine.UI.Graphic[] graphics = UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Graphic>(includeInactive);
        // UTL_UI_GRAPHIC_NO_FLICKER: only touch genuinely broken shaders, never spam SetMaterialDirty()
        for (int i = 0; i < graphics.Length; i++)
        {
            try
            {
                UnityEngine.UI.Graphic g = graphics[i];
                if (g == null || g is TMPro.TMP_Text) continue;
                int gid = g.GetInstanceID();
                Material gm = g.material;
                if (gm == null || gm == UnityEngine.UI.Graphic.defaultGraphicMaterial)
                {
                    _utlFixedMatIds.Add(gid);
                    continue;
                }
                bool broken = (gm.shader == null || !gm.shader.isSupported || gm.shader.name == "Hidden/InternalErrorShader");
                if (!broken)
                {
                    _utlFixedMatIds.Add(gid);
                    continue;
                }
                UTLAssetManager.FixSingleMaterialShader(gm, uiFb, opFb);
                if (gm.shader == null || !gm.shader.isSupported || gm.shader.name == "Hidden/InternalErrorShader")
                {
                    g.material = null;
                }
                g.SetMaterialDirty();
                _utlFixedMatIds.Add(gid);
            }
            catch { }
        }

    }
    }
}
