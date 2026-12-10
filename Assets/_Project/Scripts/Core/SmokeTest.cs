using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YellowFront.Core
{
    /// <summary>
    /// Command-line check of a player build: "-battlefield Kursk -screenshot /path.png" loads the map,
    /// saves a picture after 12 seconds, logs the frame rate and quits. Does nothing without the flags.
    /// </summary>
    public class SmokeTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var map = Argument("-battlefield");
            var shot = Argument("-screenshot");
            if (map == null && shot == null) return;
            var test = new GameObject("SmokeTest").AddComponent<SmokeTest>();
            DontDestroyOnLoad(test.gameObject);
            test.StartCoroutine(test.Run(map, shot));
        }

        static string Argument(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        IEnumerator Run(string map, string shot)
        {
            Application.runInBackground = true;
            if (map != null) SceneManager.LoadScene("Skirmish_" + map);
            if (shot == null) yield break;
            yield return new WaitForSecondsRealtime(10f);
            int frames = Time.frameCount;
            yield return new WaitForSecondsRealtime(2f);
            Debug.Log($"SmokeTest: {SceneManager.GetActiveScene().name} {(Time.frameCount - frames) / 2f:0} fps");
            ScreenCapture.CaptureScreenshot(shot);
            yield return new WaitForSecondsRealtime(2f);
            Application.Quit();
        }
    }
}
