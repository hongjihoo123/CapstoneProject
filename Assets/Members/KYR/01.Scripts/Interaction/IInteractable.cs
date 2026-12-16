using UnityEngine;

namespace Members.KYR._01.Scripts.Interaction
{
    public interface IInteractable
    {
        Vector3 Position { get; }
        float Radius { get; }
        bool CanInteract { get; }
        string Prompt { get; }
        void SetHighlighted(bool highlighted, string prompt);
        void Interact();
    }
}
