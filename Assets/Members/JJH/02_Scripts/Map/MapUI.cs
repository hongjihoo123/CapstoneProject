
using Members.JJH._02_Scripts.Systems.EventChannelSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem.Events;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Members.JJH._02_Scripts.Map
{
    public class MapUI : MonoBehaviour
    {
        public enum RoomType
        {
            Normal,
            Elite,
            Upgrade,
            Shop,
            Boss
        }

        public struct RoomOption
        {
            public RoomType type;
            public RoomData data;
        }

        private const int NormalRoomCount = 6;
        private const int MinChoiceCount = 2;
        private const int MaxChoiceCount = 3;

        [Header("UI")]
        [SerializeField] private Transform choiceContent;
        [SerializeField] private CanvasGroup mapUICanvasGroup;
        [SerializeField] private Image[] progressSlots;

        [Header("Progress Outline")]
        [SerializeField] private Outline[] progressOutlines;
        [SerializeField] private Color currentOutlineColor;
        [SerializeField] private Vector2 outlineEffectDistance;

        [Header("Sprites")]
        [SerializeField] private Sprite[] progressSprites;

        [Header("Stages")]
        [SerializeField] private StageDataSO[] stages;

        [Header("Data")]
        [SerializeField] private EventChannelSO mapChannel;
        [SerializeField] private MapChoiceUI choicePrefab;

        public EventChannelSO MapChannel => mapChannel;

        private readonly List<MapChoiceUI> _choices = new();

        private int _currentRoomCount = 1;
        private int _stageIndex;

        private StageDataSO CurrentStage =>
            stages != null && _stageIndex >= 0 && _stageIndex < stages.Length
                ? stages[_stageIndex]
                : null;

        private bool _isMapVisible;
        private bool _choicesGenerated;
        private bool _bossEntered;
        private bool _bossCompleted;


        private void Awake()
        {
            GameObject root = transform.parent != null ? transform.parent.gameObject : gameObject;
            DontDestroyOnLoad(root);
        }

        private void OnEnable()
        {
            mapChannel.AddListener<ToggleMapEvent>(OnToggleMap);
            mapChannel.AddListener<SelectRoomEvent>(OnSelectRoom);
            mapChannel.AddListener<MapNameRequestedEvent>(OnMapNameRequested);
            mapChannel.AddListener<BossStageCompletedEvent>(OnBossStageCompleted);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            mapChannel.RemoveListener<ToggleMapEvent>(OnToggleMap);
            mapChannel.RemoveListener<SelectRoomEvent>(OnSelectRoom);
            mapChannel.RemoveListener<MapNameRequestedEvent>(OnMapNameRequested);
            mapChannel.RemoveListener<BossStageCompletedEvent>(OnBossStageCompleted);
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Start()
        {
            SetMapVisible(false);
            UpdateProgressUI();
        }

        private void OnToggleMap(ToggleMapEvent evt)
        {
            bool visible = !_isMapVisible;

            if (visible && _bossCompleted)
                CompleteBossStage();

            if (visible && !_choicesGenerated)
                GenerateChoices();

            SetMapVisible(visible);
        }

        private void OnSelectRoom(SelectRoomEvent evt)
        {
            SelectRoom(evt.Choice, evt.RoomOption);
        }

        private void OnMapNameRequested(MapNameRequestedEvent evt)
        {
            if (TryGetMapName(evt.SceneName, out string mapName))
                evt.SetMapName(mapName);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "MainMenu")
                ResetRun();
        }

        private void SetMapVisible(bool visible)
        {
            _isMapVisible = visible;
            mapUICanvasGroup.alpha = visible ? 1f : 0f;
            mapUICanvasGroup.interactable = visible;
            mapUICanvasGroup.blocksRaycasts = visible;
        }

        private void GenerateChoices()
        {
            ClearChoices();

            StageDataSO stage = CurrentStage;
            if (_bossEntered || stage == null)
            {
                if (stage == null)
                    Debug.LogError("현재 스테이지 데이터가 설정되지 않았습니다.", this);
                return;
            }

            if (_currentRoomCount >= NormalRoomCount)
            {
                if (string.IsNullOrWhiteSpace(stage.bossRoom.sceneName))
                {
                    Debug.LogError("보스 방의 Scene Name이 설정되지 않았습니다.", this);
                    return;
                }

                CreateChoice(ToOption(stage.bossRoom, RoomType.Boss));
                _choicesGenerated = true;
                return;
            }

            List<RoomOption> combatOptions = new();
            List<RoomOption> specialOptions = new();
            AddOptions(combatOptions, stage.normalRooms, RoomType.Normal);
            AddOptions(combatOptions, stage.eliteRooms, RoomType.Elite);
            AddOptions(specialOptions, stage.upgradeRooms, RoomType.Upgrade);
            AddOptions(specialOptions, stage.shopRooms, RoomType.Shop);

            if (combatOptions.Count == 0)
            {
                Debug.LogError($"{gameObject.name} : Normal 또는 Elite 방 설정이 필요합니다.", this);
                return;
            }

            int choiceCount = Random.Range(MinChoiceCount, MaxChoiceCount + 1);

            if (_currentRoomCount == NormalRoomCount - 1)
            {
                if (!TryGetRoomOption(specialOptions, RoomType.Shop, out RoomOption shopOption) ||
                    !TryGetRoomOption(specialOptions, RoomType.Upgrade, out RoomOption upgradeOption))
                {
                    Debug.LogError($"{gameObject.name} : Shop과 Upgrade 방 설정이 필요합니다.", this);
                    return;
                }

                CreateChoice(shopOption);
                CreateChoice(upgradeOption);

                if (choiceCount == 3)
                    CreateChoice(GetWeightedRandomOption(combatOptions));
            }
            else if (_currentRoomCount == 3)
            {
                if (specialOptions.Count == 0)
                {
                    Debug.LogError($"{gameObject.name} : Shop 또는 Upgrade 방 설정이 필요합니다.", this);
                    return;
                }

                CreateChoice(GetWeightedRandomOption(specialOptions));

                while (_choices.Count < choiceCount)
                    CreateChoice(GetWeightedRandomOption(combatOptions));
            }
            else
            {
                while (_choices.Count < choiceCount)
                    CreateChoice(GetWeightedRandomOption(combatOptions));
            }

            _choicesGenerated = _choices.Count > 0;
        }

        private RoomOption GetWeightedRandomOption(List<RoomOption> options)
        {
            int totalWeight = 0;

            foreach (RoomOption option in options)
                totalWeight += option.data.weight;

            int randomValue = Random.Range(0, totalWeight);

            foreach (RoomOption option in options)
            {
                randomValue -= option.data.weight;

                if (randomValue < 0)
                    return option;
            }

            return options[options.Count - 1];
        }

        private RoomOption ToOption(RoomData room, RoomType type) => new()
        {
            type = type,
            data = room
        };

        private void AddOptions(List<RoomOption> destination, RoomData[] rooms, RoomType type)
        {
            if (rooms == null)
                return;

            foreach (RoomData room in rooms)
            {
                if (room.weight > 0 && !string.IsNullOrWhiteSpace(room.sceneName))
                    destination.Add(ToOption(room, type));
            }
        }

        private bool TryGetRoomOption(List<RoomOption> roomOptions, RoomType type, out RoomOption selectedOption)
        {
            List<RoomOption> options = new();

            foreach (RoomOption option in roomOptions)
            {
                if (option.type == type && option.data.weight > 0)
                    options.Add(option);
            }

            if (options.Count == 0)
            {
                selectedOption = default;
                return false;
            }

            selectedOption = GetWeightedRandomOption(options);
            return true;
        }

        private void CreateChoice(RoomOption option)
        {
            MapChoiceUI choice = Instantiate(choicePrefab, choiceContent);
            choice.Initialize(option, GetRoomTypeName(option.type));
            _choices.Add(choice);
        }

        private string GetRoomTypeName(RoomType type)
        {
            return type switch
            {
                RoomType.Normal => "일반 전투",
                RoomType.Elite => "강한 적",
                RoomType.Upgrade => "강화",
                RoomType.Shop => "상점",
                RoomType.Boss => "보스",
                _ => string.Empty
            };
        }

        public void ResetRun()
        {
            _currentRoomCount = 1;
            _stageIndex = 0;
            _bossEntered = false;
            _bossCompleted = false;
            _choicesGenerated = false;

            ClearChoices();
            SetMapVisible(false);
            UpdateProgressUI();

            GenerateChoices();
        }

        private void ClearChoices()
        {
            foreach (MapChoiceUI choice in _choices)
            {
                if (choice != null)
                    Destroy(choice.gameObject);
            }

            _choices.Clear();
        }

        private void SelectRoom(MapChoiceUI choice, RoomOption option)
        {
            if (choice == null || !_choices.Contains(choice))
                return;

            if (_bossEntered)
                return;

            if (_currentRoomCount >= NormalRoomCount)
            {
                if (option.type != RoomType.Boss)
                    return;

                _bossEntered = true;
            }
            else
            {
                if (option.type == RoomType.Boss)
                    return;

                _currentRoomCount++;
            }

            UpdateProgressUI();
            _choicesGenerated = false;
            SetMapVisible(false);
            ClearChoices();

            if (string.IsNullOrWhiteSpace(option.data.sceneName))
            {
                Debug.LogError("선택한 방의 Scene Name이 설정되지 않았습니다.", this);
                return;
            }

            mapChannel.RaiseEvent(MapEvents.ChangeSceneEvent.Init(option.data.sceneName));
        }

        private void UpdateProgressUI()
        {
            if (progressSlots == null || progressSlots.Length < 7 ||
                progressSprites == null || progressSprites.Length < 3)
            {
                Debug.LogError($"{gameObject.name} : Progress Slots는 7개, Progress Sprites는 3개가 필요합니다.", this);
                return;
            }

            for (int i = 0; i < NormalRoomCount; i++)
            {
                progressSlots[i].sprite = progressSprites[i < _currentRoomCount ? 0 : 1];

                if (progressOutlines != null && i < progressOutlines.Length && progressOutlines[i] != null)
                {
                    progressOutlines[i].effectColor = currentOutlineColor;
                    progressOutlines[i].effectDistance = outlineEffectDistance;
                    progressOutlines[i].enabled = i == _currentRoomCount - 1;
                }
            }

            progressSlots[6].sprite = progressSprites[2];

            if (progressOutlines != null && progressOutlines.Length > 6 && progressOutlines[6] != null)
            {
                progressOutlines[6].effectColor = currentOutlineColor;
                progressOutlines[6].effectDistance = outlineEffectDistance;
                progressOutlines[6].enabled = _bossEntered;
            }
        }

        private void OnBossStageCompleted(BossStageCompletedEvent evt)
        {
            int nextStageIndex = _stageIndex + 1;
            bool canContinue = _bossEntered && stages != null &&
                nextStageIndex < stages.Length && stages[nextStageIndex] != null;

            if (canContinue)
                _bossCompleted = true;

            evt.SetCanContinue(canContinue);
        }

        private bool CompleteBossStage()
        {
            int nextStageIndex = _stageIndex + 1;
            if (!_bossCompleted || !_bossEntered || stages == null || nextStageIndex >= stages.Length || stages[nextStageIndex] == null)
                return false;

            _stageIndex = nextStageIndex;
            _currentRoomCount = 1;
            _bossEntered = false;
            _bossCompleted = false;
            _choicesGenerated = false;

            ClearChoices();
            UpdateProgressUI();
            SetMapVisible(false);
            return true;
        }

        private bool TryGetMapName(string sceneName, out string mapName)
        {
            StageDataSO stage = CurrentStage;
            if (stage != null)
            {
                if (TryFindTitle(stage.normalRooms, sceneName, out mapName) ||
                    TryFindTitle(stage.eliteRooms, sceneName, out mapName) ||
                    TryFindTitle(stage.upgradeRooms, sceneName, out mapName) ||
                    TryFindTitle(stage.shopRooms, sceneName, out mapName))
                    return true;

                if (stage.bossRoom.sceneName == sceneName)
                {
                    mapName = string.IsNullOrWhiteSpace(stage.bossRoom.mapName)
                        ? stage.bossRoom.sceneName : stage.bossRoom.mapName;
                    return true;
                }
            }

            mapName = null;
            return false;
        }

        private bool TryFindTitle(RoomData[] rooms, string sceneName, out string mapName)
        {
            if (rooms != null)
            {
                foreach (RoomData room in rooms)
                {
                    if (room.sceneName != sceneName)
                        continue;

                    mapName = string.IsNullOrWhiteSpace(room.mapName) ? room.sceneName : room.mapName;
                    return true;
                }
            }

            mapName = null;
            return false;
        }

    }
}
