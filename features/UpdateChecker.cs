using System;
using System.IO;
using System.Net;
using System.Threading;
using MSCLoader;
using UnityEngine;

namespace LiveTuningHUD.Features
{
    /// <summary>
    /// Non-intrusive update checker for My Summer Car via MSCLoader.
    /// Runs asynchronously in the background so it never hitches or delays game loading.
    /// Informs the player if a newer version is released on Nexus Mods without forcing updates.
    /// </summary>
    public static class UpdateChecker
    {
        // Public state accessible by UI and main mod class
        public static bool IsChecking { get; private set; }
        public static bool CheckCompleted { get; private set; }
        public static bool UpdateAvailable { get; private set; }
        public static string CurrentVersion { get; private set; } = "1.0.0";
        public static string LatestVersion { get; private set; } = "1.0.0";
        public static string ReleaseNotes { get; private set; } = string.Empty;
        public static bool UserDismissed { get; set; }

        // Configurable remote version endpoint (defaults to GitHub / Nexus raw manifest)
        public static string RemoteVersionUrl = "https://raw.githubusercontent.com/ELS-Mods/LiveTuningHUD/main/version.json";
        public static string NexusPageUrl = "https://www.nexusmods.com/mysummercar";

        private static bool checkInitiated;

        /// <summary>
        /// Triggered in MSCLoader OnMenuLoad. Executes check once per game launch.
        /// </summary>
        public static void CheckInMenu(string currentVersion, bool enabled = true)
        {
            if (!enabled || checkInitiated) return;
            checkInitiated = true;
            CurrentVersion = currentVersion;
            IsChecking = true;

            ThreadPool.QueueUserWorkItem(delegate
            {
                PerformCheckAsync(currentVersion);
            });
        }

        public static void ForceRecheck(string currentVersion)
        {
            CurrentVersion = currentVersion;
            IsChecking = true;
            UserDismissed = false;
            CheckCompleted = false;

            ThreadPool.QueueUserWorkItem(delegate
            {
                PerformCheckAsync(currentVersion);
            });
        }

        private static void PerformCheckAsync(string currentVersion)
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls; // TLS 1.2 support for .NET 3.5

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(RemoteVersionUrl);
                request.Method = "GET";
                request.Timeout = 5000;
                request.ReadWriteTimeout = 5000;
                request.UserAgent = "LiveTuningHUD-MSCLoader/" + currentVersion;

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    if (response.StatusCode == HttpStatusCode.OK)
                    {
                        using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                        {
                            string raw = reader.ReadToEnd();
                            ParseResponse(raw, currentVersion);
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Silently fail if offline or DNS cannot resolve - never interrupt player
                IsChecking = false;
                CheckCompleted = true;
            }
        }

        private static void ParseResponse(string content, string currentVersion)
        {
            try
            {
                string foundVersion = ExtractJsonValue(content, "version");
                if (string.IsNullOrEmpty(foundVersion))
                {
                    foundVersion = content.Trim();
                }

                if (!string.IsNullOrEmpty(foundVersion))
                {
                    LatestVersion = foundVersion.Trim().TrimStart('v', 'V');
                    ReleaseNotes = ExtractJsonValue(content, "notes");

                    if (IsNewerVersion(LatestVersion, currentVersion))
                    {
                        UpdateAvailable = true;
                        ModConsole.Print(string.Format(
                            "<color=#DC143C>[Live Tuning HUD]</color> Update available: <color=#4CE07B>v{0}</color> (You have v{1}). Visit Nexus Mods to download.",
                            LatestVersion,
                            currentVersion
                        ));
                    }
                    else
                    {
                        UpdateAvailable = false;
                    }
                }
            }
            catch
            {
                UpdateAvailable = false;
            }
            finally
            {
                IsChecking = false;
                CheckCompleted = true;
            }
        }

        private static string ExtractJsonValue(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return string.Empty;
            string pattern = "\"" + key + "\"";
            int idx = json.IndexOf(pattern, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return string.Empty;

            int colon = json.IndexOf(':', idx + pattern.Length);
            if (colon < 0) return string.Empty;

            int startQuote = json.IndexOf('"', colon + 1);
            if (startQuote < 0) return string.Empty;

            int endQuote = json.IndexOf('"', startQuote + 1);
            if (endQuote < 0) return string.Empty;

            return json.Substring(startQuote + 1, endQuote - startQuote - 1);
        }

        public static bool IsNewerVersion(string remoteVer, string currentVer)
        {
            try
            {
                string[] remoteParts = remoteVer.Split('.');
                string[] currentParts = currentVer.Split('.');

                int count = Math.Max(remoteParts.Length, currentParts.Length);
                for (int i = 0; i < count; i++)
                {
                    int r = i < remoteParts.Length ? ParseIntSafe(remoteParts[i]) : 0;
                    int c = i < currentParts.Length ? ParseIntSafe(currentParts[i]) : 0;
                    if (r > c) return true;
                    if (r < c) return false;
                }
            }
            catch
            {
            }
            return false;
        }

        private static int ParseIntSafe(string val)
        {
            int num;
            if (int.TryParse(val.Trim(), out num)) return num;
            return 0;
        }

        /// <summary>
        /// Draws a small, unobtrusive update badge in GUI if an update is found.
        /// </summary>
        public static void DrawNoticeBar()
        {
            if (!UpdateAvailable || UserDismissed) return;

            GUILayout.BeginHorizontal(GUI.skin.box);
            GUILayout.Label(string.Format("<color=#DC143C><b>[Live Tuning HUD]</b></color> A newer version is available: <b>v{0}</b> (Current: v{1})", LatestVersion, CurrentVersion));
            if (GUILayout.Button("Open Nexus", GUILayout.Width(90)))
            {
                Application.OpenURL(NexusPageUrl);
            }
            if (GUILayout.Button("Dismiss", GUILayout.Width(70)))
            {
                UserDismissed = true;
            }
            GUILayout.EndHorizontal();
        }
    }
}
