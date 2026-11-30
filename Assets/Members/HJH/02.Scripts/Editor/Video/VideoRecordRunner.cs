using System;
using System.IO;
using System.Linq;
using Assets.Members.HJH._02.Scripts.Char.Character;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Members.HJH._02.Scripts.Editor.Video
{
    [InitializeOnLoad]
    public static class VideoRecordRunner
    {
        private const string KOrig = "HJH.Video.Orig";
        private const string KStart = "HJH.Video.Start";
        private const string KMax = "HJH.Video.Max";
        private const string KStopping = "HJH.Video.Stopping";
        private const string OutDir = "_Video/raw/auto";

        private static RecorderController _controller;

        static VideoRecordRunner()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += Tick;
        }

        private static string Clip => SessionState.GetString(VideoDirector.ClipKey, "");

        public static void Begin(string clip, string scene, float maxSeconds)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Result(clip, "ERR 플레이 중이라 녹화를 시작하지 않았습니다."); return; }
            if (EditorApplication.isCompiling) { Result(clip, "ERR 컴파일 중입니다."); return; }
            if (Clip != "") { Result(clip, "ERR 이미 녹화 중: " + Clip); return; }
            if (!File.Exists(scene)) { Result(clip, "ERR 씬 없음: " + scene); return; }

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isDirty) { Result(clip, "ERR 저장 안 된 씬이 있어 씬을 바꾸지 않았습니다."); return; }
            }

            var open = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Where(s => !string.IsNullOrEmpty(s.path)).ToList();
            Scene active = SceneManager.GetActiveScene();
            SessionState.SetString(KOrig, string.Join("|", open.OrderByDescending(s => s == active).Select(s => s.path)));

            Directory.CreateDirectory(OutDir);
            File.Delete(ResultPath(clip));
            SessionState.SetString(VideoDirector.ClipKey, clip);
            SessionState.SetString(VideoDirector.OutDirKey, OutDir);
            SessionState.SetFloat(KMax, maxSeconds);
            SessionState.SetBool(KStopping, false);

            if (active.path != scene)
                EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (Clip == "")
                return;

            if (change == PlayModeStateChange.EnteredPlayMode)
                StartRecording();
            else if (change == PlayModeStateChange.EnteredEditMode)
                Cleanup();
        }

        private static void StartRecording()
        {
            Application.runInBackground = true;
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = Clip;
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Custom,
                TargetBitRate = 40f,
            };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            movie.CaptureAudio = true;
            movie.OutputFile = Path.GetFullPath(Path.Combine(OutDir, Clip)).Replace('\\', '/');

            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRate = 60f;
            settings.CapFrameRate = true;

            _controller = new RecorderController(settings);
            _controller.PrepareRecording();
            bool ok = _controller.StartRecording();
            SessionState.SetFloat(KStart, (float)EditorApplication.timeSinceStartup);
            Debug.Log($"[VideoRecord] {Clip} 녹화 시작 {(ok ? "OK" : "실패")} → {movie.OutputFile}.mp4");
        }

        private static void Tick()
        {
            if (Clip == "" || !EditorApplication.isPlaying || SessionState.GetBool(KStopping, false))
                return;

            double elapsed = EditorApplication.timeSinceStartup - SessionState.GetFloat(KStart, (float)EditorApplication.timeSinceStartup);
            bool timeout = elapsed > SessionState.GetFloat(KMax, 600f);
            if (!VideoDirector.Finished && !timeout)
                return;

            SessionState.SetBool(KStopping, true);
            if (timeout)
                Debug.LogWarning($"[VideoRecord] {Clip} 제한 시간 초과로 멈춤");
            StopRecording();
            EditorApplication.ExitPlaymode();
        }

        private static void StopRecording()
        {
            if (_controller != null && _controller.IsRecording())
                _controller.StopRecording();
            _controller = null;
        }

        private static void Cleanup()
        {
            string clip = Clip;
            StopRecording();
            SessionState.SetString(VideoDirector.ClipKey, "");
            SessionState.SetBool(KStopping, false);

            string orig = SessionState.GetString(KOrig, "");
            SessionState.SetString(KOrig, "");
            bool dirty = Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty);
            if (orig != "" && !dirty)
            {
                string[] paths = orig.Split('|').Where(File.Exists).ToArray();
                for (int i = 0; i < paths.Length; i++)
                    EditorSceneManager.OpenScene(paths[i], i == 0 ? OpenSceneMode.Single : OpenSceneMode.Additive);
            }

            string mp4 = Path.Combine(OutDir, clip + ".mp4");
            Result(clip, File.Exists(mp4) ? $"OK {Path.GetFullPath(mp4)} {new FileInfo(mp4).Length}" : "ERR 영상 파일이 없습니다");
        }

        private static string ResultPath(string clip) => Path.Combine(OutDir, clip + "_result.txt");

        private static void Result(string clip, string line)
        {
            Directory.CreateDirectory(OutDir);
            File.WriteAllText(ResultPath(clip), line + "\n");
            Debug.Log("[VideoRecord] " + line);
        }
    }

    public static class VideoRecordMenu
    {
        private const string Normal = "Assets/Members/HJH/01.Scene/Map_L_Normal.unity";
        private const string Boss = "Assets/Members/JJH/01_Scene/Map_Boss.unity";

        [MenuItem("HJH/영상/녹화 - 전투·콤보·피니셔")]
        private static void Combat() => VideoRecordRunner.Begin("combat", Normal, 400f);

        [MenuItem("HJH/영상/녹화 - 원소 스킬 5종")]
        private static void Elements() => VideoRecordRunner.Begin("elements", Normal, 400f);

        [MenuItem("HJH/영상/녹화 - 보스전")]
        private static void BossFight() => VideoRecordRunner.Begin("boss", Boss, 600f);

        [MenuItem("HJH/영상/녹화 - 메뉴·캐릭터 선택·스킬 트리")]
        private static void Menus() => VideoRecordRunner.Begin("menus", "Assets/Members/HJH/01.Scene/MainMenu.unity", 300f);

        [MenuItem("HJH/영상/녹화 - 상점 콤보 바인딩")]
        private static void Shop() => VideoRecordRunner.Begin("shop", "Assets/Members/HJH/01.Scene/Map_Shop.unity", 300f);

        [MenuItem("HJH/영상/시험 - 씬 이동 체력 유지")]
        private static void HpCarry() => VideoRecordRunner.Begin("hpcarry", Normal, 120f);

        [MenuItem("HJH/영상/시험 - 보스 인트로")]
        private static void BossIntro() => VideoRecordRunner.Begin("bossintro", Boss, 120f);

        [MenuItem("HJH/영상/열린 씬 확인")]
        private static void OpenScenes()
        {
            var lines = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Select(s => $"{s.path} dirty={s.isDirty} loaded={s.isLoaded}");
            Directory.CreateDirectory("_Video/raw/auto");
            File.WriteAllLines("_Video/raw/auto/open_scenes.txt", lines);
        }

        [MenuItem("HJH/영상/시험 - 회복 재단")]
        private static void Heal() => VideoRecordRunner.Begin("heal", Normal, 120f);

        [MenuItem("HJH/영상/녹화 - 짧은 시험")]
        private static void Test() => VideoRecordRunner.Begin("test", Normal, 120f);
    }
}
