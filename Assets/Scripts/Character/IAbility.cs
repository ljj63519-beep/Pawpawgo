namespace PawPawGo.Character
{
    public interface IAbility
    {
        void Tick(CharacterContext context, in CharacterIntent intent, float deltaTime);
    }
}
