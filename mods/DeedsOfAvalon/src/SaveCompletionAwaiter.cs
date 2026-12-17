using Cysharp.Threading.Tasks;

namespace DeedsOfAvalon
{
    internal static class SaveCompletionAwaiter
    {
        internal static async UniTask Complete(UniTask save, SavePublicationState state,
            SavePublicationState.Ticket ticket)
        {
            try
            {
                await save;
                state.Complete(ticket, true);
            }
            catch
            {
                state.Complete(ticket, false);
                throw;
            }
        }
    }
}
