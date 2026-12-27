using UnityEditor;
using UnityEngine;

/// <summary>Menue: NEON FROST -> Windows EXE bauen. Ergebnis: Build/Windows/NEON FROST.exe</summary>
public static class NeonFrostBuild
{
    [MenuItem("NEON FROST/Windows EXE bauen")]
    public static void BaueWindows()
    {
        Baue("Build/Windows/NEON FROST.exe", BuildTarget.StandaloneWindows64);
    }

    public static void BaueLinuxTest()
    {
        Baue("Build/LinuxTest/NEON_FROST", BuildTarget.StandaloneLinux64);
    }

    static void Baue(string pfad, BuildTarget ziel)
    {
        // Shader.Find im Player: Material-Traeger in Resources sichern die Shader
        // mit nur den gebrauchten Varianten (AlwaysIncluded waere 32768 Varianten).
        var graphics = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(
            "ProjectSettings/GraphicsSettings.asset");
        var so = new SerializedObject(graphics);
        var liste = so.FindProperty("m_AlwaysIncludedShaders");
        string[] namen = { "Standard", "Legacy Shaders/Particles/Alpha Blended", "Skybox/Procedural" };
        for (int i = liste.arraySize - 1; i >= 0; i--)
        {
            var obj = liste.GetArrayElementAtIndex(i).objectReferenceValue;
            if (obj != null && System.Array.IndexOf(namen, obj.name) >= 0)
                liste.DeleteArrayElementAtIndex(i);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/NeonShaderTraeger"))
            AssetDatabase.CreateFolder("Assets/Resources", "NeonShaderTraeger");
        foreach (var name in namen)
        {
            string datei = "Assets/Resources/NeonShaderTraeger/"
                + name.Replace("/", "_").Replace(" ", "") + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(datei) == null)
            {
                var mat = new Material(Shader.Find(name));
                if (name == "Standard") mat.EnableKeyword("_EMISSION");
                AssetDatabase.CreateAsset(mat, datei);
            }
        }
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(
                "Assets/Resources/NeonPostResources.asset") == null)
            AssetDatabase.CopyAsset(
                "Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset",
                "Assets/Resources/NeonPostResources.asset");
        AssetDatabase.SaveAssets();
        var optionen = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = pfad,
            target = ziel,
            options = BuildOptions.None
        };
        var bericht = BuildPipeline.BuildPlayer(optionen);
        Debug.Log("NEON FROST Build: " + bericht.summary.result +
                  " Fehler=" + bericht.summary.totalErrors +
                  " Groesse=" + bericht.summary.totalSize);
        if (bericht.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
