using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace UnsignedDirective.Utils
{
    internal static class ModFiles
    {
        private const string ModFolderName = "UnsignedDirective";

        public static string? Find(string relativePath)
        {
            var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);

            return CandidateDirectories().Select(directory => Path.Combine(directory, normalized))
                .FirstOrDefault(File.Exists);
        }

        private static IEnumerable<string> CandidateDirectories()
        {
            var assembly = typeof(ModFiles).Assembly;

            var location = TryGet(() => assembly.Location);
            if (!string.IsNullOrEmpty(location)) yield return Path.GetDirectoryName(location)!;

            var codeBase = TryGet(() => new Uri(assembly.CodeBase).LocalPath);
            if (!string.IsNullOrEmpty(codeBase)) yield return Path.GetDirectoryName(codeBase)!;

            var persistent = TryGet(() => Application.persistentDataPath);
            if (!string.IsNullOrEmpty(persistent)) yield return Path.Combine(persistent, "mods", ModFolderName);
        }

        private static string? TryGet(Func<string?> get)
        {
            try
            {
                return get();
            }
            catch
            {
                return null;
            }
        }
    }
}
