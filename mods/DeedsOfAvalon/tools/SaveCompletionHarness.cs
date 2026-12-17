using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace DeedsOfAvalon
{
    internal static class SaveCompletionHarness
    {
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        public static void Main()
        {
            var state = new SavePublicationState();
            int published = 0;
            int publicationThread = 0;
            int drainThread = Thread.CurrentThread.ManagedThreadId;
            var ticket = state.Begin("slot-a", () => { published++; publicationThread = Thread.CurrentThread.ManagedThreadId; });
            var completion = new UniTaskCompletionSource();
            Task observed = SaveCompletionAwaiter.Complete(completion.Task, state, ticket).AsTask();
            Check(published == 0 && !observed.IsCompleted, "save cannot publish before native task completion");
            Task.Run(() => completion.TrySetResult()).GetAwaiter().GetResult();
            observed.GetAwaiter().GetResult();
            Check(published == 0, "worker completion must enqueue, not publish");
            state.Complete(ticket, true);
            state.Drain();
            state.Drain();
            Check(published == 1 && publicationThread == drainThread, "success publishes once on drain thread");

            ticket = state.Begin("failed-native", () => published++);
            state.Fail("failed-native");
            SaveCompletionAwaiter.Complete(UniTask.CompletedTask, state, ticket).AsTask().GetAwaiter().GetResult();
            state.Drain();
            Check(published == 1, "native failure returning normally cannot publish");

            ticket = state.Begin("exception", () => published++);
            var expected = new InvalidOperationException("native save failure");
            bool propagated = false;
            try
            {
                SaveCompletionAwaiter.Complete(UniTask.FromException(expected), state, ticket).AsTask().GetAwaiter().GetResult();
            }
            catch (InvalidOperationException error) { propagated = ReferenceEquals(error, expected); }
            state.Drain();
            Check(propagated && published == 1, "native exception must propagate without publication");

            ticket = state.Begin("cancelled", () => published++);
            bool cancelled = false;
            try
            {
                SaveCompletionAwaiter.Complete(UniTask.FromCanceled(new CancellationToken(true)), state, ticket)
                    .AsTask().GetAwaiter().GetResult();
            }
            catch (OperationCanceledException) { cancelled = true; }
            state.Drain();
            Check(cancelled && published == 1, "cancellation must propagate without publication");

            var a = state.Begin("a", () => published += 10);
            var b = state.Begin("b", () => published += 100);
            state.Fail("b");
            state.Complete(a, true);
            state.Complete(b, true);
            state.Drain();
            Check(published == 11, "a failing slot cannot contaminate another slot's captured callback");

            var stale = state.Begin("same-slot", () => published += 1000);
            var newer = state.Begin("same-slot", () => published += 10000);
            state.Complete(stale, true);
            state.Complete(newer, true);
            state.Drain();
            Check(published == 10011, "a superseded pending save cannot publish a stale snapshot");

            ticket = state.Begin("shutdown", () => published++);
            state.Complete(ticket, true);
            var late = state.Begin("late", () => published++);
            state.Clear();
            state.Complete(late, true);
            state.Drain();
            Check(published == 10011, "shutdown clears queued and in-flight publications");
            Console.WriteLine("Save completion executable checks passed: async success, native failure, exception, cancellation, exactly once, thread, slot isolation, supersession and shutdown.");
        }
    }
}
