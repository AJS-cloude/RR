using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Subcom.Editor
{
    /// <summary>
    /// Android 시험판과 배포판을 만든다. 배포판은 점검 항목이 하나라도 남으면 만들지 않는다.
    /// 시험판은 설정을 잠시 바꿨다가 되돌린다. 빌드는 프로젝트 복사본에서 배치 모드로 실행한다.
    /// </summary>
    public static class ReleaseBuild
    {
        private const string TestId = "com.runevoyage.internaltest";
        private static readonly string[] ReviewDefines =
        {
            "GYURU_DECK_REVIEW", "SUBCOM_BATTLE_ART_REVIEW", "TURN_FLOW_REVIEW"
        };

        /// <summary>출시를 막는 설정. 비어 있어야 배포판을 만들 수 있다.</summary>
        public static List<string> Problems()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;
            string id = PlayerSettings.GetApplicationIdentifier(android);
            string[] defines = PlayerSettings.GetScriptingDefineSymbols(android).Split(';');
            var problems = new List<string>();
            void Need(bool ok, string text)
            {
                if (!ok)
                {
                    problems.Add(text);
                }
            }
            Need(PlayerSettings.companyName != "DefaultCompany", "회사 이름이 기본값입니다");
            Need(PlayerSettings.productName != "UnityProject", "앱 이름이 기본값입니다");
            Need(!string.IsNullOrEmpty(id) && id != TestId &&
                id.IndexOf("DefaultCompany", StringComparison.OrdinalIgnoreCase) < 0,
                "패키지 ID를 정하지 않았습니다");
            Need(PlayerSettings.GetIcons(android, IconKind.Any).Any(icon => icon), "앱 아이콘이 없습니다");
            Need(PlayerSettings.Android.useCustomKeystore && !string.IsNullOrEmpty(PlayerSettings.Android.keystoreName) &&
                !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName), "업로드 서명 키를 연결하지 않았습니다");
            Need(PlayerSettings.GetScriptingBackend(android) == ScriptingImplementation.IL2CPP, "IL2CPP가 아닙니다");
            Need((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "ARM64가 빠졌습니다");
            Need(PlayerSettings.defaultInterfaceOrientation == UIOrientation.Portrait, "세로 화면 고정이 아닙니다");
            Need(PlayerSettings.Android.targetSdkVersion != AndroidSdkVersions.AndroidApiLevelAuto,
                "target SDK가 자동입니다. 빌드하는 PC마다 달라지므로 숫자로 정하세요");
            Need(!defines.Intersect(ReviewDefines).Any(), "검수용 define이 남아 있습니다");
            Need(!EditorUserBuildSettings.development, "개발 빌드 옵션이 켜져 있습니다");
            return problems;
        }

        [MenuItem("Subcom/Check Android Release")]
        public static void Check()
        {
            List<string> problems = Problems();
            // 설정만 본 결과다. 광고, 글꼴, 정책 문서와 실기기 확인은 docs/UNITY_SETUP.md의 점검표를 따른다.
            string result = problems.Count == 0 ? "RR_RELEASE_SETTINGS_OK" :
                "RR_RELEASE_BLOCKED " + problems.Count + "\n- " + string.Join("\n- ", problems);
            Debug.Log(result);
            if (Application.isBatchMode && problems.Count > 0)
            {
                EditorApplication.Exit(1);
            }
        }

        /// <summary>측정용. 전투·항해 기록이 로그에 남고 ×3이 열려 있다.</summary>
        public static void BuildDev() => BuildInternal(BuildOptions.Development);

        /// <summary>배포 조건 확인용. 디버그 키로 서명하지만 코드는 배포판과 같은 조건으로 만든다.</summary>
        public static void BuildTest() => BuildInternal(BuildOptions.None);

        private static void BuildInternal(BuildOptions options)
        {
            NamedBuildTarget android = NamedBuildTarget.Android;
            if (PlayerSettings.GetScriptingDefineSymbols(android).Split(';').Intersect(ReviewDefines).Any())
            {
                throw new InvalidOperationException("검수용 define을 지운 뒤 빌드하세요");
            }
            string id = PlayerSettings.GetApplicationIdentifier(android);
            string product = PlayerSettings.productName;
            bool keystore = PlayerSettings.Android.useCustomKeystore;
            try
            {
                PlayerSettings.SetApplicationIdentifier(android, TestId);
                PlayerSettings.productName = "룬의 항로 시험판";
                PlayerSettings.Android.useCustomKeystore = false;
                // 배포 파일과 같은 형식도 시험할 수 있게 확장자로 고른다.
                Build(Argument("-androidOutput").EndsWith(".aab", StringComparison.OrdinalIgnoreCase), options);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(android, id);
                PlayerSettings.productName = product;
                PlayerSettings.Android.useCustomKeystore = keystore;
            }
        }

        /// <summary>-androidOutput 경로.aab -versionCode 번호. 서명 암호는 환경 변수로만 받는다.</summary>
        public static void BuildRelease()
        {
            List<string> problems = Problems();
            if (problems.Count > 0)
            {
                throw new InvalidOperationException("배포할 수 없습니다\n- " + string.Join("\n- ", problems));
            }
            // 설정에 적힌 값은 직전에 배포한 번호다. 배포할 때마다 더 큰 번호를 받고 설정도 함께 올린다.
            if (!int.TryParse(Argument("-versionCode"), out int code) || code <= PlayerSettings.Android.bundleVersionCode)
            {
                throw new ArgumentException($"-versionCode는 {PlayerSettings.Android.bundleVersionCode}보다 커야 합니다");
            }
            PlayerSettings.Android.keystorePass = Secret("RR_KEYSTORE_PASS");
            PlayerSettings.Android.keyaliasPass = Secret("RR_KEYALIAS_PASS");
            PlayerSettings.Android.bundleVersionCode = code;
            Build(true, BuildOptions.None);
        }

        private static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : "";
        }

        private static string Secret(string name)
        {
            string value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(value) ? throw new InvalidOperationException(name + " 환경 변수가 없습니다") : value;
        }

        private static void Build(bool bundle, BuildOptions options)
        {
            GyuruBuild.ValidateScene();
            string target = Argument("-androidOutput");
            string suffix = bundle ? ".aab" : ".apk";
            if (!target.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Expected -androidOutput <path>" + suffix);
            }
            string output = Path.GetFullPath(target);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            EditorUserBuildSettings.buildAppBundle = bundle;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                target = BuildTarget.Android,
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = output,
                options = options
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Android build {report.summary.result}, errors={report.summary.totalErrors}");
            }
            Debug.Log($"RR_ANDROID_BUILD_OK bundle={bundle} options={options} version={PlayerSettings.bundleVersion}/" +
                $"{PlayerSettings.Android.bundleVersionCode} bytes={new FileInfo(output).Length} path={output}");
        }
    }
}
