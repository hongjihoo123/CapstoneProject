using Members.JJH._02_Scripts.ElementsSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem.Events;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module
{
    public class SkillElementBridge : MonoBehaviour
    {
        [SerializeField] private SkillStateModule skillModule;
        [SerializeField] private EventChannelSO elementsChannel;

        private void Awake()
        {
            if (skillModule == null)
                skillModule = GetComponentInChildren<SkillStateModule>();

            Debug.Assert(skillModule != null, $"{name}: SkillElementBridge needs a SkillStateModule.");
            Debug.Assert(elementsChannel != null, $"{name}: SkillElementBridge needs the System event channel.");
        }

        private void OnEnable()
        {
            if (skillModule == null)
                return;

            skillModule.SkillUsed += HandleSkillUsed;
            skillModule.LoadoutChanged += HandleLoadoutChanged;
        }

        private void Start()
        {
            PublishLoadout();
        }

        private void OnDisable()
        {
            if (skillModule == null)
                return;

            skillModule.SkillUsed -= HandleSkillUsed;
            skillModule.LoadoutChanged -= HandleLoadoutChanged;
        }

        private void HandleSkillUsed(SkillUsedInfo info)
        {
            if (elementsChannel == null || info.Data == null ||
                !info.Data.TryGetElement(out ElementType element))
                return;

            elementsChannel.RaiseEvent(ElementEvents.UseSkillEvent.Init(info.Slot, element));
        }

        private void HandleLoadoutChanged()
        {
            PublishLoadout();
        }

        private void PublishLoadout()
        {
            if (elementsChannel == null || skillModule == null)
                return;

            elementsChannel.RaiseEvent(ElementEvents.SkillLoadoutChangedEvent.Init(
                    skillModule.GetSkill(SkillSlotId.Weapon), skillModule.GetSkill(SkillSlotId.Ultimate)));
        }
    }
}
