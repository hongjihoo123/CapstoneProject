using UnityEngine;

namespace Members.JJH._02_Scripts.Utils
{
    public class LockLegRotation : MonoBehaviour
    {
        private Quaternion _initialRotation;

        private void Start()
        {
            _initialRotation = transform.rotation;
        }

        private void LateUpdate()
        {
            transform.rotation = _initialRotation;
        }
    }
}