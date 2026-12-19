using AbilityStudio.Model;
using UnityEngine;
namespace AbilityStudio.Runtime
{
    /// <summary>Pushes targets away from the caster, with facing as the coincident-position fallback.</summary>
    public sealed class KnockbackEffectHandler : IEffectHandler
    {
        /// <inheritdoc/>
        public bool CanHandle(EffectModule effect) => effect is KnockbackEffect;
        /// <inheritdoc/>
        public void Apply(EffectModule effect, EffectContext context)
        {
            if (!(context.Target is IDisplaceable movable)) return;
            if (!context.Target.IsAlive) return;
            var knockback = (KnockbackEffect)effect;
            var delta = Delta(knockback, context.Caster, context.Target.Position, context.AttackDirection);
            if (context.Walls != null) delta = context.Walls.Limit(context.Target.Position, delta, context.Target.Radius);
            if (knockback.Easing == 1 && movable is IBurstDisplaceable burst)
                burst.DisplaceBurst(delta, knockback.Duration);
            else movable.Displace(delta, knockback.Duration);
        }

        internal static Vector3 Delta(KnockbackEffect effect, ISkillCaster caster, Vector3 position, Vector3 attackDirection)
        {
            var direction = effect.DirectionMode == 1 ? attackDirection : position - caster.Position;
            direction.z = 0;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = caster.Rotation * Vector3.right;
                direction.z = 0;
                if (direction.sqrMagnitude < 0.0001f) direction = Vector3.right;
            }
            return direction.normalized * effect.Distance;
        }
    }
}
