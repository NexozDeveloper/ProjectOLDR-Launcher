using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectOLDR
{
    public sealed class ExeCheckResult
    {
        public bool Ok;
        public string Message = "";
        public List<string> Executables = new List<string>();
    }

    public static class ExeVerifier
    {
        public static string ValidateName(string name)
        {
            string value = (name ?? "").Trim();
            if (value.Length == 0) return null;
            if (value.Length > 100) return "The executable name is too long.";
            if (value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || value.Contains("/") || value.Contains("\\"))
                return "Use only the file name, for example Game.exe, without a folder path.";
            if (!value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                return "The executable name must end with .exe.";
            if (value.Length <= 4) return "Enter a real executable name before .exe.";
            return null;
        }

        public static string ResolveLocalVersionFolder(string versionName, string versionTag)
        {
            string root = VersionManager.RootFolder;
            if (!Directory.Exists(root)) return "";

            string targetName = (versionName ?? "").Trim();
            string targetSlug = VersionManager.ToSlug(targetName);
            string targetTag = (versionTag ?? "").Trim();
            string targetTagSlug = string.IsNullOrEmpty(targetTag) ? "" : VersionManager.ToSlug(targetTag);

            string[] dirs = Directory.GetDirectories(root);

            string exact = dirs.FirstOrDefault(d =>
            {
                string folder = Path.GetFileName(d);
                return string.Equals(folder, targetSlug, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(folder, targetName, StringComparison.OrdinalIgnoreCase);
            });
            if (!string.IsNullOrEmpty(exact)) return exact;

            if (!string.IsNullOrEmpty(targetName))
            {
                string partial = dirs.FirstOrDefault(d =>
                {
                    string folder = Path.GetFileName(d);
                    return folder.IndexOf(targetName, StringComparison.OrdinalIgnoreCase) >= 0
                        || targetName.IndexOf(folder, StringComparison.OrdinalIgnoreCase) >= 0
                        || folder.IndexOf(targetSlug, StringComparison.OrdinalIgnoreCase) >= 0
                        || targetSlug.IndexOf(folder, StringComparison.OrdinalIgnoreCase) >= 0;
                });
                if (!string.IsNullOrEmpty(partial)) return partial;
            }

            if (!string.IsNullOrEmpty(targetTag))
            {
                string tagMatch = dirs.FirstOrDefault(d =>
                {
                    string folder = Path.GetFileName(d);
                    return folder.IndexOf(targetTag, StringComparison.OrdinalIgnoreCase) >= 0
                        || (!string.IsNullOrEmpty(targetTagSlug) && folder.IndexOf(targetTagSlug, StringComparison.OrdinalIgnoreCase) >= 0);
                });
                if (!string.IsNullOrEmpty(tagMatch)) return tagMatch;
            }

            return "";
        }

        public static Task<ExeCheckResult> VerifyAsync(string versionName, string versionTag, string exeName, IProgress<string> status, CancellationToken token)
        {
            return Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();
                ExeCheckResult result = new ExeCheckResult();

                string error = ValidateName(exeName);
                if (error != null)
                {
                    result.Message = error;
                    return result;
                }

                string wanted = (exeName ?? "").Trim();
                if (wanted.Length == 0)
                {
                    result.Ok = true;
                    result.Message = "No executable name set.";
                    return result;
                }

                status?.Report("Checking local folder...");

                string folder = ResolveLocalVersionFolder(versionName, versionTag);
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                {
                    result.Message = "No matching version folder found in " + VersionManager.RootFolder + ".";
                    return result;
                }

                List<string> files = Directory.GetFiles(folder, "*.exe", SearchOption.AllDirectories)
                    .Select(Path.GetFileName)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                result.Executables = files.Take(10).ToList();

                bool found = files.Any(n => string.Equals(n, wanted, StringComparison.OrdinalIgnoreCase));
                if (found)
                {
                    result.Ok = true;
                    result.Message = "'" + wanted + "' was found in '" + Path.GetFileName(folder) + "'.";
                }
                else
                {
                    result.Message = "'" + wanted + "' was not found in '" + Path.GetFileName(folder) + "'. " +
                        (result.Executables.Count > 0
                            ? "Executables inside: " + string.Join(", ", result.Executables) + "."
                            : "No .exe files found in this folder.");
                }

                return result;
            }, token);
        }
    }
}
