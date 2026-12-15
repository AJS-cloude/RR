using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Subcom.Editor
{
    /// <summary>첫 씬의 로비와 전투를 동일한 빌드 구성에서 촬영합니다.</summary>
    public static class BattleArtReview
    {
        public static void Build()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-battleArtBuild");
            if (index < 0 || index + 1 >= args.Length ||
                !args[index + 1].EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Expected -battleArtBuild <path to Review.exe>");
            }

            string output = Path.GetFullPath(args[index + 1]);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BattleArtworkBuilder.Build();
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                target = BuildTarget.StandaloneWindows64,
                scenes = new[] { "Assets/Scenes/FirstPlayable.unity", "Assets/RuneRoute/RuneRoute_Art01.unity" },
                locationPathName = output,
                extraScriptingDefines = new[] { "SUBCOM_BATTLE_ART_REVIEW" }
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Battle art build {report.summary.result}, errors={report.summary.totalErrors}");
            }

            Debug.Log($"BATTLE_ART_BUILD_OK {output}");
        }
    }
}
