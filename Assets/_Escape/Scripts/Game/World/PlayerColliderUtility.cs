using UnityEngine;

namespace Escape.World
{
    /// <summary>
    /// Identifies whether a trigger or overlap collider belongs to the player.
    /// </summary>
    public static class PlayerColliderUtility
    {
        public static bool IsPlayer(Collider other, string playerTag = "Player")
        {
            if (other == null)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(playerTag) && other.CompareTag(playerTag))
            {
                return true;
            }

            return other.GetComponent<CharacterController>() != null;
        }
    }
}
