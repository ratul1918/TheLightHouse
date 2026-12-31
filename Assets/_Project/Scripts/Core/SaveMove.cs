using System;
using System.IO;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// The save folder is named after the company. When that name changes, copy
    /// the saves kept under a former name. The originals are never touched.
    /// </summary>
    internal static class SaveMove
    {
        const string Marker = "moved-v1";
        // Newest first. Add the outgoing name here whenever the company name changes.
        static readonly string[] FormerCompanies = { "DefaultCompany" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Run()
        {
            string folder = Application.persistentDataPath;
            string company = Path.GetDirectoryName(folder);
            string root = Path.GetDirectoryName(company);
            if (string.IsNullOrEmpty(root)) return;
            foreach (string former in FormerCompanies)
            {
                string old = Path.Combine(root, former, Path.GetFileName(folder));
                if (Path.GetFileName(company) != former && Directory.Exists(old) && !Bring(old, folder)) return;
            }
        }

        /// <summary>Copies what the new folder lacks. Returns false if it has to be tried again.</summary>
        internal static bool Bring(string old, string folder)
        {
            string marker = Path.Combine(folder, Marker);
            if (File.Exists(marker)) return true;
            string partial = null;
            try
            {
                Directory.CreateDirectory(folder);
                foreach (string source in Directory.GetFiles(old))
                {
                    string name = Path.GetFileName(source);
                    if (!Belongs(name)) continue;
                    string target = Path.Combine(folder, name);
                    if (File.Exists(target)) continue;
                    // A half-written copy must never pass for a save.
                    partial = target + ".moving";
                    File.Copy(source, partial, true);
                    File.Move(partial, target);
                    partial = null;
                }
                File.WriteAllText(marker, "1");
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (partial != null) try { File.Delete(partial); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                Debug.LogWarning("Earlier saves could not be copied yet. They are safe in their old folder.");
                return false;
            }
        }

        static bool Belongs(string name) =>
            name.EndsWith("slots-v1", StringComparison.Ordinal) ||
            (name.Contains("thelighthouse-save") || name.Contains("fallback-save-slot")) &&
            (name.EndsWith(".json", StringComparison.Ordinal) || name.EndsWith(".json.bak", StringComparison.Ordinal));
    }
}
