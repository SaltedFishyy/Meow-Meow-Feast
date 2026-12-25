using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Creates zombies outside the fixed monster respawn list.</summary>
    public sealed class TurnedZombies : MonoBehaviour
    {
        [SerializeField] private Monster _template = null;

        /// <summary>Replaces a turned customer at its last world position.</summary>
        public void SpawnAt(Vector3 position)
        {
            Monster zombie = Instantiate(_template, position, _template.transform.rotation, transform);
            zombie.gameObject.SetActive(true);
            zombie.Died += Remove;
        }

        private static void Remove(Monster zombie)
        {
            zombie.Died -= Remove;
            Destroy(zombie.gameObject);
        }
    }
}
