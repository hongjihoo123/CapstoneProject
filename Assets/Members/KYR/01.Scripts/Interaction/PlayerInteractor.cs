using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.SkillSwap;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Members.KYR._01.Scripts.Interaction
{
    [DefaultExecutionOrder(-50)]
    public class PlayerInteractor : MonoBehaviour
    {
        private static readonly List<IInteractable> Registered = new();

        [SerializeField] private Key interactKey = Key.F;
        [SerializeField] private float skillRadius = 2f;

        private SkillSwapInteractor _skillSwap;
        private IInteractable _current;
        private SkillPickup _currentSkill;

        public static string KeyLabel { get; private set; } = "F";

        public static void Register(IInteractable target)
        {
            if (target != null && !Registered.Contains(target))
                Registered.Add(target);
        }

        public static void Unregister(IInteractable target) => Registered.Remove(target);

        private void Awake() => KeyLabel = interactKey.ToString();

        private void Start()
        {
            _skillSwap = GetComponentInChildren<SkillSwapInteractor>();
            if (_skillSwap == null)
                _skillSwap = FindFirstObjectByType<SkillSwapInteractor>();
        }

        private void OnDisable()
        {
            Select(null, null);
            if (_skillSwap != null)
                _skillSwap.enabled = true;
        }

        private void Update()
        {
            if (_skillSwap != null && _skillSwap.Choosing != null)
            {
                Select(null, _skillSwap.Choosing);
                return;
            }

            Vector3 origin = transform.position;
            float bestSqr = float.MaxValue;
            IInteractable best = null;
            SkillPickup bestSkill = null;

            for (int i = Registered.Count - 1; i >= 0; i--)
            {
                IInteractable target = Registered[i];
                if (IsDestroyed(target))
                {
                    Registered.RemoveAt(i);
                    continue;
                }

                if (!target.CanInteract)
                    continue;

                float sqr = FlatSqr(target.Position, origin);
                if (sqr <= target.Radius * target.Radius && sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = target;
                }
            }

            float skillSqr = skillRadius * skillRadius;
            foreach (SkillPickup pickup in SkillPickup.All)
            {
                if (pickup == null || pickup.Skill == null)
                    continue;

                float sqr = FlatSqr(pickup.transform.position, origin);
                if (sqr <= skillSqr && sqr < bestSqr)
                {
                    bestSqr = sqr;
                    bestSkill = pickup;
                    best = null;
                }
            }

            Select(best, bestSkill);

            if (_current == null)
                return;

            _current.SetHighlighted(true, _current.Prompt);

            if (UiFocusService.IsUiFocused)
                return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard[interactKey].wasPressedThisFrame)
                _current.Interact();
        }

        private void Select(IInteractable target, SkillPickup skill)
        {
            if (!ReferenceEquals(_current, target))
            {
                if (!IsDestroyed(_current))
                    _current.SetHighlighted(false, null);
                _current = target;
            }

            if (_currentSkill != skill)
            {
                if (_currentSkill != null)
                    _currentSkill.SetHighlighted(false, null);
                _currentSkill = skill;
            }

            bool skillTurn = skill != null;
            if (_skillSwap != null && _skillSwap.enabled != skillTurn)
                _skillSwap.enabled = skillTurn;
        }

        private static bool IsDestroyed(IInteractable target) =>
            target == null || (target is Object unityObject && unityObject == null);

        private static float FlatSqr(Vector3 a, Vector3 b)
        {
            Vector3 delta = a - b;
            delta.y = 0f;
            return delta.sqrMagnitude;
        }
    }
}
