using System;
using System.IO;
using System.IO.Compression;
using NUnit.Framework;
using SubTerra.App.RuntimeInfo;
using SubTerra.App.Editor.DataValidation;
using SubTerra.App.Save;
using UnityEditor;

namespace SubTerra.App.Tests.Readiness
{
    public sealed class PhasePWindowsBuildGateTests
    {
        [TestCase("valid")]
        [TestCase("missing")]
        [TestCase("empty")]
        [TestCase("changed")]
        public void WindowsNotices_VerifyPackagedOriginals(string scenario)
        {
            var repository = Directory.GetParent(UnityEngine.Application.dataPath).Parent.FullName;
            var zip = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
                {
                    foreach (var notice in PhasePWindowsBuildGate.Notices)
                    {
                        if (notice.Target == "ThirdPartyNotices.txt" && scenario != "valid")
                        {
                            if (scenario == "missing") continue;
                            using var writer = new StreamWriter(archive.CreateEntry(notice.Target).Open());
                            if (scenario == "changed") writer.Write("truncated");
                            continue;
                        }
                        archive.CreateEntryFromFile(Path.Combine(repository, notice.Source), notice.Target);
                    }
                }

                if (scenario == "valid")
                    PhasePWindowsBuildGate.VerifyNotices(repository, zip);
                else
                    Assert.Throws<UnityEditor.Build.BuildFailedException>(
                        () => PhasePWindowsBuildGate.VerifyNotices(repository, zip));
            }
            finally
            {
                File.Delete(zip);
            }
        }


        [Test]
        public void P_S01_ProfilesHaveDistinctDefinesAndExpectedDebugOptions()
        {
            var development = PhasePWindowsBuildGate.GetProfile(PhasePWindowsBuildGate.Profile.Development);
            var qa = PhasePWindowsBuildGate.GetProfile(PhasePWindowsBuildGate.Profile.Qa);
            var release = PhasePWindowsBuildGate.GetProfile(PhasePWindowsBuildGate.Profile.Release);

            Assert.That(development.Define, Is.EqualTo("SUBTERRA_BUILD_DEVELOPMENT"));
            Assert.That(qa.Define, Is.EqualTo("SUBTERRA_BUILD_QA"));
            Assert.That(release.Define, Is.EqualTo("SUBTERRA_BUILD_RELEASE"));
            Assert.That((development.Options & BuildOptions.Development) != 0, Is.True);
            Assert.That((qa.Options & BuildOptions.Development) != 0, Is.True);
            Assert.That((release.Options & BuildOptions.Development) == 0, Is.True);
            Assert.That((release.Options & BuildOptions.AllowDebugging) == 0, Is.True);
        }

        [Test]
        public void P_S02_WindowsSceneListExcludesSampleSceneAndPassesReleaseGate()
        {
            Assert.That(PhasePWindowsBuildGate.WindowsScenes, Does.Not.Contain("Assets/Scenes/SampleScene.unity"));
            Assert.That(PhasePWindowsBuildGate.WindowsScenes.Count, Is.EqualTo(4));
            Assert.That(
                PhasePWindowsBuildGate.Validate(PhasePWindowsBuildGate.Profile.Release),
                Is.Empty);
        }

        [TestCase(0, "PASS Qa id hash\r\n", "", "passed")]
        [TestCase(0, "PASS Release id hash", "", "invalid-receipt")]
        [TestCase(0, "PASS Qa other hash", "", "invalid-receipt")]
        [TestCase(0, "PASS Qa id stale", "", "invalid-receipt")]
        [TestCase(0, "PASS Qa id hash", "error", "invalid-receipt")]
        [TestCase(0, "", "", "invalid-receipt")]
        [TestCase(1, "PASS Qa id hash", "", "failed")]
        [TestCase(2, "PASS Qa id hash", "", "partial")]
        [TestCase(-1, null, null, "failed")]
        public void OnlyMatchingSuccessfulPackageReceiptPasses(int exitCode, string output, string error, string expected)
        {
            Assert.That(PhasePWindowsBuildGate.PackageCheckStatus(exitCode, output, error,
                PhasePWindowsBuildGate.Profile.Qa, "id", "hash"), Is.EqualTo(expected));
        }

        [Test]
        public void RunningEditorReportsARecognizableRevision()
        {
            var revision = PhasePWindowsBuildGate.ParseRevision(UnityEngine.Application.unityVersion,
                UnityEditorInternal.InternalEditorUtility.GetFullUnityVersion());
            Assert.That(revision, Is.Not.EqualTo("unknown"));
        }

        [TestCase("6000.5.4f1 (d550df8bd089)", "d550df8bd089")]
        [TestCase("6000.5.3f1 (d550df8bd089)", "unknown")]
        [TestCase("6000.5.4f1 (invalid)", "unknown")]
        [TestCase(null, "unknown")]
        public void RevisionMustBelongToRunningEditor(string fullVersion, string expected)
        {
            Assert.That(PhasePWindowsBuildGate.ParseRevision("6000.5.4f1", fullVersion), Is.EqualTo(expected));
        }

        [TestCase(ScriptingImplementation.Mono2x, true, false, "Mono")]
        [TestCase(ScriptingImplementation.IL2CPP, false, true, "IL2CPP")]
        [TestCase(ScriptingImplementation.Mono2x, false, true, "unknown")]
        [TestCase(ScriptingImplementation.IL2CPP, true, true, "unknown")]
        [TestCase(ScriptingImplementation.Mono2x, false, false, "unknown")]
        public void BackendRequiresMatchingWindowsRuntime(ScriptingImplementation setting,
            bool monoRuntime, bool gameAssembly, string expected)
        {
            Assert.That(PhasePWindowsBuildGate.WindowsBackend(setting, monoRuntime, gameAssembly),
                Is.EqualTo(expected));
        }

        [TestCase("", "clean")]
        [TestCase("1 .M N... changed.txt\n", "dirty")]
        [TestCase("? new.txt\n", "dirty")]
        [TestCase("u UU N... conflict.txt\n", "dirty")]
        public void GitStatusKeepsHeadSeparateFromWorktreeChanges(string changes, string expected)
        {
            var hash = new string('a', 40);
            var result = PhasePWindowsBuildGate.ParseGitStatus(
                "# branch.oid " + hash + "\r\n# branch.head (detached)\r\n" + changes);
            Assert.That(result.commit, Is.EqualTo(hash));
            Assert.That(result.state, Is.EqualTo(expected));
        }

        [TestCase(null)]
        [TestCase("# branch.oid (initial)\n# branch.head main\n")]
        [TestCase("# branch.oid abc123\n# branch.head main\n")]
        [TestCase("# branch.oid 0123456789012345678901234567890123456789\n")]
        public void MissingOrInvalidGitEvidenceNeverClaimsClean(string output)
        {
            var result = PhasePWindowsBuildGate.ParseGitStatus(output);
            Assert.That(result.commit, Is.EqualTo("unknown"));
            Assert.That(result.state, Is.EqualTo("unknown"));
        }

        [Test]
        public void P_S04_BuildVersionLabelIncludesChannelAndSaveVersion()
        {
            var label = BuildVersionInfo.Format("1.0.0");
            Assert.That(label, Does.Contain("Game 1.0.0"));
            Assert.That(label, Does.Contain("Build Editor"));
            Assert.That(label, Does.Contain("Save v" + SaveVersions.Current));
        }
    }
}
