using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using SubTerra.App.Core;
using SubTerra.App.Save;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SubTerra.App.Editor.DataValidation
{
    /// <summary>Repeatable Windows x64 build profiles for the final MVP2 release gate.</summary>
    public static class PhasePWindowsBuildGate
    {
        public enum Profile
        {
            Development,
            Qa,
            Release
        }

        public readonly struct ProfileDefinition
        {
            public ProfileDefinition(Profile profile, string define, BuildOptions options)
            {
                Profile = profile;
                Define = define;
                Options = options;
            }

            public Profile Profile { get; }
            public string Define { get; }
            public BuildOptions Options { get; }
        }

        private static readonly string[] RequiredScenes =
        {
            "Assets/_Project/Scenes/Bootstrap/Bootstrap.unity",
            "Assets/_Project/Scenes/App/MainMenu.unity",
            "Assets/_Project/Scenes/App/SurfaceBase.unity",
            "Assets/_Project/Scenes/App/Mine_Demo_Integration.unity"
        };

        public static IReadOnlyList<string> WindowsScenes => RequiredScenes;

        public static ProfileDefinition GetProfile(Profile profile)
        {
            switch (profile)
            {
                case Profile.Development:
                    return new ProfileDefinition(
                        profile,
                        "SUBTERRA_BUILD_DEVELOPMENT",
                        BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.ConnectWithProfiler | BuildOptions.StrictMode);
                case Profile.Qa:
                    return new ProfileDefinition(
                        profile,
                        "SUBTERRA_BUILD_QA",
                        BuildOptions.Development | BuildOptions.ConnectWithProfiler | BuildOptions.StrictMode);
                case Profile.Release:
                    return new ProfileDefinition(
                        profile,
                        "SUBTERRA_BUILD_RELEASE",
                        BuildOptions.StrictMode);
                default:
                    throw new ArgumentOutOfRangeException(nameof(profile), profile, null);
            }
        }

        [MenuItem("SubTerra/Phase P/Build Windows/Development")]
        public static void BuildDevelopment() => Build(Profile.Development);

        [MenuItem("SubTerra/Phase P/Build Windows/QA")]
        public static void BuildQa() => Build(Profile.Qa);

        [MenuItem("SubTerra/Phase P/Build Windows/Release")]
        public static void BuildRelease() => Build(Profile.Release);

        public static void Build(Profile profile)
        {
            var errors = Validate(profile);
            if (errors.Count > 0)
            {
                throw new BuildFailedException("Phase P build gate blocked: " + string.Join(" | ", errors));
            }

            var definition = GetProfile(profile);
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var repositoryRoot = Directory.GetParent(projectRoot).FullName;
            var buildId = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            var packageRoot = Path.Combine(
                projectRoot,
                "Builds",
                "Windows-x64",
                definition.Profile.ToString(),
                buildId,
                "sub-terra");
            var buildDirectory = Directory.GetParent(packageRoot).FullName;
            if (Directory.Exists(buildDirectory))
                throw new BuildFailedException("Windows build ID already exists: " + buildId);

            Directory.CreateDirectory(packageRoot);

            var exePath = Path.Combine(packageRoot, "sub-terra.exe");
            var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            var git = ReadGitStatus(repositoryRoot);
            var report = BuildPlayer(profile, new BuildPlayerOptions
            {
                scenes = RequiredScenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = definition.Options,
                extraScriptingDefines = new[] { definition.Define }
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException("Windows build failed: " + report.summary.result);
            }

            if (profile == Profile.Release)
                WindowsReleaseToolFilter.VerifyAndRemoveStartupEntries(Path.Combine(packageRoot, "sub-terra_Data"));

            CopyReleaseDocument(repositoryRoot, "docs/MVP2_WINDOWS_QA.md", packageRoot, "README.txt");
            CopyReleaseDocument(repositoryRoot, "docs/CHANGELOG.md", packageRoot, "CHANGELOG.txt");
            Directory.CreateDirectory(Path.Combine(packageRoot, "Licenses"));
            foreach (var notice in Notices)
                CopyReleaseDocument(repositoryRoot, notice.Source, packageRoot, notice.Target);
            WriteManifest(packageRoot, definition, buildId, report, backend, git);

            var archivePath = Path.Combine(
                buildDirectory,
                "sub-terra-windows-x64-" + definition.Profile + "-" + buildId + ".zip");
            ZipFile.CreateFromDirectory(
                packageRoot,
                archivePath,
                System.IO.Compression.CompressionLevel.Optimal,
                false);
            VerifyNotices(repositoryRoot, archivePath);
            var hash = ComputeSha256(archivePath);
            File.WriteAllText(archivePath + ".sha256", hash);
            CheckPackage(repositoryRoot, archivePath, profile, buildId, hash);
        }

        private static BuildReport BuildPlayer(Profile profile, BuildPlayerOptions options)
        {
            if (profile != Profile.Release)
                return BuildPipeline.BuildPlayer(options);

            var plugin = AssetImporter.GetAtPath(WindowsReleaseToolFilter.VersionControlPlugin) as PluginImporter;
            plugin?.SetIncludeInBuildDelegate(_ => false);
            WindowsReleaseToolFilter.Active = true;
            try
            {
                return BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                WindowsReleaseToolFilter.Active = false;
                plugin?.SetIncludeInBuildDelegate(null);
            }
        }

        public static List<string> Validate(Profile profile)
        {
            var errors = new List<string>();
            var definition = GetProfile(profile);
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            if (RequiredScenes.Length != 4)
            {
                errors.Add("Release scene list must contain exactly Bootstrap, MainMenu, SurfaceBase, Mine_Demo_Integration.");
            }

            for (var index = 0; index < RequiredScenes.Length; index++)
            {
                if (!File.Exists(Path.Combine(projectRoot, RequiredScenes[index])))
                {
                    errors.Add("Missing build scene: " + RequiredScenes[index]);
                }
            }

            var hasDevelopment = (definition.Options & BuildOptions.Development) != 0;
            if (profile == Profile.Release && hasDevelopment)
            {
                errors.Add("Release profile must not enable Development Build.");
            }

            if (profile != Profile.Release && !hasDevelopment)
            {
                errors.Add("Development and QA profiles must enable Development Build.");
            }

            if (string.IsNullOrEmpty(definition.Define))
            {
                errors.Add("Build profile define is missing.");
            }

            return errors;
        }

        public static IReadOnlyList<(string Source, string Target)> Notices { get; } = new (string, string)[]
        {
            ("docs/NotoSansKR-OFL.txt", "Licenses/NotoSansKR-OFL.txt"),
            ("docs/PackagedNotices.txt", "ThirdPartyNotices.txt"),
            ("sub-terra/Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt", "Licenses/LiberationSans-OFL.txt"),
            ("sub-terra/Packages/com.unity.2d.animation/LICENSE.md", "Licenses/Unity2DAnimation-LICENSE.txt"),
            ("sub-terra/Packages/com.unity.2d.animation/Third Party Notices.md", "Licenses/Unity2DAnimation-ThirdPartyNotices.txt")
        };

        public static void VerifyNotices(string repositoryRoot, string archivePath)
        {
            using var archive = ZipFile.OpenRead(archivePath);
            foreach (var notice in Notices)
            {
                var source = Path.Combine(repositoryRoot, notice.Source);
                var entry = archive.GetEntry(notice.Target);
                if (entry == null || entry.Length == 0 || string.IsNullOrWhiteSpace(File.ReadAllText(source)))
                    throw new BuildFailedException("Missing or empty notice: " + notice.Target);

                using var stream = entry.Open();
                using var sha = SHA256.Create();
                var actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                if (!string.Equals(actual, ComputeSha256(source), StringComparison.OrdinalIgnoreCase))
                    throw new BuildFailedException("Notice differs from source: " + notice.Target);
            }
        }


        private static void CopyReleaseDocument(string projectRoot, string relativeSource, string packageRoot, string outputName)
        {
            var source = Path.Combine(projectRoot, relativeSource);
            if (!File.Exists(source))
            {
                throw new BuildFailedException("Release document missing: " + relativeSource);
            }

            File.Copy(source, Path.Combine(packageRoot, outputName), true);
        }

        private static void WriteManifest(
            string packageRoot,
            ProfileDefinition definition,
            string buildId,
            BuildReport report,
            ScriptingImplementation backend,
            (string commit, string state) git)
        {
            var manifest = new BuildManifest
            {
                productName = PlayerSettings.productName,
                gameVersion = PlayerSettings.bundleVersion,
                buildChannel = definition.Profile.ToString(),
                saveVersion = SaveVersions.Current,
                buildId = buildId,
                target = "Windows x64",
                totalSizeBytes = report.summary.totalSize,
                unityVersion = Application.unityVersion,
                unityRevision = ParseRevision(Application.unityVersion,
                    UnityEditorInternal.InternalEditorUtility.GetFullUnityVersion()),
                scriptingBackend = WindowsBackend(backend,
                    File.Exists(Path.Combine(packageRoot, "MonoBleedingEdge", "EmbedRuntime", "mono-2.0-bdwgc.dll")),
                    File.Exists(Path.Combine(packageRoot, "GameAssembly.dll"))),
                gitCommit = git.commit,
                gitWorktreeState = git.state
            };
            if (manifest.unityRevision == Unknown || manifest.scriptingBackend == Unknown || git.state != "clean")
            {
                Debug.LogWarning($"[SubTerra] Check package provenance: revision={manifest.unityRevision}, " +
                    $"backend={manifest.scriptingBackend}, worktree={git.state}.");
            }

            File.WriteAllText(
                Path.Combine(packageRoot, "BUILD_MANIFEST.json"),
                JsonUtility.ToJson(manifest, true));
        }

        private const string Unknown = "unknown";

        public static string ParseRevision(string version, string fullVersion)
        {
            if (string.IsNullOrWhiteSpace(version) || string.IsNullOrEmpty(fullVersion))
                return Unknown;

            var match = Regex.Match(fullVersion,
                @"\A" + Regex.Escape(version) + @" \(([0-9a-fA-F]{12,40})\)\z");
            return match.Success ? match.Groups[1].Value : Unknown;
        }

        public static string WindowsBackend(ScriptingImplementation configured, bool monoRuntime, bool gameAssembly)
        {
            if (monoRuntime && !gameAssembly && configured == ScriptingImplementation.Mono2x)
                return "Mono";
            if (gameAssembly && !monoRuntime && configured == ScriptingImplementation.IL2CPP)
                return "IL2CPP";

            return Unknown;
        }

        public static (string commit, string state) ParseGitStatus(string output)
        {
            // Porcelain v2 supplies HEAD and tracked/untracked changes in one invocation.
            using (var reader = new StringReader(output ?? string.Empty))
            {
                var oid = Regex.Match(reader.ReadLine() ?? string.Empty,
                    @"\A# branch\.oid ([0-9a-f]{40}|[0-9a-f]{64})\z");
                if (!oid.Success || !(reader.ReadLine() ?? string.Empty).StartsWith("# branch.head ", StringComparison.Ordinal))
                    return (Unknown, Unknown);

                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.StartsWith("# ", StringComparison.Ordinal))
                        continue;

                    if (line.Length >= 3 && line[1] == ' ' && "12u?".IndexOf(line[0]) >= 0)
                        return (oid.Groups[1].Value, "dirty");

                    return (Unknown, Unknown);
                }

                return (oid.Groups[1].Value, "clean");
            }
        }

        private static (string commit, string state) ReadGitStatus(string root)
        {
            var metadata = Path.Combine(root, ".git");
            if (!Directory.Exists(metadata) && !File.Exists(metadata))
                return (Unknown, Unknown);

            var start = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "git",
                Arguments = "--no-optional-locks status --porcelain=v2 --branch --no-ahead-behind --untracked-files=normal --ignore-submodules=none",
                WorkingDirectory = root,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            // An editor launched by a Git hook may inherit another worktree's index.
            foreach (var key in new[] { "GIT_DIR", "GIT_WORK_TREE", "GIT_INDEX_FILE", "GIT_COMMON_DIR" })
                start.EnvironmentVariables.Remove(key);

            try
            {
                using (var process = System.Diagnostics.Process.Start(start))
                {
                    if (process == null)
                        return (Unknown, Unknown);

                    var output = process.StandardOutput.ReadToEndAsync();
                    if (!process.WaitForExit(5000))
                    {
                        process.Kill();
                        return (Unknown, Unknown);
                    }

                    if (process.ExitCode == 0 && output.Wait(1000))
                        return ParseGitStatus(output.Result);
                }
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception ||
                ex is InvalidOperationException || ex is IOException || ex is AggregateException ||
                ex is UnauthorizedAccessException || ex is NotSupportedException)
            {
                return (Unknown, Unknown);
            }

            return (Unknown, Unknown);
        }

        [Serializable]
        private sealed class PackageCheck
        {
            public string buildId;
            public string buildChannel;
            public string archive;
            public string sha256;
            public string startedUtc;
            public string finishedUtc;
            public string status;
            public int exitCode = -1;
            public string stdout;
            public string stderr;
            public string diagnostic;
        }

        public static string PackageCheckStatus(int exitCode, string output, string error,
            Profile profile, string buildId, string sha256)
        {
            if (exitCode == 2)
                return "partial";
            if (exitCode != 0)
                return "failed";

            var expected = $"PASS {profile} {buildId} {sha256}";
            return string.IsNullOrWhiteSpace(error) && output?.TrimEnd('\r', '\n') == expected
                ? "passed" : "invalid-receipt";
        }

        private static void CheckPackage(string root, string archivePath, Profile profile, string buildId, string hash)
        {
            var check = new PackageCheck
            {
                buildId = buildId,
                buildChannel = profile.ToString(),
                archive = Path.GetFileName(archivePath),
                sha256 = hash,
                startedUtc = DateTime.UtcNow.ToString("O"),
                status = "unavailable"
            };
            try
            {
                RunPackageChecker(root, archivePath, profile, check);
            }
            catch (Exception ex)
            {
                if (check.status != "timeout")
                    check.status = "error";
                check.diagnostic = ex.GetType().Name + ": " + ex.Message;
            }

            check.finishedUtc = DateTime.UtcNow.ToString("O");
            var evidencePath = archivePath + ".check.json";
            // Never put evidence inside the checked ZIP or replace a prior receipt.
            using (var stream = new FileStream(evidencePath, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream))
                writer.Write(JsonUtility.ToJson(check, true));

            if (check.status != "passed")
            {
                var message = $"[SubTerra] Windows package check {check.status}. See {evidencePath}";
                if (profile != Profile.Development)
                    throw new BuildFailedException(message);

                Debug.LogWarning(message);
                return;
            }

            Debug.Log("[SubTerra] Phase P Windows package created: " + archivePath);
        }

        private static void RunPackageChecker(string root, string archivePath, Profile profile, PackageCheck check)
        {
            var script = Path.Combine(root, "tools", "check-windows-package.ps1");
            if (!File.Exists(script))
            {
                check.diagnostic = "Missing tools/check-windows-package.ps1";
                return;
            }

            var start = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "pwsh",
                WorkingDirectory = root,
                Arguments = $"-NoLogo -NoProfile -NonInteractive -File \"{script}\" -Zip \"{archivePath}\" -BuildReceipt",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var process = System.Diagnostics.Process.Start(start))
            {
                if (process == null)
                    throw new InvalidOperationException("Could not start pwsh.");

                var output = process.StandardOutput.ReadToEndAsync();
                var error = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(120000))
                {
                    check.status = "timeout";
                    check.diagnostic = "Checker exceeded 120 seconds.";
                    process.Kill();
                    return;
                }

                check.exitCode = process.ExitCode;
                if (!System.Threading.Tasks.Task.WaitAll(new System.Threading.Tasks.Task[] { output, error }, 5000))
                {
                    check.status = "timeout";
                    check.diagnostic = "Checker output did not close.";
                    return;
                }

                check.stdout = output.Result;
                check.stderr = error.Result;
                check.status = PackageCheckStatus(check.exitCode, check.stdout, check.stderr,
                    profile, check.buildId, check.sha256);
            }
        }

        private static string ComputeSha256(string filePath)
        {
            using (var hash = SHA256.Create())
            using (var stream = File.OpenRead(filePath))
            {
                return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        [Serializable]
        private sealed class BuildManifest
        {
            public string productName;
            public string gameVersion;
            public string buildChannel;
            public int saveVersion;
            public string buildId;
            public string target;
            public ulong totalSizeBytes;
            public string unityVersion;
            public string unityRevision;
            public string scriptingBackend;
            public string gitCommit;
            public string gitWorktreeState;
        }
    }
}
