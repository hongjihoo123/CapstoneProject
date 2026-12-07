using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public class GunMuzzleTracker : MonoBehaviour, IVisualMuzzle
    {
        public const string SocketId = "Rifle";

        private IWeaponOwner _owner;
        private Vector3 _local;
        private bool _has;

        public Transform Socket { get; private set; }

        private void Awake() => _owner = GetComponent<IWeaponOwner>();

        private void LateUpdate()
        {
            if (Socket == null || !Socket.gameObject.activeInHierarchy)
            {
                Socket = MuzzleSocket.TryFind(_owner, SocketId, out Transform found) ? found : null;
                _has = false;
            }

            if (Socket == null)
                return;

            _local = transform.InverseTransformPoint(Socket.position);
            _has = true;
        }

        public bool TryGetMuzzle(out Vector3 position)
        {
            position = default;
            if (!_has || Socket == null)
                return false;

            position = transform.TransformPoint(_local);
            Vector3 core = new(transform.position.x, position.y, transform.position.z);
            if (Physics.Linecast(core, position, out RaycastHit hit, BulletLayers.Environment, QueryTriggerInteraction.Ignore))
                position = hit.point;
            return true;
        }
    }
}
