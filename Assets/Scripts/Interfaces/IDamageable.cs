namespace PaperForge.Interfaces
{
    // interface for anything that can take damage or heal
    public interface IDamageable
    {
        int CurrentHP { get; }
        int MaxHP { get; }
        bool IsDead { get; }

        void TakeDamage(int amount, bool isCrit = false);
        void Heal(int amount);
    }
}
