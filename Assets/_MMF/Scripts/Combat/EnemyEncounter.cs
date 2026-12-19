using MMF.Data;
using MMF.Player;
using MMF.Truck;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Scene-local roster shared by workshop enemies in the combat prototype only.</summary>
    [DefaultExecutionOrder(-105)]
    public sealed class EnemyEncounter : MonoBehaviour
    {
        [SerializeField] private Monster[] _templates;
        [SerializeField] private PlayerHealth[] _players;
        [SerializeField] private TruckArea _truck;
        [SerializeField] private TruckHealth _health;
        internal TruckArea Truck => _truck;
        internal TruckHealth Health => _health;
        internal EnemyVictim[] Players { get; private set; }
        internal int SwarmFocus { get; set; } = -1;

        private void Awake()
        {
            Players = new EnemyVictim[_players.Length];
            for (int i = 0; i < Players.Length; i++)
                Players[i] = new EnemyVictim(_players[i], _truck);
        }

        // PlayerHitReaction (-110) owns duration, immunity and movement. Scale its accepted
        // step before physics without adding a second knockback or pushing through a wall.
        private void FixedUpdate()
        {
            foreach (var player in Players) player.ScaleReaction();
        }

        internal void Spawn(Transform[] anchors, out Monster[] monsters, out Transform[] points)
        {
            int count = 0;
            foreach (Monster template in _templates) count += template.Enemy.Count;
            monsters = new Monster[count];
            points = new Transform[count];
            int slot = 0;
            foreach (Monster template in _templates)
            {
                EnemyDefinition data = template.Enemy;
                for (int i = 0; i < data.Count; i++)
                {
                    var actor = Instantiate(template, transform);
                    actor.name = data.Title + " " + (i + 1);
                    var point = new GameObject(actor.name + " Spawn").transform;
                    point.SetParent(transform, false);
                    point.position = SpawnPosition(anchors, data, i);
                    actor.transform.position = point.position;
                    actor.GetComponent<EnemyBrain>().SetFormation(i, data.Count);
                    monsters[slot] = actor;
                    points[slot++] = point;
                    actor.gameObject.SetActive(true);
                }
            }
        }

        private static Vector3 SpawnPosition(Transform[] anchors, EnemyDefinition data, int index)
        {
            // Reuse the prototype's three northern/western points and two eastern points.
            float spacing = data.Size + Physics2D.defaultContactOffset * 4;
            switch (data.Policy)
            {
                case EnemyDefinition.Strategy.Swarm:
                    int columns = Mathf.CeilToInt(Mathf.Sqrt(data.Count));
                    return anchors[4].position + new Vector3(index % columns, -(index / columns)) * spacing;
                case EnemyDefinition.Strategy.Tank:
                    return anchors[2].position + Vector3.right * (index * spacing);
                default:
                    int anchor = index % 3;
                    return anchors[anchor == 2 ? 3 : anchor].position + Vector3.right * (index / 3 * spacing);
            }
        }
    }
}
