//-----------------------------------------------------------------------
// <copyright file="AndroidSupportPreprocessBuild.cs" company="Google LLC">
//
// Copyright 2020 Google LLC
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
// </copyright>
//-----------------------------------------------------------------------

namespace Google.XR.ARCoreExtensions.Editor.Internal
{
    using System.Diagnostics.CodeAnalysis;
    using UnityEditor;
    using UnityEditor.Build;
    using UnityEditor.Build.Reporting;
    using UnityEditor.XR.Management;
    using UnityEngine;
    using UnityEngine.XR.ARCore;
    using UnityEngine.XR.Management;

    /// <summary>
    /// Preprocess build to check android support.
    /// </summary>
    public class AndroidSupportPreprocessBuild : IPreprocessBuildWithReport
    {
        /// <summary>
        /// Gets the relative callback order for callbacks. Callbacks with lower values are called
        /// before ones with higher values.
        /// </summary>
        [SuppressMessage("UnityRules.UnityStyleRules", "US1109:PublicPropertiesMustBeUpperCamelCase",
         Justification = "Overridden property.")]
        public int callbackOrder
        {
            get
            {
                return 0;
            }
        }

        /// <summary>
        /// A callback received before the build is started.
        /// </summary>
        /// <param name="report">A report containing information about the build,
        /// such as its target platform and output path.</param>
        public void OnPreprocessBuild(BuildReport report)
        {
#if !ARCORE_FEATURE_UNIT_TEST // BuildReport is unavailable on Test Welder.
            if (report.summary.platform == BuildTarget.Android)
#endif
            {
                if (!CheckARCoreLoader())
                {
                    Debug.LogError("ARCoreLoader is not enabled! " +
                        "To ensure Extensions SDK can work properly on Android Platform, " +
                        "navigate to 'Project Settings > XR Plug-in Management', " +
                        "switch to Android tab and check 'ARCore' as the Plug-in Provider.");
                }

                Check64BitArch();
            }
        }

        private bool CheckARCoreLoader()
        {
            XRGeneralSettings generalSettings =
                XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(
                    BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget));
            if (generalSettings == null)
            {
                return false;
            }

            foreach (var loader in generalSettings.Manager.activeLoaders)
            {
                if (loader is ARCoreLoader)
                {
                    return true;
                }
            }

            return false;
        }

        private void Check64BitArch()
        {
            bool includes64Bit =
                    (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0;
            if (!includes64Bit)
            {
                Debug.LogWarning("ARCoreExtensions: Missing ARM64 architecture which is " +
                "required for Android 64-bit devices. See https://developers.google.com/ar/64bit." +
                "\nSelect IL2CPP  in 'Project Settings > Player > Other Settings > Scripting " +
                "Backend' and select ARM64 in 'Project Settings > Player > Other Settings > " +
                "Target Architectures.'");
            }
        }
    }
}
