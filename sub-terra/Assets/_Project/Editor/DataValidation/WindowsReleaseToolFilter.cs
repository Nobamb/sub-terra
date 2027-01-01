using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace SubTerra.App.Editor.DataValidation
{
    internal sealed class WindowsReleaseToolFilter : IFilterBuildAssemblies
    {
        internal const string VersionControlPlugin =
            "Packages/com.unity.collab-proxy/Lib/Editor/TextMateSharp/Onigwrap/libonigwrap/win-x64/libonigwrap.dll";

        internal static bool Active { get; set; }

        public int callbackOrder => 0;

        public string[] OnFilterAssemblies(BuildOptions buildOptions, string[] assemblies)
        {
            if (!Active)
                return assemblies;

            return assemblies.Where(path => !IsAssistantAssembly(Path.GetFileName(path))).ToArray();
        }

        internal static void VerifyAndRemoveStartupEntries(string playerData)
        {
            foreach (var path in Directory.EnumerateFiles(playerData, "*.dll", SearchOption.AllDirectories))
            {
                var name = Path.GetFileName(path);
                if (IsAssistantAssembly(name) || string.Equals(name, "libonigwrap.dll", StringComparison.OrdinalIgnoreCase))
                    throw new BuildFailedException("Editor tool DLL remains in Windows Release: " + path);
            }

            var startupPath = Path.Combine(playerData, "RuntimeInitializeOnLoads.json");
            var startup = JObject.Parse(File.ReadAllText(startupPath));
            if (!(startup["root"] is JArray entries))
                throw new BuildFailedException("Unexpected Unity startup list in Windows Release: " + startupPath);

            var excluded = entries.Where(entry => IsAssistantAssembly((string)entry["assemblyName"] + ".dll")).ToArray();
            foreach (var entry in excluded)
                entry.Remove();

            if (excluded.Length > 0)
                File.WriteAllText(startupPath, startup.ToString());
        }

        private static bool IsAssistantAssembly(string name) =>
            string.Equals(name, "Unity.AI.MCP.Runtime.dll", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Unity.AI.Tracing.dll", StringComparison.OrdinalIgnoreCase);
    }
}
