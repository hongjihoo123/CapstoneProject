using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Members.KYR._01.Scripts.Save
{
    // 공용 저장소: 게임을 껐다 켜도 남아야 하는 데이터를 JSON 파일 하나(save.json)에 키별로 저장한다.
    //
    // 쓰는 법 (누구나 자기 키로):
    //   [Serializable] class TutorialSave { public bool done; }
    //   TutorialSave data = SaveSystem.Get("tutorial", new TutorialSave());   // 없으면 기본값
    //   data.done = true;
    //   SaveSystem.Set("tutorial", data);   // 메모리에 기록 (변경 표시)
    //   SaveSystem.Save();                  // 파일에 쓰기 (게임 종료 시에도 자동으로 씀)
    //
    // - 값은 JsonUtility로 저장된다: [Serializable] 클래스/구조체, int/float/string/bool, List 가능. Dictionary 불가.
    // - 키는 다른 사람과 겹치지 않게 짓는다 (예: "currency", "tutorial", "hjh.skilltree").
    // - 저장 직전에 최신 값을 넣고 싶으면 BeforeSave 이벤트에서 Set 하면 된다.
    // - 화면 설정/볼륨처럼 기기별 설정은 지금처럼 PlayerPrefs 에 두는 게 맞다.
    public static class SaveSystem
    {
        public const int CurrentVersion = 1;
        private const string FileName = "save.json";

        [Serializable]
        private sealed class SaveFile
        {
            public int version = CurrentVersion;
            public string savedAt;
            public List<Entry> entries = new List<Entry>();
        }

        [Serializable]
        private sealed class Entry
        {
            public string key;
            public string json;
        }

        // int/string 같은 기본형도 저장할 수 있게 항상 한 번 감싼다.
        [Serializable]
        private sealed class Box<T>
        {
            public T value;
        }

        private static readonly Dictionary<string, string> Data = new Dictionary<string, string>();
        private static bool _loaded;
        private static bool _dirty;
        private static bool _quitHooked;

        // 파일에 쓰기 직전. 각자 최신 값을 Set 할 기회.
        public static event Action BeforeSave;
        // 파일을 읽은 뒤 (처음 접근할 때 한 번, DeleteAll 후에도).
        public static event Action Loaded;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        private static string TempPath => FilePath + ".tmp";
        private static string BackupPath => FilePath + ".bak";

        public static bool IsDirty => _dirty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Data.Clear();
            _loaded = false;
            _dirty = false;
            _quitHooked = false;
            BeforeSave = null;
            Loaded = null;
        }

        // ---------- 읽기 / 쓰기 (메모리) ----------

        public static bool Has(string key)
        {
            EnsureLoaded();
            return !string.IsNullOrEmpty(key) && Data.ContainsKey(key);
        }

        public static T Get<T>(string key, T fallback = default)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(key) || !Data.TryGetValue(key, out string json))
                return fallback;

            try
            {
                Box<T> box = JsonUtility.FromJson<Box<T>>(json);
                return box != null ? box.value : fallback;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] '{key}' 을(를) 읽지 못해 기본값을 씁니다: {e.Message}");
                return fallback;
            }
        }

        public static void Set<T>(string key, T value)
        {
            if (string.IsNullOrEmpty(key))
            {
                Debug.LogError("[Save] 빈 키로는 저장할 수 없습니다.");
                return;
            }

            EnsureLoaded();
            string json = JsonUtility.ToJson(new Box<T> { value = value });
            if (Data.TryGetValue(key, out string old) && old == json)
                return;

            Data[key] = json;
            _dirty = true;
        }

        public static void Remove(string key)
        {
            EnsureLoaded();
            if (!string.IsNullOrEmpty(key) && Data.Remove(key))
                _dirty = true;
        }

        // ---------- 파일 ----------

        public static void Load()
        {
            Data.Clear();
            _loaded = true;
            _dirty = false;
            HookQuit();

            SaveFile file = ReadFile(FilePath) ?? ReadFile(BackupPath);
            if (file != null && file.entries != null)
            {
                if (file.version > CurrentVersion)
                    Debug.LogWarning($"[Save] 더 새 버전({file.version})의 저장 파일입니다. 아는 키만 읽습니다.");

                foreach (Entry entry in file.entries)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.key))
                        Data[entry.key] = entry.json;
                }
            }

            Loaded?.Invoke();
        }

        // 변경이 있을 때만 쓴다. force면 무조건 쓴다.
        public static void Save(bool force = false)
        {
            EnsureLoaded();
            BeforeSave?.Invoke();
            if (!_dirty && !force)
                return;

            var file = new SaveFile { savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") };
            foreach (KeyValuePair<string, string> pair in Data)
                file.entries.Add(new Entry { key = pair.Key, json = pair.Value });

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                // 쓰다가 꺼져도 기존 파일이 깨지지 않게: 임시 파일에 다 쓴 뒤 교체하고, 이전 파일은 .bak 으로 남긴다.
                File.WriteAllText(TempPath, JsonUtility.ToJson(file, true));
                if (File.Exists(FilePath))
                    File.Replace(TempPath, FilePath, BackupPath);
                else
                    File.Move(TempPath, FilePath);
                _dirty = false;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] 저장 실패: {e.Message}");
            }
        }

        // 저장 파일을 지우고 빈 상태로 다시 시작 (테스트/초기화용).
        public static void DeleteAll()
        {
            TryDelete(FilePath);
            TryDelete(BackupPath);
            TryDelete(TempPath);
            Load();
        }

        private static void EnsureLoaded()
        {
            if (!_loaded)
                Load();
        }

        private static SaveFile ReadFile(string path)
        {
            if (!File.Exists(path))
                return null;

            try
            {
                return JsonUtility.FromJson<SaveFile>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] '{Path.GetFileName(path)}' 을(를) 읽지 못했습니다: {e.Message}");
                return null;
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] '{Path.GetFileName(path)}' 삭제 실패: {e.Message}");
            }
        }

        private static void HookQuit()
        {
            if (_quitHooked)
                return;

            _quitHooked = true;
            Application.quitting += () => Save();
        }
    }
}
