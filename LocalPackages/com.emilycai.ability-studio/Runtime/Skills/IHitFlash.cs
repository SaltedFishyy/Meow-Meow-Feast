namespace AbilityStudio.Runtime
{
    /// <summary>Allows hit feedback to shorten or replace the target's default flash.</summary>
    public interface IHitFlash
    {
        void Flash(float seconds);
    }
}
