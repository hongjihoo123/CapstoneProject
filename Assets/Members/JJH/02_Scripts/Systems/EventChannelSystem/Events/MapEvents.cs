using Members.JJH._02_Scripts.Map;
using static Members.JJH._02_Scripts.Map.MapUI;

namespace Members.JJH._02_Scripts.Systems.EventChannelSystem.Events
{
    public static class MapEvents
    {
        public static readonly ToggleMapEvent ToggleMapEvent = new();
        public static readonly SelectRoomEvent SelectRoomEvent = new();
        public static readonly ChangeSceneEvent ChangeSceneEvent = new();
        public static readonly SceneLoadedEvent SceneLoadedEvent = new();
        public static readonly MapNameRequestedEvent MapNameRequestedEvent = new();
        public static readonly BossStageCompletedEvent BossStageCompletedEvent = new();
    }

    public class ToggleMapEvent : GameEvent { }

    public class BossStageCompletedEvent : GameEvent
    {
        public bool CanContinue { get; private set; }

        public BossStageCompletedEvent Init()
        {
            CanContinue = false;
            return this;
        }

        public void SetCanContinue(bool canContinue) => CanContinue = canContinue;
    }

    public class SelectRoomEvent : GameEvent
    {
        public MapChoiceUI Choice;
        public RoomOption RoomOption;

        public SelectRoomEvent Init(MapChoiceUI choice, RoomOption roomOption)
        {
            Choice = choice;
            RoomOption = roomOption;
            return this;
        }
    }

    public class MapNameRequestedEvent : GameEvent
    {
        public string SceneName { get; private set; }
        public string MapName { get; private set; }

        public MapNameRequestedEvent Init(string sceneName)
        {
            SceneName = sceneName;
            MapName = null;
            return this;
        }

        public void SetMapName(string mapName) => MapName = mapName;
    }

    public class ChangeSceneEvent : GameEvent
    {
        public string SceneName { get; private set; }

        public ChangeSceneEvent Init(string sceneName)
        {
            SceneName = sceneName;
            return this;
        }
    }

    public class SceneLoadedEvent : GameEvent
    {
        public string SceneName { get; private set; }

        public SceneLoadedEvent Init(string sceneName)
        {
            SceneName = sceneName;
            return this;
        }
    }
}
