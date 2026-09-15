using Awaken.TG.Main.Heroes;

namespace SoulAndService
{
    public sealed partial class SoulAndServicePlugin
    {
        private void EnterBorrowedHero(Hero hero)
        {
            // IsEnabled already reflects the native context. Keep the normal cleanup
            // paths alive so the game's own summon dismissal can finish bookkeeping.
            SummonRuntime.Update();
            SoulSalvageRuntime.SuspendForBorrowedHero();
            SummonerPersistenceRuntime.Shutdown();
            SoulforgedRuntime.Update();
        }

        private void LeaveBorrowedHero()
        {
            SummonRuntime.Update();
            SoulSalvageRuntime.RefreshBorrowedHeroItems();
        }
    }
}
