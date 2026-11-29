namespace PawPawGo.Character
{
    public sealed class CharacterContext
    {
        public CharacterContext(CharacterMotor motor, CharacterStats stats, CharacterVitals vitals)
        {
            Motor = motor;
            Stats = stats;
            Vitals = vitals;
        }

        public CharacterMotor Motor { get; }
        public CharacterStats Stats { get; }
        public CharacterVitals Vitals { get; }
    }
}
