using Members.JJH._02_Scripts.Agents.Enemies.BT;
using Members.JJH._02_Scripts.Agents.Enemies.BT.Channels;
using Members.JJH._02_Scripts.Agents.Enemies.SkillSystem;
using Members.JJH._02_Scripts.Agents.Modules;
using Members.JJH._02_Scripts.Systems.AnimatorSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem.Events;
using Members.KYR._01.Scripts.Currency;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using UnityEngine;

namespace Members.JJH._02_Scripts.Agents.Enemies
{
    public abstract class AbstractEnemy : Agent
    {
        [Header("Enemy Data")]
        [field: SerializeField] public EnemyDataSO EnemyData { get; private set; }
        [SerializeField] private EventChannelSO moneyChannel;

        [SerializeField] private BTBlackboardTableSO btTableSO;

        public IEnemySkillModule SkillModule { get; private set; }
        public INavMesh NavMeshAgent { get; private set; }

        protected BehaviorGraphAgent BehaviorAgent { get; private set; }

        private IReadOnlyDictionary<string, SerializableGUID> _guids;
        private BlackboardVariable<StateChannel> _stateChannel;
        private BlackboardVariable<AnimationChannel> _animationChannel;
        protected BlackboardVariable<GameObject> _target;

        protected override void InitializeModules()
        {
            base.InitializeModules();

            SkillModule = GetModule<IEnemySkillModule>();
            Debug.Assert(SkillModule != null, $"{gameObject.name}???? IEnemySkillModule????? ???????.");
            NavMeshAgent = GetModule<INavMesh>();
            Debug.Assert(NavMeshAgent != null, $"{gameObject.name}???? INavMesh????? ???????.");
            BehaviorAgent = GetComponent<BehaviorGraphAgent>();
            Debug.Assert(BehaviorAgent != null, $"{gameObject.name}???? BehaviorGraphAgent?? ???????.");
        }

        private void Start()
        {
            if (btTableSO != null)
            {
                _guids = btTableSO.Map;
            }

            GetBTVariable(BTVars.StateChannel, out _stateChannel);
            GetBTVariable(BTVars.AnimationChannel, out _animationChannel);
            GetBTVariable(BTVars.Target, out _target);
            SetBTVariable(BTVars.Enemy, this);

            Health.InitHealth(EnemyData.Health);
            NavMeshAgent.SetNavMeshAgent(EnemyData.Speed, EnemyData.Acceleration);
        }

        public void HandleOnDead()
        {
            SkillModule.CancelAllSkills();
            //VFXModule?.StopAllVfx();
            _stateChannel.Value.SendEventMessage(EnemyState.DEAD);
        }

        // 어떤 적이든 죽는 순간(Dead) 알림. 퀘스트·방 클리어 같은 곳이 이것만 구독하면 됨
        public static event System.Action<AbstractEnemy> AnyDied;

        public override void Dead()
        {
            moneyChannel.RaiseEvent(MoneyEvents.GainCurrencyEvent.Init(CurrencyType.RunGold, EnemyData.Gold));
            moneyChannel.RaiseEvent(MoneyEvents.GainCurrencyEvent.Init(CurrencyType.MetaSoul, EnemyData.Soul));
            AnyDied?.Invoke(this);
            base.Dead();
        }

        public virtual void NormalAttack() { }

        public void StartBehavior()
        {
            if (BehaviorAgent != null)
                BehaviorAgent.Restart();
        }

        #region BT Helper

        public bool SetBTVariable<T>(string varName, T value)
        {
            if (_guids != null && _guids.TryGetValue(varName, out var guid))
                return BehaviorAgent.SetVariableValue(guid, value);

            Debug.LogError($"BT???? ????? : {varName}");
            return false;
        }

        public bool GetBTVariable<T>(string varName, out BlackboardVariable<T> variable)
        {
            if (_guids != null && _guids.TryGetValue(varName, out var guid))
                return BehaviorAgent.GetVariable(guid, out variable);

            Debug.LogError($"BT???? ????? : {varName}");
            variable = null;
            return false;
        }

        public void StopBehavior()
        {
            if (BehaviorAgent != null)
                BehaviorAgent.End();
        }

        public void PlayAnimation(AnimParamSO animParam, float crossFadeDuration)
        {
            _animationChannel.Value.SendEventMessage(animParam, crossFadeDuration);
        }

        #endregion
    }
}