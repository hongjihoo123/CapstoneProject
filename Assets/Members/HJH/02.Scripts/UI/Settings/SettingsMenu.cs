using System;
using Assets.Members.HJH._02.Scripts.Char.Audio;
using Assets.Members.HJH._02.Scripts.Char.Character;
using Assets.Members.HJH._02.Scripts.Settings;
using Members.KYR._01.Scripts.Currency;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class SettingsMenu : MonoBehaviour, IUiBake
    {
        [Serializable]
        public sealed class VolumeRow
        {
            public Slider slider;
            public TMP_Text value;
        }

        [SerializeField, Tooltip("끄면 ESC 로는 안 열림")] private bool openWithEscape = true;

        [Header("구워 둔 화면 (HJH/UI/설정 창 만들기)")]
        [SerializeField] private GameObject window;
        [SerializeField] private TMP_Text modeText;
        [SerializeField] private TMP_Text sizeText;
        [SerializeField] private TMP_Text vsyncText;
        [SerializeField] private TMP_Text fpsText;
        [SerializeField] private TMP_Text noticeText;
        [SerializeField] private VolumeRow master;
        [SerializeField] private VolumeRow effects;
        [SerializeField] private VolumeRow ambience;
        [SerializeField] private VolumeRow music;
        [SerializeField] private VolumeRow shake;

        [Header("메인 화면으로 (메인 화면 씬에서는 숨김)")]
        [SerializeField] private string menuScene = "MainMenu";
        [SerializeField] private GameObject exitButton;
        [SerializeField] private GameObject exitConfirm;

        [Header("진행 초기화 (메인 메뉴에서만 켬)")]
        [SerializeField, Tooltip("켜면 '진행 초기화' 버튼이 보인다. 인게임 설정 창에서는 꺼 둔다")] private bool allowWipe;
        [SerializeField] private GameObject wipeButton;
        [SerializeField, Tooltip("아래 버튼 줄 (왼쪽부터). 보이는 버튼만 가운데 정렬한다")] private RectTransform[] bottomButtons;

        private const float WipeConfirmSeconds = 3f;
        private const string WipeLabel = "진행 초기화";
        private const string WipeConfirmLabel = "정말 초기화?";
        private float _wipeArmedUntil = -1f;

        private static SettingsMenu _open;

        private DisplayOptions _pending;
        private float _timeScaleBefore = 1f;
        private CursorLockMode _lockBefore;
        private bool _blocked;

        public bool IsOpen => _open == this;

        private void Start()
        {
            window.SetActive(false);
            if (wipeButton != null)
                wipeButton.SetActive(allowWipe);
            LayoutBottomButtons();
        }

        private void Update()
        {
            // 초기화 확인 대기 시간이 지나면 버튼 글자를 되돌린다 (설정 창은 timeScale 0 이라 unscaled)
            if (_wipeArmedUntil > 0f && Time.unscaledTime > _wipeArmedUntil)
                DisarmWipe();

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
                return;

            if (IsOpen && exitConfirm != null && exitConfirm.activeSelf)
                CancelExit();
            else if (IsOpen)
                Close();
            else if (openWithEscape && !_blocked)
                Open();
        }

        private void LateUpdate()
        {
            _blocked = Time.timeScale <= 0f || UiFocusService.IsUiFocused;
        }

        public void Open()
        {
            if (_open != null)
                return;

            _open = this;
            _timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            _lockBefore = Cursor.lockState;
            HudUiKit.EnsureEventSystem();
            UiFocusService.Acquire(this);

            _pending = GameSettings.Current();
            window.SetActive(true);
            if (exitButton != null)
                exitButton.SetActive(SceneManager.GetActiveScene().name != menuScene);
            CancelExit();
            Load(master, SoundManager.GetMasterBusVolume());
            Load(effects, SoundManager.GetBusVolume(SoundBus.Sfx));
            Load(ambience, SoundManager.GetBusVolume(SoundBus.Ambience));
            Load(music, SoundManager.GetBusVolume(SoundBus.Music));
            Load(shake, GameSettings.ShakeStrength);
            Refresh(Application.isEditor ? "에디터에서는 화면 모드·해상도가 안 바뀝니다 (빌드에서 확인)" : string.Empty);
        }

        public void Close()
        {
            if (_open != this)
                return;

            _open = null;
            DisarmWipe();
            window.SetActive(false);
            Time.timeScale = _timeScaleBefore;
            UiFocusService.Release(this);
            Cursor.lockState = _lockBefore;
            CursorService.Refresh();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            PlayerPrefs.Save();
        }

        private void OnDisable() => Close();

        public void AskExit()
        {
            if (exitConfirm != null)
                exitConfirm.SetActive(true);
        }

        public void CancelExit()
        {
            if (exitConfirm != null)
                exitConfirm.SetActive(false);
        }

        public void ConfirmExit()
        {
            if (!IsOpen)
                return;

            Close();
            Time.timeScale = 1f;
            CharacterSelection.Clear();
            RunSoul.Reset();
            SceneManager.LoadScene(menuScene);
        }

        public void StepMode(int step)
        {
            _pending.Mode = (ScreenModeOption)Wrap((int)_pending.Mode + step, 3);
            Refresh(null);
        }

        public void StepSize(int step)
        {
            int index = Array.IndexOf(GameSettings.Sizes, _pending.Size);
            _pending.Size = GameSettings.Sizes[Wrap(index + step, GameSettings.Sizes.Length)];
            Refresh(null);
        }

        public void StepVSync(int step)
        {
            _pending.VSync = !_pending.VSync;
            Refresh(null);
        }

        public void StepFps(int step)
        {
            int index = Array.IndexOf(GameSettings.FpsCaps, _pending.FpsCap);
            _pending.FpsCap = GameSettings.FpsCaps[Wrap((index < 0 ? 1 : index) + step, GameSettings.FpsCaps.Length)];
            Refresh(null);
        }

        public void Apply()
        {
            GameSettings.SaveAndApply(_pending);
            Refresh("적용했습니다");
        }

        public void ResetToDefaults()
        {
            _pending = GameSettings.Defaults();
            master.slider.value = 1f;
            effects.slider.value = 1f;
            ambience.slider.value = 1f;
            music.slider.value = 1f;
            shake.slider.value = 1f;
            GameSettings.SaveAndApply(_pending);
            Refresh("기본값으로 되돌렸습니다");
        }

        // 진행 초기화: 한 번 누르면 확인 상태, WipeConfirmSeconds 안에 한 번 더 누르면 실행
        public void WipeProgress()
        {
            if (!allowWipe)
                return;

            if (_wipeArmedUntil < 0f)
            {
                _wipeArmedUntil = Time.unscaledTime + WipeConfirmSeconds;
                SetWipeLabel(WipeConfirmLabel);
                Refresh("한 번 더 누르면 영구 재화·스킬 트리 진행이 모두 지워집니다 (설정은 유지)");
                return;
            }

            DisarmWipe();
            global::Members.KYR._01.Scripts.Save.GameDataReset.WipeProgress();
            Refresh("진행을 초기화했습니다");
        }

        private void DisarmWipe()
        {
            if (_wipeArmedUntil < 0f)
                return;

            _wipeArmedUntil = -1f;
            SetWipeLabel(WipeLabel);
        }

        private void SetWipeLabel(string text)
        {
            if (wipeButton == null)
                return;

            TMP_Text label = wipeButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = text;
        }

        // 보이는 버튼만 가운데 정렬. 4개면 조금 좁힌다 (패널 폭 920).
        private void LayoutBottomButtons()
        {
            if (bottomButtons == null || bottomButtons.Length == 0)
                return;

            int count = 0;
            foreach (RectTransform button in bottomButtons)
            {
                if (button != null && button.gameObject.activeSelf)
                    count++;
            }

            if (count == 0)
                return;

            float step = count >= 4 ? 215f : 260f;
            float width = count >= 4 ? 195f : 220f;
            int index = 0;
            foreach (RectTransform button in bottomButtons)
            {
                if (button == null || !button.gameObject.activeSelf)
                    continue;

                float x = (index - (count - 1) * 0.5f) * step;
                button.anchoredPosition = new Vector2(x, button.anchoredPosition.y);
                button.sizeDelta = new Vector2(width, button.sizeDelta.y);
                index++;
            }
        }

        public void SetMaster(float value)
        {
            SoundManager.SetMasterBusVolume(value);
            Show(master, value);
        }

        public void SetEffects(float value)
        {
            SoundManager.SetBusVolume(SoundBus.Sfx, value);
            SoundManager.SetBusVolume(SoundBus.Enemy, value);
            SoundManager.SetBusVolume(SoundBus.Ui, value);
            Show(effects, value);
        }

        public void SetAmbience(float value)
        {
            SoundManager.SetBusVolume(SoundBus.Ambience, value);
            Show(ambience, value);
        }

        public void SetMusic(float value)
        {
            SoundManager.SetBusVolume(SoundBus.Music, value);
            Show(music, value);
        }

        public void SetShake(float value)
        {
            GameSettings.ShakeStrength = value;
            Show(shake, value);
        }

        private static void Load(VolumeRow row, float value)
        {
            row.slider.SetValueWithoutNotify(value);
            Show(row, value);
        }

        private static void Show(VolumeRow row, float value) => row.value.text = Mathf.RoundToInt(value * 100f) + "%";

        private void Refresh(string notice)
        {
            modeText.text = _pending.Mode switch
            {
                ScreenModeOption.Fullscreen => "전체 화면",
                ScreenModeOption.Windowed => "창 화면",
                _ => "전체 창 화면",
            };
            sizeText.text = $"{_pending.Size.x} x {_pending.Size.y}";
            vsyncText.text = _pending.VSync ? "켬" : "끔";
            fpsText.text = _pending.VSync ? "모니터에 맞춤" : _pending.FpsCap < 0 ? "제한 없음" : _pending.FpsCap + " FPS";
            noticeText.text = notice ?? "\"적용\" 을 눌러야 화면 설정이 바뀝니다";
        }

        private static int Wrap(int value, int count) => ((value % count) + count) % count;

        [ContextMenu("레이아웃 굽기 (자식 다시 만들기)")]
        public void BakeLayout()
        {
#if UNITY_EDITOR
            HudUiKit.ClearChildren(transform);

            var canvasGo = new GameObject("SettingsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            window = canvasGo;

            Image dim = HudUiKit.NewImage("Dim", canvasGo.transform, null, new Color(0f, 0.01f, 0.03f, 0.82f));
            HudUiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var middle = new Vector2(0.5f, 0.5f);
            Image panel = HudUiKit.NewImage("Panel", canvasGo.transform, HudUiKit.Load("Sod/plate"), Color.white, Image.Type.Sliced);
            HudUiKit.Place(panel.rectTransform, middle, Vector2.zero, new Vector2(920f, 938f));
            Transform root = panel.transform;
            var solid = new Color(0.04f, 0.07f, 0.13f, 1f);
            Image upper = HudUiKit.NewImage("Fill_Upper", root, null, solid);
            HudUiKit.Stretch(upper.rectTransform, 5f);
            upper.rectTransform.offsetMin = new Vector2(5f, 42f);
            Image lower = HudUiKit.NewImage("Fill_Lower", root, null, solid);
            lower.rectTransform.anchorMin = Vector2.zero;
            lower.rectTransform.anchorMax = new Vector2(1f, 0f);
            lower.rectTransform.pivot = new Vector2(0.5f, 0f);
            lower.rectTransform.offsetMin = new Vector2(5f, 5f);
            lower.rectTransform.offsetMax = new Vector2(-42f, 45f);

            Text(root, "Title", "설정", 44f, HudUiKit.Title, TextAlignmentOptions.MidlineLeft, 60f, -34f, 500f, 60f);

            Section(root, "화면", -108f);
            modeText = Stepper(root, "Mode", "화면 모드", -170f, StepMode);
            sizeText = Stepper(root, "Size", "해상도", -228f, StepSize);
            vsyncText = Stepper(root, "VSync", "수직동기화", -286f, StepVSync);
            fpsText = Stepper(root, "Fps", "프레임 제한", -344f, StepFps);
            shake = Volume(root, "Shake", "화면 흔들림", -402f, SetShake);
            noticeText = Text(root, "Notice", string.Empty, 18f, HudUiKit.Label, TextAlignmentOptions.Center, 0f, -466f, 920f, 28f);

            Section(root, "소리", -514f);
            master = Volume(root, "Master", "전체", -576f, SetMaster);
            effects = Volume(root, "Effects", "효과음", -634f, SetEffects);
            ambience = Volume(root, "Ambience", "환경음", -692f, SetAmbience);
            music = Volume(root, "Music", "배경음악", -750f, SetMusic);

            var bottom = new Vector2(0.5f, 0f);
            Button reset = Button(root, "Reset", "기본값", bottom, new Vector2(-260f, 40f), new Vector2(220f, 64f), 26f, ResetToDefaults);
            Button wipe = Button(root, "Wipe", WipeLabel, bottom, new Vector2(0f, 40f), new Vector2(220f, 64f), 24f, WipeProgress);
            Button apply = Button(root, "Apply", "적용", bottom, new Vector2(0f, 40f), new Vector2(220f, 64f), 28f, Apply);
            Button close = Button(root, "Close", "닫기 (ESC)", bottom, new Vector2(260f, 40f), new Vector2(220f, 64f), 26f, Close);
            wipeButton = wipe.gameObject;
            bottomButtons = new[] { (RectTransform)reset.transform, (RectTransform)wipe.transform, (RectTransform)apply.transform, (RectTransform)close.transform };
            wipeButton.SetActive(false);

            BakeExit();
            canvasGo.SetActive(false);
#endif
        }

        // 이미 구워 둔 화면을 다시 굽지 않고 '진행 초기화' 버튼만 '기본값' 옆에 추가한다 (손으로 고친 모양 유지).
        [ContextMenu("진행 초기화 버튼 추가 (다시 굽지 않음)")]
        public void AddWipeButton()
        {
#if UNITY_EDITOR
            if (wipeButton != null)
            {
                Debug.Log($"{name}: 진행 초기화 버튼이 이미 있습니다.", this);
                return;
            }

            Transform reset = window != null ? FindChild(window.transform, "Reset") : null;
            Transform apply = window != null ? FindChild(window.transform, "Apply") : null;
            Transform close = window != null ? FindChild(window.transform, "Close") : null;
            if (reset == null)
            {
                Debug.LogWarning($"{name}: '기본값'(Reset) 버튼을 찾지 못했습니다. 레이아웃 굽기를 쓰세요.", this);
                return;
            }

            UnityEditor.Undo.RecordObject(this, "진행 초기화 버튼 추가");
            GameObject wipe = Instantiate(reset.gameObject, reset.parent);
            wipe.name = "Wipe";
            wipe.transform.SetSiblingIndex(reset.GetSiblingIndex() + 1);
            UnityEditor.Undo.RegisterCreatedObjectUndo(wipe, "진행 초기화 버튼 추가");

            Button button = wipe.GetComponent<Button>();
            for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEditor.Events.UnityEventTools.RemovePersistentListener(button.onClick, i);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, WipeProgress);

            TMP_Text label = wipe.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = WipeLabel;
                label.fontSize = Mathf.Min(label.fontSize, 24f);
            }

            wipeButton = wipe;
            bottomButtons = new[] { reset as RectTransform, wipe.transform as RectTransform, apply as RectTransform, close as RectTransform };
            wipe.SetActive(false);
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"{name}: 진행 초기화 버튼을 추가했습니다. 메인 메뉴의 설정 창에서만 Allow Wipe 를 켜세요.", this);
#endif
        }

#if UNITY_EDITOR
        public bool AddShakeRow()
        {
            const float Row = 58f;
            var panel = (RectTransform)window.transform.Find("Panel");
            if (panel.Find("ShakeSlider") != null)
                return false;

            float top = ((RectTransform)panel.Find("FpsLabel")).anchoredPosition.y;
            foreach (RectTransform child in panel)
                if (child.anchorMin == new Vector2(0f, 1f) && child.anchorMax == child.anchorMin && child.anchoredPosition.y < top)
                    child.anchoredPosition += Vector2.down * Row;
            panel.sizeDelta += Vector2.up * Row;

            RectTransform Copy(string part)
            {
                var source = (RectTransform)panel.Find("Music" + part);
                RectTransform copy = Instantiate(source, panel);
                copy.name = "Shake" + part;
                copy.anchoredPosition = new Vector2(source.anchoredPosition.x, top - Row);
                return copy;
            }

            Copy("Label").GetComponent<TMP_Text>().text = "화면 흔들림";
            var slider = Copy("Slider").GetComponent<Slider>();
            for (int i = slider.onValueChanged.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEditor.Events.UnityEventTools.RemovePersistentListener(slider.onValueChanged, i);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(slider.onValueChanged, SetShake);
            var value = Copy("Value").GetComponent<TMP_Text>();
            value.text = "100%";
            shake = new VolumeRow { slider = slider, value = value };
            return true;
        }
#endif

        private static Transform FindChild(Transform root, string childName)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == childName)
                    return child;
            }

            return null;
        }

#if UNITY_EDITOR
        public void BakeExit()
        {
            Transform root = window.transform.Find("Panel");
            DestroyChild(root, "ToMenu");
            DestroyChild(window.transform, "ExitConfirm");

            var corner = new Vector2(1f, 1f);
            Button open = NewButton(root, "ToMenu", "메인 화면으로", corner, new Vector2(-30f, -32f), new Vector2(210f, 52f), corner, 24f);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(open.onClick, AskExit);
            exitButton = open.gameObject;

            Image dim = HudUiKit.NewImage("ExitConfirm", window.transform, null, new Color(0f, 0.01f, 0.03f, 0.82f));
            HudUiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            exitConfirm = dim.gameObject;

            var middle = new Vector2(0.5f, 0.5f);
            Image box = HudUiKit.NewImage("Box", dim.transform, HudUiKit.Load("Sod/plate"), Color.white, Image.Type.Sliced);
            HudUiKit.Place(box.rectTransform, middle, Vector2.zero, new Vector2(680f, 320f));

            Text(box.transform, "Question", "메인 화면으로 나갈까요?", 36f, HudUiKit.Title, TextAlignmentOptions.Center, 0f, -48f, 680f, 52f);
            Text(box.transform, "Warning", "지금까지의 진행 상황은 저장되지 않습니다.", 24f, new Color(0.93f, 0.5f, 0.42f, 1f), TextAlignmentOptions.Center, 0f, -124f, 680f, 36f);

            var bottom = new Vector2(0.5f, 0f);
            Button(box.transform, "Leave", "나가기", bottom, new Vector2(-130f, 40f), new Vector2(220f, 64f), 28f, ConfirmExit);
            Button(box.transform, "Cancel", "취소", bottom, new Vector2(130f, 40f), new Vector2(220f, 64f), 28f, CancelExit);
            exitConfirm.SetActive(false);
        }

        private static void DestroyChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
                DestroyImmediate(child.gameObject);
        }

        private static TMP_Text Text(Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align, float x, float y, float width, float height)
        {
            TMP_Text label = HudUiKit.NewText(name, parent, text, size, color, align);
            HudUiKit.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(x, y), new Vector2(width, height));
            return label;
        }

        private static void Section(Transform root, string title, float y)
        {
            TMP_Text head = Text(root, title, title, 24f, new Color(0.62f, 0.88f, 1f, 1f), TextAlignmentOptions.MidlineLeft, 60f, y, 300f, 40f);
            head.characterSpacing = 8f;
            Image line = HudUiKit.NewImage(title + "Line", root, null, new Color(0.37f, 0.72f, 1f, 0.4f));
            HudUiKit.Place(line.rectTransform, new Vector2(0f, 1f), new Vector2(60f, y - 42f), new Vector2(800f, 1f));
        }

        private static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size,
            float fontSize, UnityEngine.Events.UnityAction action)
        {
            Button button = NewButton(parent, name, label, anchor, pos, size, anchor, fontSize);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);
            return button;
        }

        private static Button NewButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size,
            Vector2 pivot, float fontSize)
        {
            Image back = HudUiKit.NewImage(name, parent, null, new Color(0.07f, 0.13f, 0.23f, 1f));
            HudUiKit.Place(back.rectTransform, anchor, pos, size, pivot);
            back.raycastTarget = true;
            var edge = back.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.37f, 0.72f, 1f, 0.55f);
            edge.effectDistance = new Vector2(1f, -1f);
            TMP_Text text = HudUiKit.NewText("Label", back.transform, label, fontSize, HudUiKit.Title, TextAlignmentOptions.Center);
            HudUiKit.Stretch(text.rectTransform);

            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.8f, 1.15f, 1.3f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.6f, 0.75f, 0.9f, 1f);
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            return button;
        }

        private static TMP_Text Stepper(Transform root, string name, string label, float y, UnityEngine.Events.UnityAction<int> step)
        {
            Text(root, name + "Label", label, 26f, HudUiKit.Label, TextAlignmentOptions.MidlineLeft, 60f, y, 280f, 48f);
            var topLeft = new Vector2(0f, 1f);
            Button prev = NewButton(root, name + "Prev", "<", topLeft, new Vector2(400f, y), new Vector2(60f, 48f), topLeft, 28f);
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(prev.onClick, step, -1);
            TMP_Text value = Text(root, name + "Value", "-", 26f, HudUiKit.Value, TextAlignmentOptions.Center, 470f, y, 320f, 48f);
            Button next = NewButton(root, name + "Next", ">", topLeft, new Vector2(800f, y), new Vector2(60f, 48f), topLeft, 28f);
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(next.onClick, step, 1);
            return value;
        }

        private static VolumeRow Volume(Transform root, string name, string label, float y, UnityEngine.Events.UnityAction<float> changed)
        {
            Text(root, name + "Label", label, 26f, HudUiKit.Label, TextAlignmentOptions.MidlineLeft, 60f, y, 280f, 48f);

            RectTransform area = HudUiKit.NewRect(name + "Slider", root);
            HudUiKit.Place(area, new Vector2(0f, 1f), new Vector2(400f, y), new Vector2(360f, 48f));
            var hit = area.gameObject.AddComponent<Image>();
            hit.color = Color.clear;

            Image back = HudUiKit.NewImage("Background", area, null, new Color(0.37f, 0.72f, 1f, 0.25f));
            Band(back.rectTransform, 4f);

            RectTransform fillArea = HudUiKit.NewRect("FillArea", area);
            Band(fillArea, 4f);
            Image fill = HudUiKit.NewImage("Fill", fillArea, null, new Color(0.62f, 0.88f, 1f, 1f));
            HudUiKit.Stretch(fill.rectTransform);

            RectTransform handleArea = HudUiKit.NewRect("HandleArea", area);
            Band(handleArea, 32f);
            Image handle = HudUiKit.NewImage("Handle", handleArea, null, new Color(0.88f, 0.96f, 1f, 1f));
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(8f, -8f);

            var slider = area.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            var navigation = slider.navigation;
            navigation.mode = Navigation.Mode.None;
            slider.navigation = navigation;
            slider.SetValueWithoutNotify(1f);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(slider.onValueChanged, changed);

            TMP_Text value = Text(root, name + "Value", "100%", 24f, HudUiKit.Value, TextAlignmentOptions.MidlineRight, 770f, y, 90f, 48f);
            return new VolumeRow { slider = slider, value = value };
        }

        private static void Band(RectTransform rect, float height)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(0f, -height * 0.5f);
            rect.offsetMax = new Vector2(0f, height * 0.5f);
        }
#endif
    }
}
