using UnityEngine;

namespace MMF.Combat
{
    /// <summary>The encounter owns the live front so killing its caster cannot hide it.</summary>
    internal sealed class EnemyWaveView
    {
        private readonly EnemyShockwave _wave;
        private readonly LineRenderer _line;

        internal EnemyWaveView(Transform parent, EnemyShockwave wave, Material material)
        {
            _wave = wave;
            _line = new GameObject("Shockwave").AddComponent<LineRenderer>();
            _line.transform.SetParent(parent, false);
            _line.enabled = false;
            _line.positionCount = 2;
            _line.widthMultiplier = .15f;
            _line.sortingOrder = 1;
            _line.sharedMaterial = material;
            _line.startColor = _line.endColor = new Color(1f, .5f, .06f);
        }

        internal void Tick(double now)
        {
            _wave.Tick(now);
            _line.enabled = _wave.Flying;
            if (!_wave.Flying) return;
            Vector3 half = Vector2.Perpendicular(_wave.Direction) * (_wave.Width * .5f);
            Vector3 front = (Vector3)_wave.Front + Vector3.back * .04f;
            _line.SetPosition(0, front - half);
            _line.SetPosition(1, front + half);
        }
    }
}
