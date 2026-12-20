namespace MMF.Camp
{
    /// <summary>Permanent upgrade effects for one run.</summary>
    public readonly struct CampBonuses
    {
        public int ExtraPlayerHealth { get; }
        public float MoveSpeedMultiplier { get; }
        public int ExtraTruckHealth { get; }
        public float WeaponDamageMultiplier { get; }

        public CampBonuses(CampSave save, int playerHealthPerLevel, float moveSpeedPerLevel,
            int truckHealthPerLevel, float weaponDamagePerLevel)
        {
            ExtraPlayerHealth = save.PlayerHealthLevel * playerHealthPerLevel;
            MoveSpeedMultiplier = 1f + save.MoveSpeedLevel * moveSpeedPerLevel;
            ExtraTruckHealth = save.TruckHealthLevel * truckHealthPerLevel;
            WeaponDamageMultiplier = 1f + save.WeaponDamageLevel * weaponDamagePerLevel;
        }
    }
}
