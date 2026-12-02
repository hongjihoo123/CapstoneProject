using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Tutorial;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Quest
{
    public sealed class PortalGuide : MonoBehaviour
    {
        private const float ArriveDistance = 3f;

        private readonly List<Transform> _portals = new();
        private TutorialContext _ctx;
        private TutorialView _view;

        public static void Begin(IEnumerable<Transform> portals)
        {
            if (TutorialDirector.Current != null)
                return;

            var go = new GameObject("PortalGuide");
            var guide = go.AddComponent<PortalGuide>();
            guide._portals.AddRange(portals);
            if (guide._portals.Count == 0)
            {
                Destroy(go);
                return;
            }

            guide._ctx = new TutorialContext();
            guide._view = TutorialView.Attach(guide._ctx);
            if (guide._view == null)
                Destroy(go);
        }

        private void Update()
        {
            if (_ctx == null || _ctx.Player == null)
                return;

            Vector3 me = _ctx.Player.transform.position;
            Transform nearest = null;
            float best = float.MaxValue;
            foreach (Transform portal in _portals)
            {
                if (portal == null)
                    continue;
                float distance = (portal.position - me).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = portal;
                }
            }

            if (nearest == null || best < ArriveDistance * ArriveDistance)
            {
                Destroy(gameObject);
                return;
            }

            _view.SetGuidePoint(nearest.position);
        }

        private void OnDestroy()
        {
            if (_view != null && TutorialDirector.Current == null)
                _view.Detach();
        }
    }
}
