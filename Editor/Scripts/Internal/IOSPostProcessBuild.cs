//-----------------------------------------------------------------------
// <copyright file="IOSPostProcessBuild.cs" company="Google LLC">
//
// Copyright 2026 Google LLC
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
    using Google.XR.ARCoreExtensions.Internal;
    using UnityEditor;
    using UnityEditor.Callbacks;
    using UnityEditor.iOS.Xcode;
    using UnityEngine;

    /// <summary>
    /// Internal script to perform iOS build post-processing.
    /// Adds -ObjC linker flag to UnityFramework and copies Swift Package Manager
    /// ARCore resource bundles into the main application bundle.
    /// </summary>
    public static class IOSPostProcessBuild
    {
        private const string _copyResourceBundlesPhaseName = "Copy ARCore Resource Bundles";

        private const string _shellPath = "/bin/sh";

        private const string _copyResourceBundlesScript =
            "set -e\n" +
            "for bundle in \"${BUILT_PRODUCTS_DIR}\"/ARCore*.bundle; do\n" +
            "  if [ -d \"$bundle\" ]; then\n" +
            "    dest_dir=\"${TARGET_BUILD_DIR}/${UNLOCALIZED_RESOURCES_FOLDER_PATH}\"\n" +
            "    mkdir -p \"$dest_dir\"\n" +
            "    dest=\"$dest_dir/$(basename \"$bundle\")\"\n" +
            "    rm -rf \"$dest\"\n" +
            "    cp -RfL \"$bundle\" \"$dest\"\n" +
            "  fi\n" +
            "done\n";

        /// <summary>
        /// Callback method to be executed after the build process is complete.
        /// Executes after other post-process steps (e.g. EDM4U runs around 40-50).
        /// </summary>
        /// <param name="buildTarget">The build target.</param>
        /// <param name="pathToBuiltProject">The path to the built project.</param>
        [PostProcessBuild(999)]
        public static void OnPostProcessBuild(BuildTarget buildTarget, string pathToBuiltProject)
        {
            if (buildTarget != BuildTarget.iOS ||
                !ARCoreExtensionsProjectSettings.Instance.IsIOSSupportEnabled)
            {
                return;
            }

            Debug.Log(
                "ARCore Extensions: Configuring Xcode project for Swift Package Manager...");

            string projectPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
            PBXProject project = new PBXProject();
            project.ReadFromFile(projectPath);

            string frameworkTargetGuid = project.GetUnityFrameworkTargetGuid();
            string mainTargetGuid = project.GetUnityMainTargetGuid();

            // Add -ObjC to ensure categories in static libraries are linked.
            project.AddBuildProperty(frameworkTargetGuid, "OTHER_LDFLAGS", "-ObjC");

            // Copy Swift Package Manager resource bundles (e.g. ARCore_GARSession.bundle)
            // built as dependencies of UnityFramework into the main application bundle.
            if (string.IsNullOrEmpty(
                    project.GetShellScriptBuildPhaseForTarget(
                        mainTargetGuid,
                        _copyResourceBundlesPhaseName,
                        _shellPath,
                        _copyResourceBundlesScript)))
            {
                project.AddShellScriptBuildPhase(
                    mainTargetGuid,
                    _copyResourceBundlesPhaseName,
                    _shellPath,
                    _copyResourceBundlesScript);
            }

            project.WriteToFile(projectPath);
        }
    }
}
