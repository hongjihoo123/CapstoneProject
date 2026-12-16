using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Members.JJH._02_Scripts.ElementsSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem.Events;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Element
{
    public class ElementComboChain : MonoBehaviour
    {
        public readonly struct ComboInput
        {
            public readonly ElementType Element;
            public readonly SkillSlotId Slot;

            public ComboInput(ElementType element, SkillSlotId slot)
            {
                Element = element;
                Slot = slot;
            }
        }

        public readonly struct LandedCombo
        {
            public readonly ElementComboBook.Recipe Combo;
            public readonly int StartIndex;

            public LandedCombo(ElementComboBook.Recipe combo, int startIndex)
            {
                Combo = combo;
                StartIndex = startIndex;
            }
        }

        [SerializeField] private EventChannelSO elementsChannel;
        [SerializeField, Min(1), Tooltip("Inputs kept for matching and display. At least the longest combo.")]
        private int maxInputs = 4;
        [SerializeField, Min(0.1f), Tooltip("Seconds allowed between casts before the chain breaks.")]
        private float chainWindow = 5f;
        [SerializeField, Tooltip("완성된 콤보를 JJH 버프로 보냄. 같은 씬에 JJH ElementStackManager 가 켜져 있으면 그쪽이 보내니까 끔 (안 끄면 버프 두 번)")]
        private bool sendBuffEvents = true;

        [Header("Feel")]
        [SerializeField, Tooltip("Hit stop + camera shake when a combo lands (game feel, not UI).")]
        private float comboHitStop = 0.03f;
        [SerializeField] private float comboShake = 0.12f;
        [SerializeField, Tooltip("On chain break, send the leftover inputs to JJH as plain per-element buffs (JJH's old fallback).")]
        private bool buffLeftoverOnBreak;

        private readonly List<ComboInput> _inputs = new();
        private readonly List<ElementType> _elements = new();
        private float _remaining;
        private int _baseInputs;

        public ElementComboBook Book { get; private set; } = new();
        public IReadOnlyList<ComboInput> Inputs => _inputs;
        public IReadOnlyList<ElementType> Elements => _elements;
        public int MaxInputs => maxInputs;
        public int ChainCount { get; private set; }
        public float ChainWindow => chainWindow;
        public float Remaining => _remaining;

        public bool IsNextElement(ElementType element)
        {
            if (_elements.Count == 0)
                return false;

            foreach (ElementComboBook.Recipe recipe in Book.Recipes)
            {
                int progress = recipe.TailProgress(_elements);
                if (progress > 0 && progress < recipe.Length && recipe.Sequence[progress] == element)
                    return true;
            }
            return false;
        }


        public bool TryGetEffectRemaining(string comboName, out float seconds)
        {
            var request =
                ElementEvents.ElementBuffRemainingRequestedEvent.Init(comboName);

            elementsChannel.RaiseEvent(request);
            seconds = request.Seconds;
            return request.Found;
        }

        public bool TryGetNext(out ElementType next, out ElementComboBook.Recipe route, out int progress)
        {
            bool onRoute = Book.TryFindBestProgress(_elements, out route, out progress);
            next = onRoute ? route.Sequence[progress] : default;
            return onRoute;
        }

        public event Action<bool> InputAdded;
        public event Action<LandedCombo> ComboLanded;
        public event Action<int> ChainBroken;
        public event Action BookChanged;

        private void Awake()
        {
            ElementStackManager stackManager = FindFirstObjectByType<ElementStackManager>();
            if (stackManager != null)
                chainWindow = stackManager.TriggerDelay;

            _baseInputs = maxInputs;

            Debug.Assert(elementsChannel != null,
                $"{name}: ElementComboChain needs the System event channel.");

            if (elementsChannel != null)
                RebuildBook();
        }

        private void Start()
        {
            RebuildBook();
            RefreshStackViews();
        }

        private void OnEnable()
        {
            ComboLoadout.Changed += HandleLoadoutChanged;
            elementsChannel.AddListener<UseSkillEvent>(HandleUseSkill);
            elementsChannel.AddListener<SkillLoadoutChangedEvent>(HandleSkillLoadoutChanged);
        }

        private void OnDisable()
        {
            ComboLoadout.Changed -= HandleLoadoutChanged;
            elementsChannel.RemoveListener<UseSkillEvent>(HandleUseSkill);
            elementsChannel.RemoveListener<SkillLoadoutChangedEvent>(HandleSkillLoadoutChanged);
        }

        private void HandleUseSkill(UseSkillEvent evt)
        {
            AddInput(new ComboInput(evt.Type, evt.Slot));
        }

        private void HandleSkillLoadoutChanged(SkillLoadoutChangedEvent evt)
        {
            ComboLoadout.EnsureStarterFor(evt.Weapon, evt.Ultimate);
        }

        private void HandleLoadoutChanged()
        {
            RebuildBook();
            if (ChainCount > 0)
                Break();
            RefreshStackViews();
            BookChanged?.Invoke();
        }

        private void RebuildBook()
        {
            List<ElementBuffController.ElementCombo> combos = ComboLoadout.BuildCombos();
            elementsChannel.RaiseEvent(ElementEvents.ElementCombosChangedEvent.Init(combos));

            Book = ElementComboBook.From(combos);
            maxInputs = Mathf.Max(_baseInputs, Book.LongestLength);
        }

        private static void RefreshStackViews()
        {
            foreach (ElementStackView view in FindObjectsByType<ElementStackView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                view.RebuildComboList(true, ComboLoadout.ListEffectOf);
        }

        private void Update()
        {
            if (ChainCount == 0)
                return;

            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
                Break();
        }

        private void AddInput(ComboInput input)
        {
            bool shifted = _inputs.Count >= maxInputs;
            if (shifted)
            {
                _inputs.RemoveAt(0);
                _elements.RemoveAt(0);
            }

            _inputs.Add(input);
            _elements.Add(input.Element);
            ChainCount++;
            _remaining = chainWindow;
            InputAdded?.Invoke(shifted);

            if (Book.TryFindComboAtEnd(_elements, out ElementComboBook.Recipe combo))
            {
                Debug.Log($"[ComboChain] 콤보: {combo.Name} ({string.Join(" → ", combo.Sequence)}) / 체인 {ChainCount}");
                HitFeel.Play(comboHitStop, comboShake);
                ComboLanded?.Invoke(new LandedCombo(combo, _inputs.Count - combo.Length));
                if (sendBuffEvents)
                    elementsChannel.RaiseEvent(ElementEvents.ElementBuffTriggeredEvent.Init(combo.Sequence));
            }
        }

        private void Break()
        {
            if (sendBuffEvents && buffLeftoverOnBreak && _elements.Count > 0)
                elementsChannel.RaiseEvent(ElementEvents.ElementBuffTriggeredEvent.Init(_elements.ToArray()));

            int finalCount = ChainCount;
            ChainBroken?.Invoke(finalCount);
            _inputs.Clear();
            _elements.Clear();
            ChainCount = 0;
            _remaining = 0f;
        }
    }
}
