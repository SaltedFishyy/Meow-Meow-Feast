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
        private EnemyBrain[] _brains;
        private Core.MapBounds _map;
        internal Rect? Arena => _map != null && _map.PlayableRect.width > 0 ? _map.PlayableRect : null;
        internal EnemyRushSlots RushSlots { get; } = new();
        internal int SwarmFocus { get; set; } = -1;

        private void Awake()
        {
            foreach (var map in FindObjectsByType<Core.MapBounds>(FindObjectsInactive.Exclude))
                if (map.gameObject.scene == gameObject.scene) { _map = map; break; }
            Players = new EnemyVictim[_players.Length];
            for (int i = 0; i < Players.Length; i++)
                Players[i] = new EnemyVictim(_players[i], _truck);
        }

        // PlayerHitReaction (-110) owns duration, immunity and movement. Scale its accepted
        // step before physics without adding a second knockback or pushing through a wall.
        private void FixedUpdate()
        {
            foreach (var player in Players) player.ScaleReaction();
            if (_brains == null) return;
            foreach (var brain in _brains)
                if (brain != null && brain.isActiveAndEnabled) brain.Prepare();
            foreach (var wave in _waves) wave.Tick(Time.fixedTimeAsDouble);
        }

        private readonly System.Collections.Generic.List<EnemyWaveView> _waves = new();

        internal void Spawn(Transform[] anchors, out Monster[] monsters, out Transform[] points)
        {
            int count = 0;
            foreach (Monster template in _templates) count += template.Enemy.Count;
            monsters = new Monster[count];
            points = new Transform[count];
            _brains = new EnemyBrain[count];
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
                    var brain = actor.GetComponent<EnemyBrain>();
                    _brains[slot] = brain;
                    brain.SetFormation(i, data.Count);
                    monsters[slot] = actor;
                    points[slot++] = point;
                    actor.gameObject.SetActive(true);
                    actor.gameObject.AddComponent<UI.EnemyHealthBar>();
                    if (data.Policy == EnemyDefinition.Strategy.Tank)
                        _waves.Add(new EnemyWaveView(transform, brain.Wave, actor.GetComponent<EnemyTelegraph>().WarningMaterial));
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
