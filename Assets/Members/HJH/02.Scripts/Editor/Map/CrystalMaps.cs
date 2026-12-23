using UnityEditor;
using UnityEngine;

namespace HJH.EditorTools.Map
{
    public static class CrystalMaps
    {
        private static Vector2 V(float x, float y) => new Vector2(x, y);

        [MenuItem("HJH/맵/2테마/A맵 (한쪽 배불뚝) 만들기")] private static void MenuA() => new CrystalMapBuild(A()).Run();
        [MenuItem("HJH/맵/2테마/B맵 (번개 균열) 만들기")] private static void MenuB() => new CrystalMapBuild(B()).Run();
        [MenuItem("HJH/맵/2테마/C맵 (쌍뿔 초승달) 만들기")] private static void MenuC() => new CrystalMapBuild(C()).Run();
        [MenuItem("HJH/맵/2테마/D맵 (서양배) 만들기")] private static void MenuD() => new CrystalMapBuild(D()).Run();
        [MenuItem("HJH/맵/2테마/E맵 (지하수 협곡) 만들기")] private static void MenuE() => new CrystalMapBuild(E()).Run();
        [MenuItem("HJH/맵/2테마/F맵 (심연 다리) 만들기")] private static void MenuF() => new CrystalMapBuild(F()).Run();

        [MenuItem("HJH/맵/2테마/B~F맵 전부 만들기")]
        private static void MenuAll()
        {
            foreach (var spec in new[] { B(), C(), D(), E(), F() })
                if (!new CrystalMapBuild(spec).Run()) return;
        }

        [MenuItem("HJH/맵/2테마/무드 전체 적용 (A~F, 재생성 없이)")]
        private static void MenuMoodAll()
        {
            foreach (var spec in new[] { A(), B(), C(), D(), E(), F() })
                if (!CrystalMood.ApplyToScene(spec)) return;
        }

        public static CrystalMapSpec A()
        {
            var neck = new[] { V(46, 44), V(56, 52), V(66, 56), V(76, 62), V(86, 70) };
            var crackDir = V(10, 4).normalized;
            return new CrystalMapSpec
            {
                Id = "A", Seed = 20261220,
                Shapes = new MapShape[]
                {
                    new EllipseShape(V(32, 34), V(22, 19)), new CircleShape(V(10, 40), 7.5f),
                    new BoxShape(V(29.5f, 6.5f), V(34.5f, 18f), 1.5f, 2.5f),
                    new PathShape(neck, new[] { 6.5f, 6f, 5.5f, 5.5f, 5.5f }), new CircleShape(V(88, 73), 9.5f)
                },
                Holes = new[] { MapHole.Box(V(65.5f, 56), crackDir, 3.4f, 12f) },
                Bridges = new[] { new MapBridge(V(65.5f, 56), crackDir, 5.2f) },
                BackLines = new[] { (V(46, 44), V(86, 70) + V(10, 8).normalized * 15f) },
                Start = V(32, 9), Portal = V(91.5f, 76.5f), PortalFace = V(-0.7f, -0.7f), Altar = V(95, 72), EndCrystal = V(95.5f, 79.5f),
                Cover = new[] { V(28, 35.7f), V(38.9f, 30.6f) },
                Lamps = new[] { V(29.3f, 10.5f), V(34.7f, 10.5f) },
                Mines = new[] { new MapMine(V(10, 40), V(-0.55f, 0.83f), V(24, 34)) },
                Extras = new[] { new MapProp("Mine_Crate", V(29, 14.5f), 20), new MapProp("Mine_Barrel", V(35.3f, 15), 70) },
                Spawners = new[]
                {
                    new MapSpawner("TestEnemySpawner_Belly", V(32, 34), 7, 13f, V(22, 40), V(42, 42), V(38, 24), V(24, 26), V(31, 45), V(45, 33), V(19, 32)),
                    new MapSpawner("TestEnemySpawner_Neck", V(74, 61), 4, 9f, V(72, 63), V(76, 59), V(79, 64), V(73, 58)),
                    new MapSpawner("TestEnemySpawner_End", V(87, 72), 6, 10f, V(82, 77), V(92, 68), V(85, 67), V(91, 79), V(81, 71), V(94, 74))
                },
                Shrines = new[] { (V(10.5f, 36.5f), V(1, 0.3f)), (V(55.5f, 55.6f), V(0.4f, -1)), (V(82.5f, 76.5f), V(0.6f, -0.8f)) },
                Motes = new[] { new Vector3(28, 2, 32), new Vector3(12, 2, 40), new Vector3(58, 2, 53), new Vector3(86, 2, 72) },
                Fills = new[] { new Vector3(26, 8, 30), new Vector3(42, 8, 42), new Vector3(66, 8, 57), new Vector3(86, 8, 70) }
            };
        }

        public static CrystalMapSpec B()
        {
            var path = new[] { V(12, 9), V(30, 25), V(44, 28), V(40, 40), V(60, 52), V(82, 63), V(93, 71) };
            var crackDir = (V(60, 52) - V(40, 40)).normalized;
            return new CrystalMapSpec
            {
                Id = "B", Seed = 20261221, Route = path,
                Shapes = new MapShape[]
                {
                    new CircleShape(V(12, 9), 6.5f), new PathShape(path, new[] { 4.5f, 5f, 4.5f, 4.5f, 5f, 5f, 5f }),
                    new CircleShape(V(35, 25), 10f), new CircleShape(V(61, 52), 11f), new CircleShape(V(92, 71), 9f)
                },
                Holes = new[]
                {
                    MapHole.Box(V(48, 44.8f), crackDir, 3.2f, 10f),
                    MapHole.Box(V(57.5f, 54.5f), V(1, -0.55f), 4.2f, 1.1f),
                    MapHole.Box(V(65.2f, 50.3f), V(1, -1.7f), 3.4f, 1.1f)
                },
                Bridges = new[] { new MapBridge(V(48, 44.8f), crackDir, 5f) },
                Start = V(12, 8), Portal = V(94, 73), PortalFace = V(-0.7f, -0.7f), Altar = V(89, 76), EndCrystal = V(97.5f, 76.5f),
                Cover = new[] { V(32, 28), V(39, 21) },
                Lamps = new[] { V(9, 11.5f), V(15, 6) },
                Mines = new[] { new MapMine(V(58, 57), V(-0.3f, 1), V(52, 50)) },
                Extras = new[] { new MapProp("Mine_Crate", V(15.5f, 12), 30), new MapProp("Mine_Barrel", V(8.5f, 6.5f), 80) },
                Spawners = new[]
                {
                    new MapSpawner("TestEnemySpawner_Pocket1", V(35, 25), 6, 12f, V(30, 28), V(40, 28), V(36, 19), V(29, 22), V(42, 24), V(34, 32)),
                    new MapSpawner("TestEnemySpawner_Pocket2", V(61, 52), 7, 12f, V(55, 57), V(66, 57), V(69, 48), V(56, 47), V(61, 61), V(70, 53), V(52, 51)),
                    new MapSpawner("TestEnemySpawner_End", V(91, 70), 5, 9f, V(87, 74), V(96, 68), V(90, 65), V(95, 74), V(85, 69))
                },
                Shrines = new[] { (V(28, 30), V(0.7f, -0.7f)), (V(41, 37), V(0.5f, -0.8f)), (V(87, 73), V(0.7f, -0.5f)) },
                Cracks = 14, Veins = 14,
                Motes = new[] { new Vector3(14, 2, 10), new Vector3(35, 2, 25), new Vector3(61, 2, 52), new Vector3(90, 2, 70) },
                Fills = new[] { new Vector3(14, 8, 10), new Vector3(35, 8, 26), new Vector3(60, 8, 52), new Vector3(90, 8, 70) }
            };
        }

        public static CrystalMapSpec C()
        {
            var crescent = new SubtractShape(new EllipseShape(V(28, 40), V(24, 32)), new CircleShape(V(44, 42), 24f));
            return new CrystalMapSpec
            {
                Id = "C", Seed = 20261222, Route = new[] { V(20, 14), V(14, 40), V(28, 66) },
                FarDir = V(-0.6f, 1f),
                Shapes = new MapShape[]
                {
                    crescent,
                    new PathShape(new[] { V(38, 13), V(56, 14), V(68, 19), V(74, 25) }, new[] { 6.5f, 5.5f, 4f, 2.5f }),
                    new PathShape(new[] { V(36, 66), V(46, 64), V(52, 59) }, new[] { 5.5f, 4f, 2.5f })
                },
                Start = V(20, 14), Portal = V(28, 66), PortalFace = V(0.2f, -1f), Altar = V(36, 65), EndCrystal = V(23, 71),
                Cover = new[] { V(12, 36), V(17, 47) },
                Lamps = new[] { V(17, 11), V(23, 11) },
                Mines = new[] { new MapMine(V(12, 52), V(-1, 0.4f), V(20, 46)) },
                Extras = new[] { new MapProp("Mine_Crate", V(66, 19), 25), new MapProp("Mine_Barrel", V(68, 21), 70), new MapProp("Mine_OrePile", V(64, 17.5f), 0, 1.2f) },
                Spawners = new[]
                {
                    new MapSpawner("TestEnemySpawner_Low", V(31, 24), 5, 6f, V(27, 26), V(34, 21), V(37, 25), V(29, 21), V(32, 28)),
                    new MapSpawner("TestEnemySpawner_Back", V(13, 42), 7, 12f, V(10, 36), V(16, 40), V(9, 46), V(14, 50), V(18, 34), V(8, 41), V(16, 45)),
                    new MapSpawner("TestEnemySpawner_Top", V(28, 62), 5, 9f, V(22, 62), V(34, 60), V(30, 66), V(24, 66), V(38, 64))
                },
                Shrines = new[] { (V(66, 20), V(-1, 0)), (V(9, 40), V(1, 0)), (V(35, 61), V(-0.6f, -0.8f)) },
                Motes = new[] { new Vector3(24, 2, 18), new Vector3(12, 2, 40), new Vector3(26, 2, 62), new Vector3(60, 2, 16) },
                Fills = new[] { new Vector3(24, 8, 18), new Vector3(12, 8, 40), new Vector3(26, 8, 62), new Vector3(58, 8, 16) }
            };
        }

        public static CrystalMapSpec D()
        {
            return new CrystalMapSpec
            {
                Id = "D", Seed = 20261223, Route = new[] { V(14, 8), V(28, 26), V(40, 40), V(54, 50) },
                Shapes = new MapShape[]
                {
                    new CircleShape(V(14, 8), 5.5f), new PathShape(new[] { V(14, 8), V(22, 18), V(28, 26) }, new[] { 4f, 4.5f, 6f }),
                    new EllipseShape(V(40, 40), V(22, 17)), new CircleShape(V(20, 38), 9f)
                },
                Holes = new[] { MapHole.Round(V(47, 32), 5f, true) },
                Start = V(14, 7), Portal = V(54, 50), PortalFace = V(-0.6f, -0.8f), Altar = V(47, 53), EndCrystal = V(59, 55),
                Cover = new[] { V(32, 37), V(38, 47) },
                Lamps = new[] { V(11, 10), V(17, 5.5f) },
                Mines = new[] { new MapMine(V(20, 40), V(-0.4f, 1), V(30, 35)) },
                Extras = new[] { new MapProp("Mine_Crate", V(17, 11), 15), new MapProp("Mine_Barrel", V(42, 26.5f), 50), new MapProp("Mine_OrePile", V(53, 30), 0, 1.1f) },
                Spawners = new[]
                {
                    new MapSpawner("TestEnemySpawner_Entry", V(25, 23), 3, 8f, V(23, 21), V(28, 27), V(26, 20)),
                    new MapSpawner("TestEnemySpawner_Room", V(38, 40), 8, 12f, V(30, 40), V(36, 48), V(46, 46), V(52, 40), V(40, 30), V(32, 32), V(44, 52), V(27, 46)),
                    new MapSpawner("TestEnemySpawner_End", V(52, 47), 4, 8f, V(50, 50), V(56, 46), V(52, 54), V(57, 50))
                },
                Shrines = new[] { (V(22, 35), V(1, 0.2f)), (V(43, 39), V(0.6f, -0.8f)), (V(50, 47), V(0.7f, 0.7f)) },
                Motes = new[] { new Vector3(16, 2, 10), new Vector3(24, 2, 38), new Vector3(40, 2, 40), new Vector3(47, 1, 32), new Vector3(54, 2, 50) },
                Fills = new[] { new Vector3(16, 8, 10), new Vector3(28, 8, 34), new Vector3(42, 8, 42), new Vector3(54, 8, 50) }
            };
        }

        public static CrystalMapSpec E()
        {
            return new CrystalMapSpec
            {
                Id = "E", Seed = 20261224, FarLeft = false, Route = new[] { V(30, 7), V(24, 22), V(36, 40), V(28, 58), V(36, 76), V(38, 84) },
                FarThreshold = -0.1f,
                Shapes = new MapShape[]
                {
                    new CircleShape(V(30, 7), 6f),
                    new PathShape(new[] { V(30, 7), V(24, 22), V(36, 40), V(28, 58), V(36, 76), V(38, 84) }, new[] { 6f, 7f, 7f, 7f, 6f, 6f }),
                    new CircleShape(V(25, 22), 9f), new CircleShape(V(31, 59), 9f), new CircleShape(V(38, 83), 8.5f)
                },
                Holes = new[]
                {
                    MapHole.Box(V(30, 31), V(1, 0.15f), 16f, 2.0f, true),
                    MapHole.Box(V(32, 49), V(1, -0.25f), 16f, 2.2f, true),
                    MapHole.Round(V(33, 86), 2.8f, true)
                },
                Bridges = new[] { new MapBridge(V(30, 31), V(-0.15f, 1), 3.6f), new MapBridge(V(32, 49), V(0.25f, 1), 3.8f) },
                Start = V(30, 6), Portal = V(40, 86), PortalFace = V(-0.4f, -0.9f), Altar = V(43, 80), EndCrystal = V(44.5f, 89),
                Cover = new[] { V(34, 40), V(29, 62) },
                Lamps = new[] { V(27, 9.5f), V(33, 9.5f), V(26.5f, 34), V(34.5f, 46) },
                Mines = new[] { new MapMine(V(30, 9), V(1, 0.4f), V(25, 18)) },
                Extras = new[] { new MapProp("Mine_Crate", V(20, 21), 10), new MapProp("Mine_OrePile", V(36, 61), 0, 1.1f) },
                Spawners = new[]
                {
                    new MapSpawner("TestEnemySpawner_Low", V(25, 22), 5, 10f, V(21, 24), V(29, 22), V(24, 16), V(19, 20), V(28, 26)),
                    new MapSpawner("TestEnemySpawner_Mid", V(34, 40), 6, 10f, V(30, 38), V(38, 40), V(34, 44), V(36, 36), V(31, 42), V(39, 44)),
                    new MapSpawner("TestEnemySpawner_Top", V(31, 61), 6, 10f, V(27, 58), V(35, 60), V(29, 64), V(34, 55), V(26, 62), V(36, 66))
                },
                Shrines = new[] { (V(34, 10), V(-1, 0)), (V(38, 42), V(-1, 0)), (V(34, 81), V(1, 0.2f)) },
                Motes = new[] { new Vector3(30, 2, 10), new Vector3(28, 1.5f, 31), new Vector3(32, 1.5f, 49), new Vector3(36, 2, 80) },
                Fills = new[] { new Vector3(28, 8, 14), new Vector3(32, 8, 36), new Vector3(30, 8, 58), new Vector3(38, 8, 80) }
            };
        }

        public static CrystalMapSpec F()
        {
            var d1 = V(30, 24).normalized;
            var d2 = V(32, 22).normalized;
            return new CrystalMapSpec
            {
                Id = "F", Seed = 20261225, Route = new[] { V(16, 14), V(46, 38), V(78, 60) },
                Shapes = new MapShape[]
                {
                    new CircleShape(V(16, 14), 10f), new EllipseShape(V(46, 38), V(13, 11)), new CircleShape(V(78, 60), 10f),
                    new PathShape(new[] { V(16, 14), V(46, 38) }, new[] { 3.5f, 3.5f }, 1.5f),
                    new PathShape(new[] { V(46, 38), V(78, 60) }, new[] { 3.5f, 3.5f }, 1.5f)
                },
                Holes = new[] { MapHole.Box(V(30.2f, 25.4f), d1, 5.5f, 8f), MapHole.Box(V(63f, 49.7f), d2, 5.5f, 8f) },
                Bridges = new[] { new MapBridge(V(30.2f, 25.4f), d1, 7.4f), new MapBridge(V(63f, 49.7f), d2, 7.4f) },
                Start = V(13, 10), Portal = V(82, 64), PortalFace = V(-0.7f, -0.7f), Altar = V(75, 65), EndCrystal = V(86, 68),
                Cover = new[] { V(42, 36), V(51, 41) },
                Lamps = new[] { V(10, 13), V(16, 7) },
                Mines = new[] { new MapMine(V(44, 42), V(-0.2f, 1), V(50, 33)) },
                Extras = new[] { new MapProp("Mine_Crate", V(20, 7.5f), 40), new MapProp("Mine_Barrel", V(8, 17), 10) },
                Spawners = new[]
                {
                    new MapSpawner("TestEnemySpawner_Room1", V(21, 18), 3, 4.5f, V(17, 21), V(23, 20), V(22, 14)),
                    new MapSpawner("TestEnemySpawner_Room2", V(46, 38), 8, 11f, V(38, 38), V(46, 45), V(54, 38), V(46, 30), V(40, 32), V(52, 44), V(42, 43), V(50, 33)),
                    new MapSpawner("TestEnemySpawner_Room3", V(78, 60), 6, 10f, V(74, 64), V(82, 56), V(76, 54), V(84, 61), V(72, 59), V(79, 66))
                },
                Shrines = new[] { (V(20, 9), V(-0.6f, 0.8f)), (V(37, 40), V(1, 0)), (V(73, 56), V(0.7f, 0.7f)) },
                Motes = new[] { new Vector3(16, 2, 14), new Vector3(30, 1, 25), new Vector3(46, 2, 38), new Vector3(63, 1, 50), new Vector3(78, 2, 60) },
                Fills = new[] { new Vector3(16, 8, 14), new Vector3(46, 8, 38), new Vector3(78, 8, 60) }
            };
        }
    }
}
