using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectBlood
{
    [InitializeOnLoad]
    public static class BloodSmoke
    {
        private const string Key = "ProjectBlood.MenuSmoke";
        private static int readyFrames;

        static BloodSmoke()
        {
            if (SessionState.GetBool(Key, false)) Listen();
        }

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("仅允许独立批处理运行");
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            SessionState.SetBool(Key, true);
            SessionState.SetFloat(Key + ".start", (float)EditorApplication.timeSinceStartup);
            Listen();
            EditorApplication.EnterPlaymode();
        }

        private static void Listen()
        {
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                SessionState.SetBool(Key + ".error", true);
        }

        private static void Tick()
        {
            bool error = SessionState.GetBool(Key + ".error", false);
            bool timeout = EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + ".start", 0) > 90;
            if (!error && !timeout)
            {
                if (!EditorApplication.isPlaying || Time.frameCount < 5) return;
                var menu = UnityEngine.Object.FindObjectOfType<UIGameStartPanel>();
                if (!menu || !menu.isActiveAndEnabled || !menu.BtnStartGame || !menu.BtnContinueGame || !menu.BtnLegacyUpgrade) { readyFrames = 0; return; }
                readyFrames = readyFrames == 0 ? Time.frameCount : readyFrames;
                if (Time.frameCount - readyFrames < 10) return;
            }
            SessionState.EraseBool(Key);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            Debug.Log(error ? "[PB] ERROR in Play" : timeout ? "[PB] TIMEOUT" : "[PB] MENU READY");
            EditorApplication.Exit(error || timeout ? 1 : 0);
        }
    }
}
