using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Members.JJH._02_Scripts.ElementsSystem;
using System.Collections.Generic;

namespace Members.JJH._02_Scripts.Systems.EventChannelSystem.Events
{
    public static class ElementEvents
    {
        public static readonly UseSkillEvent UseSkillEvent = new();

        public static readonly ElementStackChangedEvent ElementStackChangedEvent = new();
        public static readonly ElementBuffTriggeredEvent ElementBuffTriggeredEvent = new();
        public static readonly ElementComboNextEvent ElementComboNextEvent = new();
        public static readonly ElementComboCompleteEvent ElementComboCompleteEvent = new();
        public static readonly CorruptionManagerPresenceEvent CorruptionManagerPresenceEvent = new();

        public static readonly ElementCombosChangedEvent ElementCombosChangedEvent = new();
        public static readonly ElementBuffRemainingRequestedEvent ElementBuffRemainingRequestedEvent = new();

        public static readonly SkillLoadoutChangedEvent SkillLoadoutChangedEvent = new();
    }

    /// <summary>
    /// 스킬 사용 시 발생
    /// </summary>
    public class UseSkillEvent : GameEvent
    {
        public ElementType Type { get; private set; }
        public SkillSlotId Slot { get; private set; }

        public UseSkillEvent Init(SkillSlotId slot, ElementType type)
        {
            Slot = slot;
            Type = type;
            return this;
        }
    }

    /// <summary>
    /// 스택 목록이 바뀔 시 발생
    /// </summary>
    public class ElementStackChangedEvent : GameEvent
    {
        public IReadOnlyList<ElementType> Stacks;
        public int MaxStack;
        public float TimerDuration;

        public ElementStackChangedEvent Init(IReadOnlyList<ElementType> stacks, int maxStack, float timerDuration)
        {
            Stacks = stacks;
            MaxStack = maxStack;
            TimerDuration = timerDuration;
            return this;
        }
    }

    /// <summary>
    /// 스택 효과 발동 시 발생
    /// </summary>
    public class ElementBuffTriggeredEvent : GameEvent
    {
        public IReadOnlyList<ElementType> Stacks;

        public ElementBuffTriggeredEvent Init(IReadOnlyList<ElementType> stacks)
        {
            Stacks = stacks;
            return this;
        }
    }

    /// <summary>
    /// 다음 콤보 알려주는 용도
    /// </summary>
    public class ElementComboNextEvent : GameEvent
    {
        public ElementType NextElement { get; private set; }
        public string ComboName { get; private set; }
        public int Progress { get; private set; }
        public int ComboLength { get; private set; }

        public ElementComboNextEvent Init(ElementType nextElement, string comboName, int progress, int comboLength)
        {
            NextElement = nextElement;
            ComboName = comboName;
            Progress = progress;
            ComboLength = comboLength;
            return this;
        }
    }

    public class ElementComboCompleteEvent : GameEvent
    {
        public string ComboName { get; private set; }
        public IReadOnlyList<ElementType> Sequence { get; private set; }

        public ElementComboCompleteEvent Init(string comboName, IReadOnlyList<ElementType> sequence)
        {
            ComboName = comboName;
            Sequence = sequence;
            return this;
        }
    }

    public class ElementCombosChangedEvent : GameEvent
    {
        public List<ElementBuffController.ElementCombo> Combos { get; private set; }

        public ElementCombosChangedEvent Init(List<ElementBuffController.ElementCombo> combos)
        {
            Combos = combos;
            return this;
        }
    }

    public class ElementBuffRemainingRequestedEvent : GameEvent
    {
        public string ComboName { get; private set; }
        public bool Found { get; set; }
        public float Seconds { get; set; }

        public ElementBuffRemainingRequestedEvent Init(string comboName)
        {
            ComboName = comboName;
            Found = false;
            Seconds = 0f;
            return this;
        }
    }

    public class SkillLoadoutChangedEvent : GameEvent
    {
        public SkillData Weapon { get; private set; }
        public SkillData Ultimate { get; private set; }

        public SkillLoadoutChangedEvent Init(SkillData weapon, SkillData ultimate)
        {
            Weapon = weapon;
            Ultimate = ultimate;
            return this;
        }
    }

    /// <summary>
    /// CorruptionGaugeManager의 존재 여부를 EventChannelSO에서 확인하기 위한 전용 리스너 이벤트.
    /// </summary>
    public class CorruptionManagerPresenceEvent : GameEvent { }
}
