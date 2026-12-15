using UnityEngine;

namespace Escape.Interaction
{
    /// <summary>
    /// World interactable discovered by <see cref="Escape.Player.PlayerInteractor"/>.
    /// </summary>
    public interface IInteractable
    {
        string Id { get; }
        string PromptLabel { get; }
        Vector3 PromptWorldPosition { get; }
        bool CanInteract { get; }

        void SetHighlighted(bool highlighted);
        void Interact();
    }
}
