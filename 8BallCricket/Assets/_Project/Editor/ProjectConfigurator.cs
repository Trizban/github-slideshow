using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EightBallCricket.EditorTools
{
    /// <summary>
    /// Applies the project settings the game relies on. Runs by itself the first time the
    /// project is opened (it leaves a marker file); re-run from the "8 Ball Cricket" menu at any time.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectConfigurator
    {
        private const string ScenePath = "Assets/_Project/Scenes/Match.unity";
        private const string DoneMarker = "ProjectSettings/EightBallCricket.configured";
        private const string DefaultApplicationId = "com.eightballcricket.game";

        static ProjectConfigurator()
        {
            EditorApplication.delayCall += ConfigureOnFirstOpen;
        }

        private static void ConfigureOnFirstOpen()
        {
            if (System.IO.File.Exists(DoneMarker)) return;
            Configure();
            System.IO.File.WriteAllText(DoneMarker, "Delete this file to make ProjectConfigurator run again.\n");
            // Only replace an untouched, empty scene.
            if (!Application.isBatchMode && string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path) && !EditorSceneManager.GetActiveScene().isDirty)
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("8 Ball Cricket/Apply Project Settings")]
        public static void Configure()
        {
            PlayerSettings.productName = "8 Ball Cricket";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            ConfigureAndroidScripting();

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EnsureLegacyInput();
            AssetDatabase.SaveAssets();
            Debug.Log("8 Ball Cricket: project settings applied. Open " + ScenePath + " and press Play.");
        }

        [MenuItem("8 Ball Cricket/Open Match Scene")]
        public static void OpenMatchScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        private static void ConfigureAndroidScripting()
        {
#if UNITY_2021_2_OR_NEWER
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, DefaultApplicationId);
#else
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, DefaultApplicationId);
#endif
        }

        /// <summary>InputManager.cs reads UnityEngine.Input, which must be enabled (0 = old, 2 = both).</summary>
        private static void EnsureLegacyInput()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length == 0) return;
            var player = new SerializedObject(assets[0]);
            SerializedProperty handler = player.FindProperty("activeInputHandler");
            if (handler == null || handler.intValue != 1) return;
            handler.intValue = 0;
            player.ApplyModifiedPropertiesWithoutUndo();
            Debug.LogWarning("8 Ball Cricket: Active Input Handling was switched to the Input Manager. Restart the Editor once before pressing Play.");
        }
    }
}
