using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace LightsOut.UI
{
    /// <summary>
    /// Appends usability-test events to a CSV on the device, for the test log.
    /// File: Application.persistentDataPath/LightsOut_TestLog.csv
    /// On Quest, pull it with:
    ///   adb pull /sdcard/Android/data/com.HCD545.SpatialGame/files/LightsOut_TestLog.csv
    /// Columns: session, utc_time, seconds_since_launch, event, detail, value
    /// </summary>
    public static class TestSessionLogger
    {
        const string FileName = "LightsOut_TestLog.csv";
        const string Header = "session,utc_time,seconds_since_launch,event,detail,value";

        static string s_Session;
        static string s_Path;

        public static string FilePath => s_Path ??= Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>Short id that changes every app launch, so testers' rows can be told apart.</summary>
        public static string Session => s_Session ??= DateTime.UtcNow.ToString("MMdd-HHmmss", CultureInfo.InvariantCulture);

        public static void Log(string evt, string detail = "", float value = float.NaN)
        {
            string valueText = float.IsNaN(value) ? "" : value.ToString("0.###", CultureInfo.InvariantCulture);
            Debug.Log($"[TestLog] {evt} {detail} {valueText}");

            try
            {
                bool isNew = !File.Exists(FilePath);
                using var writer = new StreamWriter(FilePath, append: true);
                if (isNew) writer.WriteLine(Header);
                writer.WriteLine(string.Join(",",
                    Session,
                    DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                    Time.realtimeSinceStartup.ToString("0.00", CultureInfo.InvariantCulture),
                    Csv(evt), Csv(detail), valueText));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[TestLog] Could not write {FilePath}: {e.Message}");
            }
        }

        static string Csv(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Session = null;
            s_Path = null;
        }
    }
}
