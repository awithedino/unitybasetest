using System;
using Escape.Core;
using UnityEngine;

namespace Escape.World
{
    /// <summary>
    /// Trigger volume that kills the player with a configured cause.
    /// </summary>
    public class KillVolume : MonoBehaviour
    {
        [Tooltip("Death cause reported when the player enters this volume.")]
        [SerializeField] private DeathCause _cause = DeathCause.Abyss;

        [Tooltip("Tag required on the entering collider (leave empty to match CharacterController).")]
        [SerializeField] private string _playerTag = "Player";

        public event Action<DeathCause> Triggered;

        private void OnTriggerEnter(Collider other)
        {
            if (PlayerColliderUtility.IsPlayer(other, _playerTag) && Triggered != null)
            {
                Triggered.Invoke(_cause);
            }
        }
    }
}
