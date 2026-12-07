using System;
using System.IO;
using System.Linq;
using Unity.XR.PXR;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace Raumkapsel.VR.Editor
{
    public static class LeafVrSettings
    {
        private const BuildTargetGroup Target = BuildTargetGroup.Android;
        private const string PicoLoader = "Unity.XR.PXR.PXR_Loader";
        private static readonly string OpenXrLoader = typeof(OpenXRLoader).FullName;

        internal static XRManagerSettings AndroidManager =>
            XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(Target)?.AssignedSettings;

        [MenuItem("Tools/Leaf/Android VR/Meta Quest")]
        public static void UseMetaQuest()
        {
            FeatureHelpers.RefreshFeatures(Target);
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(Target);
            var quest = settings?.GetFeature<MetaQuestFeature>();
            var touch = settings?.GetFeature<OculusTouchControllerProfile>();
            var touchPlus = settings?.GetFeature<MetaQuestTouchPlusControllerProfile>();
            if (quest == null || touch == null || touchPlus == null)
                throw new InvalidOperationException("The Android Meta Quest OpenXR features are unavailable.");

            SelectLoader(OpenXrLoader, PicoLoader);
            quest.enabled = true;
            touch.enabled = true;
            touchPlus.enabled = true;
            EditorUtility.SetDirty(quest);
            EditorUtility.SetDirty(touch);
            EditorUtility.SetDirty(touchPlus);
            AssetDatabase.SaveAssets();
            Debug.Log("Leaf Android XR: Meta Quest with Oculus Touch and Touch Plus.");
        }

        [MenuItem("Tools/Leaf/Android VR/PICO")]
        public static void UsePico()
        {
            SelectLoader(PicoLoader, OpenXrLoader);
            AssetDatabase.SaveAssets();
            Debug.Log("Leaf Android XR: PICO.");
        }

        private static void SelectLoader(string selected, string previous)
        {
            var manager = AndroidManager;
            if (manager == null)
                throw new InvalidOperationException("Android XR Plug-in Management settings are missing.");

            if (!manager.activeLoaders.Any(loader => loader.GetType().FullName == selected) &&
                !XRPackageMetadataStore.AssignLoader(manager, selected, Target))
                throw new InvalidOperationException($"Could not assign Android XR loader {selected}.");

            if (manager.activeLoaders.Any(loader => loader.GetType().FullName == previous) &&
                !XRPackageMetadataStore.RemoveLoader(manager, previous, Target))
            {
                XRPackageMetadataStore.RemoveLoader(manager, selected, Target);
                throw new InvalidOperationException($"Could not remove Android XR loader {previous}.");
            }
        }
    }

    internal sealed class QuestSceneProcessor : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report?.summary.platform != BuildTarget.Android)
                return;

            if (LeafVrSettings.AndroidManager?.activeLoaders.FirstOrDefault() is not OpenXRLoader)
                return;

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var manager in root.GetComponentsInChildren<PXR_Manager>(true))
                    UnityEngine.Object.DestroyImmediate(manager);
            }
        }
    }

    internal sealed class AndroidVrLoaderPackaging : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // Both SDKs ship libopenxr_loader.so. Use the AAR for the selected loader.
            var loader = LeafVrSettings.AndroidManager?.activeLoaders.FirstOrDefault();
            var unusedAar = loader switch
            {
                OpenXRLoader => "LoaderForUnitySDK_",
                PXR_Loader => "openxr_loader'",
                _ => null
            };
            if (unusedAar == null)
                return;

            var gradle = Path.Combine(path, "build.gradle");
            var lines = File.ReadAllLines(gradle);
            var included = lines.Where(line =>
                !line.TrimStart().StartsWith($"implementation(name: '{unusedAar}", StringComparison.Ordinal)).ToArray();
            if (included.Length != lines.Length)
                File.WriteAllLines(gradle, included);
        }
    }
}
