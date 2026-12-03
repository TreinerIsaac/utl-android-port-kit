using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Permite personalizar o tamanho das caixas de escolha de Charm, Medalha e Recompensas
/// no Android (NORMAL 100% / GRANDE 116% / EXTRA 130%) salvo em PlayerPrefs.
/// </summary>
public class UTLCharmBoxScaler : MonoBehaviour
{
    private const string PREF_KEY = "UTL_CharmBoxScaleMode";
    private static UTLCharmBoxScaler _instance;
    private static readonly float[] ScaleValues = { 1.0f, 1.16f, 1.30f };
    private static readonly string[] ModeLabels = { "NORMAL", "GRANDE", "EXTRA" };

    private readonly Dictionary<int, Vector3> _baseScales = new Dictionary<int, Vector3>();
    private readonly HashSet<int> _checkedTmpIds = new HashSet<int>();
    private float _nextScanTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static UTLCharmBoxScaler EnsureInstance()
    {
        if (_instance != null) return _instance;
        GameObject go = new GameObject("UTLCharmBoxScaler");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<UTLCharmBoxScaler>();
        return _instance;
    }

    public static int CurrentMode
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(PREF_KEY, 0), 0, ScaleValues.Length - 1); }
    }

    public static float CurrentScale
    {
        get { return ScaleValues[CurrentMode]; }
    }

    public static string CurrentLabel
    {
        get { return ModeLabels[CurrentMode]; }
    }

    public static void CycleMode()
    {
        int next = (CurrentMode + 1) % ScaleValues.Length;
        PlayerPrefs.SetInt(PREF_KEY, next);
        PlayerPrefs.Save();
        if (_instance != null)
        {
            _instance._nextScanTime = 0f;
            _instance.ApplyToActiveBoxes();
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (_instance == this) _instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _checkedTmpIds.Clear();
        _nextScanTime = 0f;
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextScanTime) return;
        _nextScanTime = Time.unscaledTime + (UTLAndroidPerformanceOptimizer.IsLowEnd ? 2.0f : 1.0f);
        ApplyToActiveBoxes();
    }

    private void ApplyScale(Component comp)
    {
        if (comp == null || !comp.gameObject.activeInHierarchy) return;
        Transform t = comp.transform;
        int id = t.GetInstanceID();
        if (!_baseScales.TryGetValue(id, out Vector3 baseScale))
        {
            baseScale = t.localScale;
            if (baseScale.x <= 0.01f || baseScale.y <= 0.01f) return;
            _baseScales[id] = baseScale;
        }
        float mult = CurrentScale;
        Vector3 target = new Vector3(baseScale.x * mult, baseScale.y * mult, baseScale.z);
        if ((t.localScale - target).sqrMagnitude > 0.0001f)
        {
            t.localScale = target;
        }
    }

    private void ApplyToActiveBoxes()
    {
        if (_baseScales.Count > 128) _baseScales.Clear();
        if (_checkedTmpIds.Count > 512) _checkedTmpIds.Clear();

        UIRosesRoomQuickEquip[] qe = FindObjectsOfType<UIRosesRoomQuickEquip>();
        for (int i = 0; i < qe.Length; i++) ApplyScale(qe[i]);

        UIRosesRoomQuickEquipChooseBadge[] badges = FindObjectsOfType<UIRosesRoomQuickEquipChooseBadge>();
        for (int i = 0; i < badges.Length; i++) ApplyScale(badges[i]);

        UIRosesRoomPostBattleChooseReward[] rewards = FindObjectsOfType<UIRosesRoomPostBattleChooseReward>();
        for (int i = 0; i < rewards.Length; i++) ApplyScale(rewards[i]);

        UIRosesRoomPerkSelector[] perks = FindObjectsOfType<UIRosesRoomPerkSelector>();
        for (int i = 0; i < perks.Length; i++)
        {
            ApplyScale(perks[i]);
            ForceWhiteTextOnDarkCard(perks[i]);
        }

        AbilityDisplayPopup[] abilities = FindObjectsOfType<AbilityDisplayPopup>();
        ItemDisplayPopup[] items = FindObjectsOfType<ItemDisplayPopup>();
        UIRosesRoomCharacterDisplayPopup[] chars = FindObjectsOfType<UIRosesRoomCharacterDisplayPopup>();

        bool hasRoseComponent = (qe.Length + badges.Length + rewards.Length + perks.Length
            + abilities.Length + items.Length + chars.Length) > 0;
        string sName = SceneManager.GetActiveScene().name ?? "";
        bool isRoseOrTitle = sName.IndexOf("Rose", System.StringComparison.OrdinalIgnoreCase) >= 0
            || sName.IndexOf("Title", System.StringComparison.OrdinalIgnoreCase) >= 0;
        if (!hasRoseComponent && !isRoseOrTitle) return;

        // UTL_DARK_BG_WHITE_TEXT_V2: garante texto branco em QUALQUER tooltip/card escuro do Quarto da Rose
        TextMeshProUGUI[] allTmps = FindObjectsOfType<TextMeshProUGUI>();
        for (int i = 0; i < allTmps.Length; i++)
        {
            TextMeshProUGUI t = allTmps[i];
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            if (string.IsNullOrEmpty(t.text)) continue;

            Material sharedMat = t.fontSharedMaterial;
            if (sharedMat != null && sharedMat.HasProperty("_MainTex"))
            {
                Texture atlas = sharedMat.GetTexture("_MainTex");
                if (atlas == null || atlas.width <= 4)
                {
                    UTLAssetManager.FixMaterialShaderPublic(sharedMat);
                    continue;
                }
            }

            int tid = t.GetInstanceID();
            if (_checkedTmpIds.Contains(tid)) continue;

            // Verifica se o texto esta escuro via luminancia (vertex color OU _FaceColor do material)
            float cLum = t.color.r * 0.299f + t.color.g * 0.587f + t.color.b * 0.114f;
            bool textIsDark = (t.color.a > 0.05f && cLum < 0.50f);
            if (!textIsDark && sharedMat != null && sharedMat.HasProperty("_FaceColor"))
            {
                Color fc = sharedMat.GetColor("_FaceColor");
                float fLum = fc.r * 0.299f + fc.g * 0.587f + fc.b * 0.114f;
                if (fLum < 0.50f) textIsDark = true;
            }
            if (!textIsDark)
            {
                _checkedTmpIds.Add(tid);
                continue;
            }

            // Checa se algum ancestro proximo tem um fundo escuro (card de escolha de ataque/personagem/recompensa)
            Transform p = t.transform.parent;
            bool onDarkCard = false;
            for (int depth = 0; depth < 5 && p != null; depth++, p = p.parent)
            {
                UnityEngine.UI.Image img = p.GetComponent<UnityEngine.UI.Image>();
                if (img != null && img.enabled && img.color.a > 0.5f)
                {
                    float lum = img.color.r * 0.299f + img.color.g * 0.587f + img.color.b * 0.114f;
                    // Fundo escuro marrom/roxo ou botao rosa escuro (CONFIRMAR)
                    if (lum < 0.45f)
                    {
                        onDarkCard = true;
                        break;
                    }
                    // Se o fundo imediato for claro/branco (papel), NAO deixa branco
                    if (lum > 0.72f)
                    {
                        onDarkCard = false;
                        break;
                    }
                }
            }
            if (onDarkCard)
            {
                ForceSingleTmpWhite(t);
            }
            _checkedTmpIds.Add(tid);
        }
    }

    private void ForceWhiteTextOnDarkCard(Component root)
    {
        if (root == null || !root.gameObject.activeInHierarchy) return;
        TextMeshProUGUI[] tmps = root.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < tmps.Length; i++)
        {
            ForceSingleTmpWhite(tmps[i]);
        }
    }

    private void ForceSingleTmpWhite(TextMeshProUGUI t)
    {
        if (t == null) return;
        t.color = Color.white;
        Material fm = t.fontSharedMaterial;
        if (fm != null && fm.HasProperty("_FaceColor"))
        {
            Color fc = fm.GetColor("_FaceColor");
            float fLum = fc.r * 0.299f + fc.g * 0.587f + fc.b * 0.114f;
            if (fLum < 0.50f)
            {
                Material inst = t.fontMaterial;
                if (inst != null && inst.HasProperty("_FaceColor"))
                {
                    inst.SetColor("_FaceColor", Color.white);
                }
            }
        }
    }
}
