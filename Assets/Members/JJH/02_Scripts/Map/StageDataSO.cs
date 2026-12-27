using System;
using UnityEngine;

namespace Members.JJH._02_Scripts.Map
{
    [Serializable]
    public struct RoomData
    {
        public string mapName;
        public string sceneName;
        public Sprite backgroundSprite;
        [Min(1)] public int weight;
    }

    [CreateAssetMenu(fileName = "Stage Data", menuName = "SO/Map/Stage Data", order = 0)]
    public sealed class StageDataSO : ScriptableObject
    {
        [Header("일반 방")]
        public RoomData[] normalRooms;

        [Header("엘리트 방")]
        public RoomData[] eliteRooms;

        [Header("강화 방")]
        public RoomData[] upgradeRooms;

        [Header("상점 방")]
        public RoomData[] shopRooms;

        [Header("보스 방")]
        public RoomData bossRoom;
    }
}