using System;
using UnityEngine;

namespace Escape.World
{
    /// <summary>
    /// Exit trigger at the end of Room 2's vent that completes the run.
    /// </summary>
    public class ExitVolume : MonoBehaviour
    {
        public event Action Reached;

        private void OnTriggerEnter(Collider other)
        {
            if (other == null)
            {
                return;
            }

            if (other.CompareTag("Player") || other.GetComponent<CharacterController>() != null)
            {
                if (Reached != null)
                {
                    Reached.Invoke();
                }
            }
        }
    }
}
