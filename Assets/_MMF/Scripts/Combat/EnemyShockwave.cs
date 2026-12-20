using AbilityStudio.Model;
using AbilityStudio.Runtime;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>A swept rectangular front. Its clock and hits outlive the manager that launched it.</summary>
    internal sealed class EnemyShockwave
    {
        private readonly EnemyVictim[] _players;
        private readonly bool[] _hit;
        private readonly CombatWalls _walls;
        private float _speed, _damage, _push, _distance;
        private double _launch;
        internal Vector2 Origin { get; private set; }
        internal Vector2 Direction { get; private set; }
        internal float Width { get; private set; }
        internal float Reach { get; private set; }
        internal bool Flying { get; private set; }
        internal Vector2 Front => Origin + Direction * _distance;

        internal EnemyShockwave(EnemyVictim[] players, CombatWalls walls)
        {
            _players = players;
            _hit = new bool[players.Length];
            _walls = walls;
        }

        internal void Aim(Vector2 origin, Vector2 direction, LineThrustAttack area, float push)
        {
            Origin = origin;
            Direction = direction;
            Width = area.Width;
            Reach = ClearDistance(area.Length);
            _speed = area.ActiveTime > 0 ? area.Length / area.ActiveTime : 0;
            _damage = area.Settings.BaseDamage;
            _push = push;
        }

        // First contact can be an end of the front hitting a face, or a wall corner inside the strip.
        private float ClearDistance(float length)
        {
            Vector2 side = Vector2.Perpendicular(Direction);
            Vector2 half = side * (Width * .5f);
            float reach = Mathf.Min(length, _walls.Distance(Origin, Direction));
            reach = Mathf.Min(reach, _walls.Distance(Origin + half, Direction));
            reach = Mathf.Min(reach, _walls.Distance(Origin - half, Direction));
            for (int i = 0; i < _walls.Solids.Count; i++)
            {
                Rect wall = _walls.Solids[i];
                for (int corner = 0; corner < 4; corner++)
                {
                    Vector2 offset = new Vector2((corner & 1) == 0 ? wall.xMin : wall.xMax,
                        (corner & 2) == 0 ? wall.yMin : wall.yMax) - Origin;
                    float along = Vector2.Dot(offset, Direction);
                    if (along >= 0 && Mathf.Abs(Vector2.Dot(offset, side)) <= Width * .5f)
                        reach = Mathf.Min(reach, along);
                }
            }
            return reach;
        }

        internal void Launch(double now)
        {
            System.Array.Clear(_hit, 0, _hit.Length);
            _launch = now;
            _distance = 0;
            Flying = Reach > 0 && _speed > 0;
        }

        internal void Reset() => Flying = false;

        internal void Tick(double now)
        {
            if (!Flying) return;
            float next = Mathf.Min(Reach, (float)(now - _launch) * _speed);
            if (next <= _distance) return;
            for (int i = 0; i < _players.Length; i++)
            {
                var player = _players[i];
                if (_hit[i] || !player.IsAlive || _walls.Blocked(Origin, player.Position) ||
                    !RectangleGeometry.Intersects(Front, Direction, next - _distance, Width, player.Position, player.Radius))
                    continue;
                _hit[i] = true;
                player.HitPlayer(_damage, Direction, _push);
            }
            _distance = next;
            Flying = next < Reach;
        }
    }
}
