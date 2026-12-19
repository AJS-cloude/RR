#if GYURU_DECK_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Subcom.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Subcom
{
    public sealed partial class GyuruDeck
    {
        private int lastShowcaseRepaint = -1;

        private static void VerifyReviewProfile()
        {
            if (Application.companyName != "RuneRouteDeckQA" ||
                !Application.productName.StartsWith("DeckReview-", StringComparison.Ordinal) ||
                !Guid.TryParseExact(Application.productName.Substring(11), "N", out _))
            {
                throw new InvalidOperationException("Expected isolated deck review profile");
            }
        }

        private static void OnReviewLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
            {
                Application.logMessageReceived -= OnReviewLog;
                Debug.Log("GYURU_DECK_REVIEW_FAILED " + message);
                Application.Quit(1);
            }
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= OnReviewLog;
        }

        private IEnumerator Start()
        {
            Application.logMessageReceived += OnReviewLog;
            Application.runInBackground = true;
            VerifyReviewProfile();
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-gyuruReview");
            if (index < 0 || index + 1 >= args.Length || args[index + 1].StartsWith("-"))
            {
                throw new ArgumentException("Expected -gyuruReview <directory>");
            }
            string folder = Path.GetFullPath(args[index + 1]);
            Directory.CreateDirectory(folder);
            var rendered = new WaitForEndOfFrame();
            while (!UnityEngine.Rendering.SplashScreen.isFinished)
            {
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.9f);
            if (Screen.width < 360 || Screen.height < 720 || Screen.width >= Screen.height ||
                idle.id != "Hero/W30/Idle" || fields[theme] == null)
            {
                throw new InvalidOperationException($"Unexpected initial deck {Screen.width}x{Screen.height} {idle.id}");
            }

            elapsed = 0;
            yield return rendered;
            CaptureShowcase(folder, "01_Wind_Pistol");
            yield return null;
            PrepareAttack(22, Element.Water, "Hero/Bow2/Shot1");
            yield return rendered;
            CaptureShowcase(folder, "02_Water_Bow");
            yield return null;
            PrepareAttack(7, Element.Fire, "Hero/Sword1/Swing");
            yield return rendered;
            CaptureShowcase(folder, "03_Fire_Sword");
            yield return null;
            SelectField((int)Element.Wind);
            Turn();
            VerifyPose(Pose.Front, Expression.Smile);
            yield return rendered;
            Capture(folder, "05_Front");
            yield return null;
            Turn();
            VerifyPose(Pose.Back, Expression.Surprise);
            yield return rendered;
            Capture(folder, "06_Back");
            yield return null;
            Turn();
            VerifyPose(Pose.Greeting, Expression.Laugh);
            elapsed = 3f / 6;
            yield return rendered;
            Capture(folder, "07_Greeting");
            VerifyPoseControls();

            // 씬 교체 시 캡처 코루틴만 유지합니다. 검수용 플레이어는 촬영 후 종료합니다.
            DontDestroyOnLoad(gameObject);
            EnterVoyage();
            yield return null;
            yield return null;
            yield return rendered;
            PrototypeRunner runner = FindAnyObjectByType<PrototypeRunner>();
            if (SceneManager.GetActiveScene().name != "FirstPlayable" || runner == null ||
                runner.Board == null || runner.Battle == null)
            {
                throw new InvalidOperationException("FirstPlayable has not initialized");
            }
            Capture(folder, "04_FirstPlayable");
            Debug.Log($"GYURU_DECK_REVIEW_OK {Screen.width}x{Screen.height} path={folder}");
            Application.Quit(0);
        }

        private void VerifyPose(Pose expected, Expression mood)
        {
            if (pose != expected || expression != mood || attacking || theme != (int)Element.Wind ||
                turns == null || portraits == null)
            {
                throw new InvalidOperationException($"Expected {expected}/{mood}, got {pose}/{expression}");
            }
        }

        private void VerifyPoseControls()
        {
            Turn();
            VerifyPose(Pose.Armed, Expression.Smile);
            for (int i = 1; i <= 4; i++)
            {
                ChangeExpression();
                VerifyPose(Pose.Armed, (Expression)(i % 4));
            }
            Turn();
            PreviewAttack();
            if (!attacking || pose != Pose.Armed || expression != Expression.Focus)
            {
                throw new InvalidOperationException("Attack did not resume the weapon preview");
            }
            Turn();
            SelectWeapon((int)WeaponKind.Pistol);
            VerifyPose(Pose.Armed, Expression.Smile);
        }

        private void PrepareAttack(int code, Element element, string id)
        {
            SelectWeapon(code);
            SelectField((int)element);
            PreviewAttack();
            if (attack.id != id || !attacking || flash == null || fields[theme] == null || attackFrames == null)
            {
                throw new InvalidOperationException("Wrong attack preview " + id);
            }
            elapsed = (attack.events[0] + 1.1f) / attack.fps;
        }

        private void CaptureShowcase(string folder, string name)
        {
            if (lastShowcaseRepaint != Time.frameCount)
            {
                throw new InvalidOperationException("High-resolution layers not rendered for " + name);
            }
            Capture(folder, name);
        }

        private static void Capture(string folder, string name)
        {
            Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                byte[] data = image.EncodeToPNG();
                using (var output = File.Open(Path.Combine(folder, name + ".png"), FileMode.CreateNew))
                {
                    output.Write(data, 0, data.Length);
                }
                Debug.Log("GYURU_DECK_FRAME " + name);
            }
            finally
            {
                Destroy(image);
            }
        }
    }
}
#endif
