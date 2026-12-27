using System.Collections;
using MMF.Truck;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Creates zombies outside the fixed monster respawn list.</summary>
    public sealed class TurnedZombies : MonoBehaviour
    {
        [SerializeField] private Monster _template = null;
        [SerializeField] private TruckArea _truck = null;
        [SerializeField] private Collider2D[] _doorBlockers = null;
        [SerializeField] private Collider2D _player = null;

        /// <summary>Replaces a turned customer at its last world position.</summary>
        public void SpawnAt(Vector3 position, bool seated)
        {
            Monster zombie = Instantiate(_template, position, _template.transform.rotation, transform);
            if (seated) zombie.GetComponent<BoundZombie>().Bind(Time.timeAsDouble);
            zombie.gameObject.SetActive(true);
            zombie.Died += Remove;
            if (!_truck.ExteriorRect.Contains(position)) return;

            var body = zombie.GetComponent<Collider2D>();
            zombie.GetComponent<MonsterTargeting>().AllowExit(body, _doorBlockers);
            IgnoreSpawnOverlap(body, _player);
            _truck.GetComponent<TruckSeats>().IgnoreFurniture(body);
        }

        private void IgnoreSpawnOverlap(Collider2D zombie, Collider2D other)
        {
            if (zombie.Distance(other).isOverlapped)
                StartCoroutine(RestoreAfterSeparation(zombie, other));
        }

        private static IEnumerator RestoreAfterSeparation(Collider2D zombie, Collider2D other)
        {
            Physics2D.IgnoreCollision(zombie, other);
            var step = new WaitForFixedUpdate();
            while (zombie != null && other != null && zombie.Distance(other).isOverlapped)
                yield return step;
            if (zombie == null || other == null) yield break;
            // Hit reaction owns the pair until invincibility and any remaining overlaps end.
            if (other.TryGetComponent<MMF.Player.PlayerHitReaction>(out var reaction) && reaction.PassesThroughMonsters)
                yield break;
            Physics2D.IgnoreCollision(zombie, other, false);
        }

        private static void Remove(Monster zombie)
        {
            zombie.Died -= Remove;
            Destroy(zombie.gameObject);
        }
    }
}
