namespace MMF.Combat
{
    /// <summary>Starts a world customer's condition clock permanently on first contact.</summary>
    public sealed class CustomerEncounter
    {
        private readonly CustomerCondition _condition;

        public CustomerEncounter(CustomerCondition condition) => _condition = condition;

        /// <summary>Whether visibility still needs checking.</summary>
        public bool Waiting { get; private set; } = true;

        /// <summary>Records contact even if the customer is dropped before the next tick.</summary>
        public void Meet() => Waiting = false;

        /// <summary>Advances only time spent after the first encounter.</summary>
        public void Tick(bool visibleOrHit, float deltaTime, float rate)
        {
            if (visibleOrHit) Meet();
            if (!Waiting) _condition.Tick(deltaTime, rate);
        }
    }
}
