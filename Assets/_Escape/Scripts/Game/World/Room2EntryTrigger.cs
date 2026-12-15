using System;
using UnityEngine;

namespace Escape.World
{
    /// <summary>
    /// Trigger volume at Room 2's landing desk that advances the HUD objective.
    /// </summary>
    public class Room2EntryTrigger : MonoBehaviour
    {
        public event Action Entered;

        private void OnTriggerEnter(Collider other)
        {
            if (other == null)
            {
                return;
            }

            if (other.CompareTag("Player") || other.GetComponent<CharacterController>() != null)
            {
                if (Entered != null)
                {
                    Entered.Invoke();
                }
            }
        }
    }
}
