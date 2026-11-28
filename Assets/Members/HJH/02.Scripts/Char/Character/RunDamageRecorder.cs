using Members.KYR._01.Scripts.Player;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Character
{
    [RequireComponent(typeof(PlayerAgent))]
    public sealed class RunDamageRecorder : MonoBehaviour
    {
        private PlayerAgent _agent;

        private void OnEnable()
        {
            _agent = GetComponent<PlayerAgent>();
            _agent.DamageDealt += RunStats.Record;
        }

        private void OnDisable()
        {
            if (_agent != null)
                _agent.DamageDealt -= RunStats.Record;
        }
    }
}
