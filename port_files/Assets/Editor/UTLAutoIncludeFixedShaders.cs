using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Garante que todos os shaders corrigidos para Android estejam em GraphicsSettings -> Always Included Shaders,
/// evitando que o Unity remova os shaders da build do APK.
/// </summary>
[InitializeOnLoad]
public class UTLAutoIncludeFixedShaders : IPreprocessBuildWithReport
{
    public int callbackOrder { get { return 0; } }

    private static readonly string[] RequiredShaderNames = new string[]
    {
        "tk2d/Custom/BlendVertexColorTint",
        "ASE/PrismGeorge",
        "Unlit/TransparentColor_Add",
        "ASE/Pyrope_CloneTrans",
        "ASE/LightCLone",
        "ASE/LightClone_Duplicity",
        "Unlit/Unlit_Texture_Fill_Tint",
        "Unlit/Unlit_Texture_Fill_Tint_ZTest",
        "ASE/GemDeathPoof",
        "ASE/Pyrope",
        "ASE/BigGuard",
        "ASE/ShieldThrower",
        "ASE/ShieldThrower_Grenade",
        "ASE/ShieldThrower_Mask",
        "ASE/HammerBoi",
        "ASE/Panel_Turret",
        "ASE/GenericRimLight",
        "ASE/Unlit_Texture",
        "ASE/Bismuth",
        "ASE/EndBoss_Shields",
        "ASE/EndBoss_EyeGlow",
        "ASE/Ch04_Pillar",
        "ASE/Ch04_PoL_PillarGradients",
        "ASE/LevelUp_Fx_Blend",
        "ASE/LevelUp_FX_Trans",
        "ASE/LevelUp_FX_Trans2",
        "ASE/Unlit_Panner_Trans2",
        "ASE/Unlit_Panner_Trans3",
        "ASE/ArmorPack_FX",
        "ASE/TransColor_Simple",
        "ASE/LapisWings_Opaque",
        "Grayscale",
        "Depth Mask",
        "ASE/Ch04_WarshipFloor",
        "ASE/Ch04_WarshipFloor_TextureSwitch",
        "ASE/Ch04_Warship_Hallway_FloorLight",
        "ASE/LightDoor",
        "ASE/EndBoss_LightBeam",
        "ASE/Lapis_waterFist_pool",
        "Shader Forge/BigShieldGround_Effect",
        "Shader Forge/RadialMask",
        "Unlit/TextureZWriteOn",
        "Ch01_Terminal_Monitors",
        "ASE/LegacySprite_UIGeorge_Reveal",
        "ASE/GroundDisc",
        "ASE/Ch04_Warship_WallScreens",
        "ASE/Ch04_Warship_Hallway_WallSiloutte",
        "ASE/PoL_Interior_GradientWalls",
        "ASE/Ch04_PoL_StairWalls",
        "ASE/Ch01CaveENtranceFloor",
        "VertexColor_Alpha",
        "Ch01_Terminal_Poo",
        "ASE/Ch02_groundFloorGlow",
        "ASE/Ch02_WallGlyph_Flicker",
        "ASE/Ch04_Warship_Hallway_FloorGradient",
        "ASE/Ch04_Warship_TubePanner",
        "ASE/ElectricWhip",
        "ASE/PoL_BasementTube",
        "ASE/ReflectorPanel",
        "ASE/connie_lionsnack_eyes",
        "ASE/Ch03_Bush",
        "ASE/Computer_Monitor_2",
        "Projector/BlendVertexColor",
        "ASESampleShaders/Projectors/ProjectorShadow",
        "ASE/Projector/Projector Outline",
        "TextMeshPro/Sprite",
        "Legacy Shaders/Particles/Additive",
        "Legacy Shaders/Particles/Alpha Blended",
        "Legacy Shaders/Particles/Alpha Blended Premultiply",
        "Legacy Shaders/Particles/Multiply",
        "Mobile/Particles/Additive",
        "Mobile/Particles/Alpha Blended",
        "Unlit/Transparent Cutout",
        "ASE/Ch02_VertexPaintAndTexture",
        "ASE/Ch01_GroundDisc_Colorable",
        "ASE/Ch01_sky",
        "ASE/Ch01PinkWalls Dissolve",
        "ASE/Ch02_Tree",
        "ProBuilder/Standard Vertex Color",
        "ASE/ShieldChucker_ShieldFriend",
        "Custom Enemy Shaders/Demantoid Minion Transparent",
        "ASE/ExplosionShpere_Initial",
        "ASE/Unlit_AdditiveSwitcher_Trans",
        "ASE/Overlay_VertextColor_Trans",
        "ASE/LightRays_RedChannelAlpha",
        "ASE/Hessonite",
        "ASE/Steven",
        "ASE/Transparent Player Character",
        "ASE/WeaponDissolve",
        "ASE/Prism_Laser",
        "ASE/Prism_Rainbow",
        "ASE/SunStone_FireFX_2",
        "ASE/StarBurst"
    };

    static UTLAutoIncludeFixedShaders()
    {
        EditorApplication.delayCall += EnsureAllFixedShadersIncluded;
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        EnsureAllFixedShadersIncluded();
    }

    private static readonly HashSet<string> BannedHeavyShaderNames = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
    {
        "Standard",
        "Standard (Specular setup)",
        "Particles/Standard Surface",
        "Particles/Standard Unlit"
    };

    [MenuItem("UTL Port/Garantir Shaders Corrigidos na Build")]
    public static void EnsureAllFixedShadersIncluded()
    {
        GraphicsSettings gs = AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
        if (gs == null) return;

        SerializedObject so = new SerializedObject(gs);
        SerializedProperty prop = so.FindProperty("m_AlwaysIncludedShaders");
        if (prop == null || !prop.isArray) return;

        int removedCount = 0;
        for (int i = prop.arraySize - 1; i >= 0; i--)
        {
            Shader s = prop.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
            if (s != null && BannedHeavyShaderNames.Contains(s.name))
            {
                prop.DeleteArrayElementAtIndex(i);
                // If object reference turned null in older Unity SerializedProperty array semantics, ensure deletion
                if (i < prop.arraySize && prop.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    prop.DeleteArrayElementAtIndex(i);
                removedCount++;
            }
        }

        HashSet<Shader> existing = new HashSet<Shader>();
        for (int i = 0; i < prop.arraySize; i++)
        {
            Shader s = prop.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
            if (s != null) existing.Add(s);
        }

        List<Shader> toAdd = new List<Shader>();

        // 1. Todos os .shader dentro de Assets/Shaders/UTLAndroidFixed e Assets/Resources/shaders
        List<string> scanFolders = new List<string>();
        if (AssetDatabase.IsValidFolder("Assets/Shaders/UTLAndroidFixed"))
            scanFolders.Add("Assets/Shaders/UTLAndroidFixed");
        if (AssetDatabase.IsValidFolder("Assets/Resources/shaders"))
            scanFolders.Add("Assets/Resources/shaders");
        if (scanFolders.Count > 0)
        {
            string[] guids = AssetDatabase.FindAssets("t:Shader", scanFolders.ToArray());
            foreach (string g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                Shader s = AssetDatabase.LoadAssetAtPath<Shader>(p);
                if (s != null && !BannedHeavyShaderNames.Contains(s.name) && !existing.Contains(s))
                {
                    existing.Add(s);
                    toAdd.Add(s);
                }
            }
        }

        // 2. Shaders obrigatorios pelo nome
        foreach (string name in RequiredShaderNames)
        {
            if (BannedHeavyShaderNames.Contains(name)) continue;
            Shader s = Shader.Find(name);
            if (s != null && !BannedHeavyShaderNames.Contains(s.name) && !existing.Contains(s))
            {
                existing.Add(s);
                toAdd.Add(s);
            }
        }

        if (toAdd.Count > 0 || removedCount > 0)
        {
            if (toAdd.Count > 0)
            {
                int start = prop.arraySize;
                prop.arraySize = start + toAdd.Count;
                for (int i = 0; i < toAdd.Count; i++)
                {
                    prop.GetArrayElementAtIndex(start + i).objectReferenceValue = toAdd[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("[UTLAutoIncludeFixedShaders] Removidos " + removedCount + " shaders pesados e adicionados " + toAdd.Count + " shaders em Always Included Shaders!");
        }
    }
}
