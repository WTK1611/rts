// Holt neue Modelle selbst aus Git, sobald Unity den Fokus bekommt.
// Kein manuelles git pull, kein Kopierskript mehr.
//
// Zwei Fälle:
//  1. Das Unity-Projekt liegt im Repo (z. B. ~/rts/unity geöffnet): nur "git pull" + "git lfs pull",
//     Unity importiert die Änderungen danach selbst.
//  2. Das Projekt liegt woanders (z. B. "My project (1)"): git pull im Repo (gesucht: ~/rts, /Volumes/dock/code/rts, ~/code/rts),
//     danach wird Assets/Landschaft aus dem Repo hierher kopiert, veraltete Skripte entfernt.
//
// Menü Landschaft → "Git: jetzt holen" und "Git: automatisch beim Fokus" (Schalter).
// Der Repo-Pfad lässt sich unter Landschaft → "Git: Repo-Pfad setzen…" ändern.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Landschaft
{
    [InitializeOnLoad]
    public static class LandschaftGitSync
    {
        const string PrefAuto = "Landschaft.GitSync.Auto";
        const string PrefRepo = "Landschaft.GitSync.Repo";
        const string PrefLast = "Landschaft.GitSync.LastHead";
        const string Branch = "claude/grafik-diorama-prototyp";
        const double MinAbstandSek = 45;
        static double _letzterLauf = -1e9;
        static bool _laeuft;

        static LandschaftGitSync()
        {
            EditorApplication.update += Pruefen;
            // Beim ersten Laden im Editor einmal holen (verzögert, bis der Editor bereit ist)
            EditorApplication.delayCall += () => { if (Auto) Holen(false); };
        }

        static bool Auto
        {
            get => EditorPrefs.GetBool(PrefAuto, true);
            set => EditorPrefs.SetBool(PrefAuto, value);
        }

        static bool _warAktiv = true;
        static double _letztePruefung;

        // Fokuswechsel erkennen (isApplicationActive ist in allen Unity-Versionen öffentlich)
        static void Pruefen()
        {
            var t = EditorApplication.timeSinceStartup;
            if (t - _letztePruefung < 1.0) return;
            _letztePruefung = t;
            var aktiv = UnityEditorInternal.InternalEditorUtility.isApplicationActive;
            var neuFokus = aktiv && !_warAktiv;
            _warAktiv = aktiv;
            if (!neuFokus || !Auto || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (t - _letzterLauf < MinAbstandSek) return;
            Holen(false);
        }

        [MenuItem("Landschaft/Git: jetzt holen", priority = 50)]
        public static void HolenMenu() => Holen(true);

        [MenuItem("Landschaft/Git: automatisch beim Fokus", priority = 51)]
        static void AutoUmschalten()
        {
            Auto = !Auto;
            Debug.Log(Auto ? "Landschaft: Git-Abgleich beim Fokus ist AN." : "Landschaft: Git-Abgleich beim Fokus ist AUS.");
        }

        [MenuItem("Landschaft/Git: automatisch beim Fokus", true)]
        static bool AutoUmschaltenCheck() { Menu.SetChecked("Landschaft/Git: automatisch beim Fokus", Auto); return true; }

        [MenuItem("Landschaft/Git: Repo-Pfad setzen…", priority = 52)]
        static void RepoPfadSetzen()
        {
            var alt = RepoPfad(out _);
            var neu = EditorUtility.OpenFolderPanel("Ordner des rts-Repos wählen (enthält unity/ und .git)", alt ?? "", "");
            if (string.IsNullOrEmpty(neu)) return;
            if (!Directory.Exists(Path.Combine(neu, ".git")) && !File.Exists(Path.Combine(neu, ".git")))
            {
                EditorUtility.DisplayDialog("Kein Git-Repo", "In diesem Ordner liegt kein .git:\n" + neu, "OK");
                return;
            }
            EditorPrefs.SetString(PrefRepo, neu);
            Debug.Log("Landschaft: Repo-Pfad gesetzt: " + neu);
        }

        /// <summary>Repo-Wurzel. imRepo = true, wenn dieses Unity-Projekt selbst im Repo liegt.</summary>
        static string RepoPfad(out bool imRepo)
        {
            // Fall 1: Projekt liegt im Repo → nach oben laufen bis .git
            var d = new DirectoryInfo(Application.dataPath).Parent;
            while (d != null)
            {
                if (Directory.Exists(Path.Combine(d.FullName, ".git")) || File.Exists(Path.Combine(d.FullName, ".git")))
                { imRepo = true; return d.FullName; }
                d = d.Parent;
            }
            imRepo = false;
            var p = EditorPrefs.GetString(PrefRepo, "");
            if (!string.IsNullOrEmpty(p)) return Directory.Exists(p) ? p : null;
            // Kein Pfad gesetzt: bekannte Standardorte durchprobieren
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var kandidat in new[] { Path.Combine(home, "rts"), "/Volumes/dock/code/rts", Path.Combine(home, "code", "rts") })
                if (Directory.Exists(Path.Combine(kandidat, ".git")) || File.Exists(Path.Combine(kandidat, ".git")))
                    return kandidat;
            return null;
        }

        public static void Holen(bool laut)
        {
            if (_laeuft) return;
            _letzterLauf = EditorApplication.timeSinceStartup;
            var repo = RepoPfad(out var imRepo);
            if (repo == null)
            {
                Debug.LogWarning("Landschaft: Kein Repo gefunden. Menü Landschaft → Git: Repo-Pfad setzen… (gesucht: ~/rts, /Volumes/dock/code/rts, ~/code/rts).");
                return;
            }
            _laeuft = true;
            try
            {
                var vorher = Git(repo, "rev-parse HEAD", out _);
                var ok = true;
                ok &= Git(repo, "fetch --quiet origin " + Branch, out var f1) != null;
                // Auf den Branch, falls ein anderer ausgecheckt ist; lokale Änderungen bleiben unangetastet (ff-only)
                var branch = Git(repo, "rev-parse --abbrev-ref HEAD", out _);
                if (branch != Branch) Git(repo, "checkout --quiet " + Branch, out _);
                ok &= Git(repo, "merge --ff-only --quiet origin/" + Branch, out var f2) != null;
                Git(repo, "lfs pull --include \"unity/Assets/Landschaft/**\"", out var f3);
                var nachher = Git(repo, "rev-parse HEAD", out _);
                if (!ok)
                {
                    Debug.LogWarning("Landschaft: git pull fehlgeschlagen.\n" + f1 + f2);
                    return;
                }
                var neu = vorher != nachher;
                if (!imRepo)
                {
                    var kopiert = Kopieren(Path.Combine(repo, "unity", "Assets", "Landschaft"),
                                           Path.Combine(Application.dataPath, "Landschaft"));
                    if (kopiert > 0 || neu) AssetDatabase.Refresh();
                    if (laut || kopiert > 0 || neu)
                        Debug.Log($"Landschaft: Git {(neu ? "neu " + nachher.Substring(0, 7) : "unverändert")}, {kopiert} Datei(en) ins Projekt kopiert.");
                }
                else
                {
                    if (neu) AssetDatabase.Refresh();
                    if (laut || neu)
                        Debug.Log($"Landschaft: Git {(neu ? "neu " + nachher.Substring(0, 7) : "unverändert (" + nachher.Substring(0, 7) + ")")}.");
                }
                EditorPrefs.SetString(PrefLast, nachher ?? "");
            }
            finally { _laeuft = false; }
        }

        /// <summary>Kopiert fbx, farben.json, cs, Shader und PNG-Bilder; entfernt veraltete cs im Ziel. Gibt die Zahl geänderter Dateien zurück.</summary>
        static int Kopieren(string quelle, string ziel)
        {
            if (!Directory.Exists(quelle)) { Debug.LogWarning("Landschaft: Quelle fehlt: " + quelle); return 0; }
            var n = 0;
            var erlaubt = new[] { ".fbx", ".json", ".cs", ".shader", ".png" };   // Shader (Himmel, Regenbogen, Nebel) und Webicons gehören dazu
            var quellRel = new HashSet<string>();
            foreach (var f in Directory.GetFiles(quelle, "*", SearchOption.AllDirectories))
            {
                var ext = Path.GetExtension(f).ToLowerInvariant();
                if (Array.IndexOf(erlaubt, ext) < 0) continue;
                if (ext == ".json" && !f.EndsWith(".farben.json", StringComparison.OrdinalIgnoreCase)) continue;
                var rel = f.Substring(quelle.Length).TrimStart(Path.DirectorySeparatorChar, '/');
                quellRel.Add(rel.Replace('\\', '/'));
                var z = Path.Combine(ziel, rel);
                var zi = new FileInfo(z); var qi = new FileInfo(f);
                if (zi.Exists && zi.Length == qi.Length && zi.LastWriteTimeUtc >= qi.LastWriteTimeUtc) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(z));
                File.Copy(f, z, true);
                n++;
            }
            if (Directory.Exists(ziel))
                foreach (var f in Directory.GetFiles(ziel, "*.cs", SearchOption.AllDirectories))
                {
                    var rel = f.Substring(ziel.Length).TrimStart(Path.DirectorySeparatorChar, '/').Replace('\\', '/');
                    if (quellRel.Contains(rel)) continue;
                    File.Delete(f);
                    if (File.Exists(f + ".meta")) File.Delete(f + ".meta");
                    Debug.Log("Landschaft: veraltetes Skript entfernt: " + rel);
                    n++;
                }
            return n;
        }

        /// <summary>Führt git im Repo aus. Gibt stdout (getrimmt) zurück, null bei Fehler.</summary>
        static string Git(string repo, string args, out string fehler)
        {
            fehler = "";
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = Application.platform == RuntimePlatform.WindowsEditor ? "git" : "/bin/bash",
                    Arguments = Application.platform == RuntimePlatform.WindowsEditor
                        ? args
                        : "-lc \"export PATH=/opt/homebrew/bin:/usr/local/bin:$PATH; git " + args.Replace("\"", "\\\"") + "\"",
                    WorkingDirectory = repo,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                };
                using var p = Process.Start(psi);
                var outp = p.StandardOutput.ReadToEnd();
                var err = p.StandardError.ReadToEnd();
                p.WaitForExit(120000);
                if (p.ExitCode != 0) { fehler = "git " + args + ":\n" + err; return null; }
                return outp.Trim();
            }
            catch (Exception e) { fehler = "git " + args + ": " + e.Message; return null; }
        }
    }
}
