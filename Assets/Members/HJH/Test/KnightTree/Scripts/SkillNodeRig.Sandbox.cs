using Assets.Members.HJH._02.Scripts.SkillNodes;
using System.Collections.Generic;
using System.Linq;
using Assets.Members.HJH._02.Scripts.Char.Character;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using Assets.Members.HJH._02.Scripts.Quest;
using Assets.Members.HJH._02.Scripts.Tutorial;
using Members.JJH._02_Scripts.Agents.Enemies;
using UnityEngine.AI;
using Assets.Members.HJH._02.Scripts.UI;
using Members.KYR._01.Scripts.Enchant.So;
using UnityEngine;
using UnityEngine.InputSystem;
using Assets.Members.HJH.TEST.KnightTree;
using Object = UnityEngine.Object;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    public sealed partial class SkillNodeRig
    {
        private const float DummyHealth = 400f;

        private readonly List<GameObject> _spawned = new();
        private bool _panel = true;
        private bool _treeOpen;
        private SkillTreeScreen _screen;
        private GUIStyle _button, _label, _small;

        partial void SandboxBegin()
        {
            if (!_sandbox)
                return;
            _invincible = true;
            var fireRig = FindFirstObjectByType<global::Assets.Members.HJH.TEST.FireElement.FireElementRig>();
            if (fireRig != null)
                Destroy(fireRig.gameObject);

            var switcher = FindFirstObjectByType<CharacterSwitcher>();
            if (switcher == null)
                return;
            for (int i = 0; i < switcher.Roster.Length; i++)
                if (switcher.Roster[i] != null && switcher.Roster[i].Kit != null && switcher.Roster[i].name.Contains("Chain"))
                    switcher.Select(i);
            switcher.enabled = false;
        }

        partial void SandboxReady()
        {
            if (!_sandbox)
                return;
            if (_build.Count == 0 && !KnightTreeRoute.CameFromPick)
                LoadRoute(_data.routes.First(r => r.id == "firek"));
            else if (_build.Count == 0)
                Apply();
            SpawnDummies();
        }

        partial void SandboxEquip()
        {
            if (!_sandbox)
                return;
            for (int i = 0; i < 2; i++)
            {
                int element = i < _elements.Count ? _elements[i] : -1;
                _player.SkillFsm.Equip(i == 0 ? SkillSlotId.Basic1 : SkillSlotId.Basic2, element >= 0 ? elementSkills[element] : null);
            }
        }

        partial void SandboxUpdate()
        {
            if (_sandbox)
                Hotkeys();
        }

        partial void SandboxElements(Dictionary<string, int> build)
        {
            if (!_sandbox)
                return;
            foreach (string id in build.Keys.Where(id => !_build.ContainsKey(id)))
            {
                int element = System.Array.IndexOf(El.Ids, _nodes[id].tab);
                if (element < 0 || Equipped(element))
                    continue;
                _elements.Add(element);
                if (_elements.Count > 2)
                    _elements.RemoveAt(0);
            }
        }

        private void ToggleElement(int element)
        {
            if (Equipped(element))
                _elements.Remove(element);
            else
            {
                _elements.Add(element);
                if (_elements.Count > 2)
                    _elements.RemoveAt(0);
            }
            Apply();
        }

        public void SpawnDummies()
        {
            Vector3 anchor = Anchor(5f);
            var offsets = new[] { new Vector2(0f, 0f), new Vector2(1.7f, 0f), new Vector2(-1.7f, 0f), new Vector2(0f, 1.7f), new Vector2(0f, -1.7f), new Vector2(3.2f, 1.2f) };
            foreach (Vector2 o in offsets)
            {
                GameObject go = Spawn(dummyPrefab, anchor + new Vector3(o.x, 0f, o.y));
                if (go == null)
                    continue;
                var enemy = go.GetComponentInChildren<AbstractEnemy>();
                if (enemy == null)
                    continue;
                go.AddComponent<TutorialStationary>().Enemy = enemy;
                StartCoroutine(SetHealth(enemy));
            }
        }

        public void SpawnEnemies(int count)
        {
            if (enemyPrefabs == null || enemyPrefabs.Length == 0)
                return;
            Vector3 anchor = Anchor(9f);
            for (int i = 0; i < count; i++)
            {
                Vector2 r = Random.insideUnitCircle * 4f;
                Spawn(enemyPrefabs[i % enemyPrefabs.Length], anchor + new Vector3(r.x, 0f, r.y));
            }
        }

        public void Clear()
        {
            foreach (GameObject go in _spawned)
                if (go != null)
                    Destroy(go);
            _spawned.Clear();
            ResetNodes();
        }

        private Vector3 Anchor(float distance)
        {
            Camera cam = Camera.main;
            Vector3 forward = cam != null ? cam.transform.forward : Vector3.forward;
            forward.y = 0f;
            return _player.transform.position + forward.normalized * distance;
        }

        private GameObject Spawn(GameObject prefab, Vector3 pos)
        {
            if (prefab == null)
                return null;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                pos = hit.position;
            GameObject go = Instantiate(prefab, pos, Quaternion.LookRotation(Vector3.back));
            go.AddComponent<RoomClearIgnore>();
            _spawned.Add(go);
            return go;
        }

        private static System.Collections.IEnumerator SetHealth(AbstractEnemy enemy)
        {
            for (int i = 0; i < 4; i++)
                yield return null;
            if (enemy != null && enemy.Health != null)
                enemy.Health.InitHealth(DummyHealth);
        }

        private void Hotkeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
                return;
            if (kb.f1Key.wasPressedThisFrame) ToggleTree();
            if (_treeOpen)
                return;
            if (kb.f2Key.wasPressedThisFrame) _panel = !_panel;
            if (kb.f5Key.wasPressedThisFrame) { Clear(); SpawnDummies(); }
            if (kb.f6Key.wasPressedThisFrame) SpawnEnemies(8);
            if (kb.f7Key.wasPressedThisFrame) Clear();
            if (kb.f8Key.wasPressedThisFrame) ResetCounts();
        }

        private void ToggleTree()
        {
            if (SkillTreeScreen.IsOpen)
            {
                SkillTreeScreen.Current.Close();
                return;
            }
            if (_screen == null)
                _screen = KnightTreeScreens.Prepare(screenPrefab, elementTree);
            _player.SetUiMode(true);
            _treeOpen = true;
            SkillTreeScreen.Open(_screen, knightTree, "쌍도끼 기사 (테스트)", TreeClosed);
        }

        private void TreeClosed()
        {
            _treeOpen = false;
            _player.SetUiMode(false);
        }

        private void LoadRoute(TreeRoute route)
        {
            _loading = true;
            SkillTreeProgress.RefundAll(knightTree);
            SkillTreeProgress.RefundAll(elementTree);
            var wanted = new Dictionary<string, int>();
            for (int i = 0; i < route.ids.Length; i++)
                wanted[KnightTreeScreens.Prefix + route.ids[i]] = route.ranks[i];
            foreach (var pair in wanted)
            {
                EnchantTree tree = knightTree.FindNode(pair.Key) != null ? knightTree : elementTree;
                Learn(tree, tree.FindNode(pair.Key), pair.Value, wanted);
            }
            _elements.Clear();
            foreach (string id in route.els)
                _elements.Add(System.Array.IndexOf(El.Ids, id));
            _loading = false;
            _signature = null;
            _build.Clear();
            ReadTrees();
            _elements.Clear();
            foreach (string id in route.els)
                _elements.Add(System.Array.IndexOf(El.Ids, id));
            Apply();
        }

        private void Learn(EnchantTree tree, EnchantTreeNode node, int rank, Dictionary<string, int> wanted)
        {
            if (node == null || SkillTreeProgress.Rank(tree, node) >= rank)
                return;
            if (!SkillTreeProgress.IsOpen(tree, node))
            {
                var parents = tree.Links.Where(l => l.childId == node.id).Select(l => tree.FindNode(l.parentId)).Where(p => p != null).ToList();
                EnchantTreeNode parent = parents.FirstOrDefault(p => wanted.ContainsKey(p.id))
                    ?? parents.FirstOrDefault(p => !SkillTreeProgress.IsBlockedByExclusive(tree, p));
                if (parent != null)
                    Learn(tree, parent, wanted.TryGetValue(parent.id, out int parentRank) ? parentRank : 1, wanted);
            }
            while (SkillTreeProgress.Rank(tree, node) < rank && SkillTreeProgress.TryLearn(tree, node)) { }
        }

        private void ResetCounts()
        {
            _counts.Clear();
            _damageLog.Clear();
        }

        private void OnGUI()
        {
            if (!_sandbox || !_ready || _treeOpen)
                return;

            _button ??= new GUIStyle(GUI.skin.button) { fontSize = 12 };
            _label ??= new GUIStyle(GUI.skin.label) { fontSize = 13 };
            _small ??= new GUIStyle(GUI.skin.label) { fontSize = 11 };

            float scale = Mathf.Max(0.75f, Screen.height / 1080f);
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);

            DrawStats(Screen.width / scale);
            if (_panel)
                DrawPanel();
            else
                GUI.Label(new Rect(8f, 200f, 260f, 22f), "F1 노드 트리 · F2 테스트 창", _label);

            GUI.matrix = old;
        }

        private void DrawStats(float width)
        {
            float dps = _damageLog.Sum(e => e.amount) / 5f;
            GUILayout.BeginArea(new Rect(width - 208f, 180f, 200f, 420f), GUI.skin.box);
            GUILayout.Label($"흡혈 {Blood}  ·  광란 {Frenzy}", _label);
            GUILayout.Label($"최근 5초 DPS {dps:0}", _label);
            foreach (var pair in _counts.OrderByDescending(p => p.Value))
                GUILayout.Label($"{pair.Key}  {pair.Value}", _label);
            GUILayout.EndArea();
        }

        private void DrawPanel()
        {
            GUILayout.BeginArea(new Rect(8f, 200f, 200f, 520f), GUI.skin.box);

            if (GUILayout.Button("노드 트리 열기 (F1)", _button, GUILayout.Height(34f))) ToggleTree();

            GUILayout.Label("추천 빌드", _small);
            foreach (TreeRoute route in _data.routes)
                if (GUILayout.Button(route.name, _button))
                {
                    LoadRoute(route);
                    ResetCounts();
                }
            if (GUILayout.Button("전부 비우기", _button))
            {
                LoadRoute(new TreeRoute { els = new string[0], ids = new string[0], ranks = new int[0] });
                ResetCounts();
            }

            GUILayout.Label("원소 (최대 2 · Q/E)", _small);
            GUILayout.BeginHorizontal();
            for (int e = 0; e < El.Count; e++)
            {
                GUI.backgroundColor = Equipped(e) ? El.Colors[e] : Color.white;
                if (GUILayout.Button(El.Names[e], _button)) ToggleElement(e);
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            if (GUILayout.Button("허수아비 (F5)", _button)) { Clear(); SpawnDummies(); }
            if (GUILayout.Button("적 8마리 (F6)", _button)) SpawnEnemies(8);
            if (GUILayout.Button("지우기 (F7)", _button)) Clear();
            _invincible = GUILayout.Toggle(_invincible, "불사");
            GUILayout.Label("F2 창 숨기기 · F8 기록 초기화", _small);
            GUILayout.EndArea();
        }
    }
}
