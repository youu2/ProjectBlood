using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectBlood
{
    public static class BloodAutomation
    {
        private static string[] Scenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        private static void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException("[PB] FAIL " + name);
            Debug.Log("[PB] PASS " + name);
        }

        private sealed class DeadTarget : IDamageable
        {
            public Room Room { get; set; }
            public GameObject GameObject => null;
            public float HitDamage => 0;
            public float CurrentHealth => 0;
            public float MaxHealth => 100;
            public void TakeDamage(float damage, Vector2 direction) => throw new InvalidOperationException("重复伤害");
        }

        [MenuItem("Tools/ProjectBlood/Run Combat Checks")]
        public static void Combat()
        {
            var bank = new BloodBank { MaxBloodAmount = 80, CurrentBloodAmount = 20 };
            bank.AddBlood(70);
            Check(bank.CurrentBloodAmount == 80, "blood cap");
            bank.RemoveBlood(30);
            Check(bank.CurrentBloodAmount == 50, "blood debit");
            bank.RemoveBlood(60);
            Check(bank.CurrentBloodAmount == 0, "blood floor");
            bank.AddBlood(15);
            Check(bank.CurrentBloodAmount == 15, "blood refill");
            Vector2 aim = Vector2.right * 2;
            Check(SpreadMath.GetUniformDirection(aim, 90, 0, 1) == aim, "single pellet");
            Check(SpreadMath.GetUniformDirection(aim, 0, 0, 3) == aim, "zero spread");
            for (int i = 0; i < 3; i++)
                Check(SpreadMath.GetUniformDirection(aim, 180, i, 3) == new[] { Vector2.down, Vector2.right, Vector2.up }[i] * 2, "fan " + i);
            var ctx = new InstantHitContext(.7f, true, default, 10);
            Check(!DamageResolver.Apply(new DeadTarget(), null, 10, ctx), "dead target");
            Check(!DamageResolver.Apply(null, null, 10, ctx), "absent target");
        }

        private static int Scan(GameObject root, string path, bool diagnostic)
        {
            int count = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (missing == 1 && diagnostic &&
                    ((path == "Assets/Scenes/InGame.unity" && t.name == "AnnihilationCore") ||
                     (path == "Assets/EnemiesPrefab/Enemy2.prefab" && t == root.transform && t.name == "Enemy2")))
                {
                    Debug.LogWarning($"[PB] Diagnostic only: {path} / {t.name} missing script");
                    continue;
                }
                if (missing > 0) Debug.LogError($"[PB] {path} / {t.name} missing scripts: {missing}", t);
                count += missing;
            }
            return count;
        }

        [MenuItem("Tools/ProjectBlood/Validate Project")]
        public static void Validate() => ValidateProject(false);

        private static void ValidateProject(bool diagnostic)
        {
            Combat();
            var scenes = Scenes;
            Check(scenes.FirstOrDefault() == "Assets/Scenes/GameStart.unity" && scenes.Contains("Assets/Scenes/InGame.unity"), "scene order");
            int missing = 0;
            foreach (string path in scenes)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
                bool opened = !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try { foreach (var root in scene.GetRootGameObjects()) missing += Scan(root, path, diagnostic); }
                finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            }
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".prefab") && !p.StartsWith("Assets/Plugins/") && !p.StartsWith("Assets/QFramework/")).ToArray();
            foreach (string path in paths) missing += Scan(AssetDatabase.LoadAssetAtPath<GameObject>(path), path, diagnostic);
            Check(missing == 0, $"scripts in {scenes.Length} scenes and {paths.Length} prefabs");
            foreach (string file in new[] { "FMODBanks/Master.bank", "FMODBanks/Master.strings.bank", "FMODBanks/Music.bank",
                "FMODBanks/SFX.bank", "AssetBundles/Windows/sfx", "AssetBundles/Windows/asset_bundle_config.bin" })
                Check(new FileInfo(Path.Combine(Application.streamingAssetsPath, file)).Length > 0, file);
            Debug.Log(diagnostic ? "[PB] DIAGNOSTIC ONLY" : "[PB] VALIDATED");
        }

        public static void BuildWindows() => Build(false);
        public static void DiagnosticWindows() => Build(true);

        private static void Build(bool diagnostic)
        {
            ValidateProject(diagnostic);
            string output = Environment.GetEnvironmentVariable("PB_OUTPUT");
            if (string.IsNullOrEmpty(output) || Directory.Exists(output)) throw new IOException("需要全新的构建目录");
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(Scenes, Path.Combine(output, "ProjectBlood.exe"),
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            Check(report.summary.result == BuildResult.Succeeded, "Windows x64");
            Debug.Log("[PB] BUILT " + report.summary.totalSize);
        }
    }
}
