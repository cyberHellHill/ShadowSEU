using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace ShadowSEU
{
    public static class WindowsPrototypeBuild
    {
        [MenuItem("ShadowSEU/Build Windows Prototype")]
        public static void Build()
        {
            string folder = System.Environment.GetEnvironmentVariable("SSEU_BUILD_FOLDER");
            if (string.IsNullOrWhiteSpace(folder))
                folder = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "../../Builds/Windows"));
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(
                new[] { "Assets/Scenes/Auditorium.unity" },
                Path.Combine(folder, "ShadowSEU.exe"),
                BuildTarget.StandaloneWindows64,
                BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Windows prototype build failed: " + report.summary.result);
        }
    }
}
