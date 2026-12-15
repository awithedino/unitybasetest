using System;
using UnityEngine;

namespace Escape.World
{
    /// <summary>
    /// Exit trigger that completes the run.
    /// </summary>
    public class ExitVolume : MonoBehaviour
    {
        public event Action Reached;

        private void OnTriggerEnter(Collider other)
        {
            if (PlayerColliderUtility.IsPlayer(other) && Reached != null)
            {
                Reached.Invoke();
            }
        }
    }
}
