using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace ChudSelect.Editor
{
    public sealed class GitHubUpdates : EditorWindow
    {
        const string Url = "https://github.com/updater5/ChudSelect";
        Task<string[]> check;
        double next;
        string message = "Checking GitHub...";
        string link = Url + "/commits/main/";
        string lastTip;

        [MenuItem("Chud Select/Tools/GitHub Updates")]
        static void Open() => GetWindow<GitHubUpdates>("GitHub Updates");

        void OnGUI()
        {
            GUILayout.Label("ChudSelect / main", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(message, MessageType.Info);
            using (new EditorGUI.DisabledScope(check != null))
                if (GUILayout.Button(check == null ? "Check now" : "Checking...")) next = 0;
            if (GUILayout.Button("Review on GitHub")) Application.OpenURL(link);
            GUILayout.Label("Fetch only, every 30 seconds while open.");
        }

        void Update()
        {
            if (check == null)
            {
                if (EditorApplication.timeSinceStartup < next) return;
                var root = Directory.GetParent(Application.dataPath).FullName;
                check = Task.Run(() => ReadUpdates(root));
                Repaint();
                return;
            }
            if (!check.IsCompleted) return;
            var completed = check;
            check = null;
            next = EditorApplication.timeSinceStartup + 30;
            if (completed.IsFaulted)
                message = completed.Exception.GetBaseException().Message;
            else
            {
                var data = completed.Result;
                message = data[1];
                link = data[2];
                if (data[0] != "" && data[0] != lastTip)
                {
                    UnityEngine.Debug.Log(message);
                    if (focusedWindow != null && !EditorApplication.isPlayingOrWillChangePlaymode)
                        focusedWindow.ShowNotification(new GUIContent(message), 6);
                }
                lastTip = data[0];
            }
            message += "\nLast check " + DateTime.Now.ToLongTimeString();
            Repaint();
        }

        static string[] ReadUpdates(string root)
        {
            var path = Path.Combine(root, "Library/GitExecutable.txt");
            var git = File.Exists(path) ? File.ReadAllText(path).Trim() : "git.exe";
            string Run(string args)
            {
                var info = new ProcessStartInfo(git, args)
                {
                    WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true
                };
                info.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
                info.EnvironmentVariables["GCM_INTERACTIVE"] = "never";
                using (var process = Process.Start(info))
                {
                    var output = process.StandardOutput.ReadToEndAsync();
                    _ = process.StandardError.ReadToEndAsync();
                    if (!process.WaitForExit(45000))
                    {
                        process.Kill();
                        throw new TimeoutException("Git timed out.");
                    }
                    if (process.ExitCode != 0) throw new IOException("Check your GitHub sign-in and connection.");
                    return output.Result.Trim();
                }
            }
            if (Run("remote get-url origin") != Url + ".git") throw new IOException("Unexpected origin URL.");
            Run("fetch --quiet --no-tags --no-write-fetch-head --no-recurse-submodules origin");
            var head = Run("rev-parse HEAD");
            var tip = Run("rev-parse origin/main");
            var count = Run("rev-list --count HEAD.." + tip);
            if (count == "0") return new[] { "", "Up to date with main (" + tip.Substring(0, 7) + ")", Url + "/commits/main/" };
            return new[] { tip, "GitHub main has " + count + " incoming commit(s)", Url + "/compare/" + head + "..." + tip };
        }
    }
}
