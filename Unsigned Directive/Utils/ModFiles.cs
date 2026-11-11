using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace UnsignedDirective.Utils
{
    /// <summary>
    /// Finds files shipped in the mod folder, e.g. "images/Foo.png".
    /// </summary>
    internal static class ModFiles
    {
        /// <summary>
        /// Folder name under &lt;persistentDataPath&gt;\mods. Matches ModName in the csproj;
        /// rename one and rename the other.
        /// </summary>
        public const string ModFolderName = "UnsignedDirective";

        /// <summary>
        /// Absolute path of <paramref name="relativePath"/> inside the mod folder, or null if it isn't there.
        /// </summary>
        public static string? Find(string relativePath)
        {
            string normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);

            foreach (string directory in CandidateDirectories())
            {
                string candidate = Path.Combine(directory, normalized);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>
        /// Where the mod folder might be, best guess first.
        /// </summary>
        /// <remarks>
        /// Shapez Shifter loads mod assemblies from disk, so the first candidate is the one that gets used.
        /// The other two only matter if a future loader hands the DLL over as a byte[], which leaves
        /// Assembly.Location empty.
        /// </remarks>
        private static IEnumerable<string> CandidateDirectories()
        {
            Assembly assembly = typeof(ModFiles).Assembly;

            string? location = TryGet(() => assembly.Location);
            if (!string.IsNullOrEmpty(location))
            {
                yield return Path.GetDirectoryName(location)!;
            }

            string? codeBase = TryGet(() => new Uri(assembly.CodeBase).LocalPath);
            if (!string.IsNullOrEmpty(codeBase))
            {
                yield return Path.GetDirectoryName(codeBase)!;
            }

            string? persistent = TryGet(() => Application.persistentDataPath);
            if (!string.IsNullOrEmpty(persistent))
            {
                yield return Path.Combine(persistent, "mods", ModFolderName);
            }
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
