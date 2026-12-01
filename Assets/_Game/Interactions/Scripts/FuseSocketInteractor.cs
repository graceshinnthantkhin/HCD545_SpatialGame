using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightsOut.Interactions
{
    /// <summary>
    /// XRSocketInteractor restricted to <see cref="FuseItem"/> interactables so only fuses
    /// can snap into the fuse box sockets.
    /// </summary>
    public class FuseSocketInteractor : XRSocketInteractor
    {
        public override bool CanHover(IXRHoverInteractable interactable)
        {
            return base.CanHover(interactable) && IsFuse(interactable);
        }

        public override bool CanSelect(IXRSelectInteractable interactable)
        {
            return base.CanSelect(interactable) && IsFuse(interactable);
        }

        private static bool IsFuse(IXRInteractable interactable)
        {
            return interactable is Component c && c.GetComponent<FuseItem>() != null;
        }
    }
}
