using System;
using System.IO;

namespace GrailFloatingText
{
    internal static class OnceEventLedgerHarness
    {
        internal static void Run(string root)
        {
            TestIdAndRevisionValidation(root);
            TestStatesAndPendingExpiry(root);
            TestSourcePendingLimit(root);
            TestStartIntervalAndReceiptPersistence(root);
            TestSourceResetAndRevision(root);
            TestCancelPendingPreservesReceipts(root);
            TestWriteFailurePausesPendingDeliveries(root);
            TestMalformedLedgerFailsClosed(root);
        }

        private static void TestIdAndRevisionValidation(string root)
        {
            Check(OnceEventLedger.ValidId("source-1.lesson_2"), "valid identifier was rejected");
            Check(!OnceEventLedger.ValidId(""), "empty identifier was accepted");
            Check(!OnceEventLedger.ValidId("Upper"), "uppercase identifier was accepted");
            Check(!OnceEventLedger.ValidId("bad|id"), "delimiter identifier was accepted");
            Check(!OnceEventLedger.ValidId(new string('a', 121)), "oversized identifier was accepted");

            OnceEventLedger ledger = NewLedger(root, "validation");
            Equal("Unavailable", ledger.State("source", "lesson", 0, 0.0f), "zero revision state");
            Check(!ledger.Enqueue("source", "lesson", 0, "text", "icon", 0.0f), "zero revision enqueue");
        }

        private static void TestStatesAndPendingExpiry(string root)
        {
            OnceEventLedger ledger = NewLedger(root, "states");
            Equal("Unseen", ledger.State("source", "lesson", 1, 0.0f), "initial state");
            Check(ledger.Enqueue("source", "lesson", 1, "first", "icon", 0.0f), "initial enqueue");
            Equal("Pending", ledger.State("source", "lesson", 1, 1.0f), "pending state");
            Check(ledger.Enqueue("source", "lesson", 1, "replacement", "icon", 29.0f), "pending dedup");
            Check(ledger.Next(29.0f) != null, "pending candidate disappeared early");
            Check(ledger.Next(30.0f) == null, "deduplicated pending candidate refreshed expiry");
            Equal("Unseen", ledger.State("source", "lesson", 1, 30.0f), "expired candidate consumed receipt");
        }

        private static void TestSourcePendingLimit(string root)
        {
            OnceEventLedger ledger = NewLedger(root, "source-limit");
            Check(ledger.Enqueue("source", "one", 1, "one", "icon", 0.0f), "enqueue one");
            Check(ledger.Enqueue("source", "two", 1, "two", "icon", 1.0f), "enqueue two");
            Check(ledger.Enqueue("source", "three", 1, "three", "icon", 2.0f), "enqueue three");
            Check(ledger.Enqueue("source", "four", 1, "four", "icon", 3.0f), "enqueue four");
            Equal("Unseen", ledger.State("source", "one", 1, 3.0f), "oldest source candidate was not evicted");
            OnceEventLedger.Candidate next = ledger.Next(3.0f);
            Check(next != null && next.Text == "two", "source eviction did not retain the newest three candidates");
        }

        private static void TestStartIntervalAndReceiptPersistence(string root)
        {
            string path = Path.Combine(root, "receipt.txt");
            OnceEventLedger ledger = new OnceEventLedger(path);
            Check(ledger.Enqueue("source", "shown", 1, "shown", "icon", 0.0f), "receipt enqueue");
            OnceEventLedger.Candidate shown = ledger.Next(0.0f);
            Check(shown != null && ledger.MarkShown(shown, 0.0f), "receipt mark shown");
            Equal("Shown", new OnceEventLedger(path).State("source", "shown", 1, 1.0f), "shown receipt did not persist");

            Check(ledger.Enqueue("source", "delayed", 1, "delayed", "icon", 0.0f), "interval enqueue");
            Equal("Unseen", new OnceEventLedger(path).State("source", "delayed", 1, 1.0f), "pending candidate survived restart");
            Check(ledger.Next(9.99f) == null, "source start interval was shorter than ten seconds");
            OnceEventLedger.Candidate delayed = ledger.Next(10.0f);
            Check(delayed != null && delayed.Text == "delayed", "source start interval did not end at ten seconds");
        }

        private static void TestSourceResetAndRevision(string root)
        {
            string path = Path.Combine(root, "reset.txt");
            OnceEventLedger ledger = new OnceEventLedger(path);
            Mark(ledger, "first", "lesson", 1, 0.0f);
            Mark(ledger, "second", "lesson", 1, 0.0f);
            Check(ledger.ResetSource("first"), "source reset failed");

            OnceEventLedger restored = new OnceEventLedger(path);
            Equal("Unseen", restored.State("first", "lesson", 1, 1.0f), "reset source receipt remained");
            Equal("Shown", restored.State("second", "lesson", 1, 1.0f), "reset removed another source receipt");
            Equal("Unseen", restored.State("second", "lesson", 2, 1.0f), "new revision was not unseen");
        }


        private static void TestWriteFailurePausesPendingDeliveries(string root)
        {
            string path = Path.Combine(root, "write-failure.txt");
            Directory.CreateDirectory(path + ".tmp");
            OnceEventLedger ledger = new OnceEventLedger(path);
            Check(ledger.Enqueue("first", "one", 1, "one", "icon", 0.0f), "first write-failure enqueue");
            Check(ledger.Enqueue("second", "two", 1, "two", "icon", 0.0f), "second write-failure enqueue");
            OnceEventLedger.Candidate first = ledger.Next(0.0f);
            Check(first != null && first.Source == "first", "first pending candidate was unavailable before write failure");
            Check(!ledger.MarkShown(first, 0.0f), "forced receipt write failure unexpectedly succeeded");
            Check(ledger.Next(0.0f) == null, "a pending lesson remained deliverable after receipt write failure");
        }
        private static void TestMalformedLedgerFailsClosed(string root)
        {
            string path = Path.Combine(root, "malformed.txt");
            const string malformed = "valid|receipt|0\r\n";
            File.WriteAllText(path, malformed);
            OnceEventLedger ledger = new OnceEventLedger(path);
            Equal("Unavailable", ledger.State("valid", "receipt", 1, 0.0f), "malformed ledger did not fail closed");
            Check(!ledger.Enqueue("valid", "receipt", 1, "text", "icon", 0.0f), "malformed ledger accepted a new lesson");
            Equal(malformed, File.ReadAllText(path), "malformed ledger was altered");
        }

        private static void TestCancelPendingPreservesReceipts(string root)
        {
            string path = Path.Combine(root, "cancel.txt");
            OnceEventLedger ledger = new OnceEventLedger(path);
            Mark(ledger, "first", "shown", 1, 0.0f);
            Check(ledger.Enqueue("first", "pending", 1, "pending", "icon", 0.0f), "first pending enqueue");
            Check(ledger.Enqueue("second", "pending", 1, "pending", "icon", 0.0f), "second pending enqueue");
            ledger.CancelPending("first");
            Equal("Shown", ledger.State("first", "shown", 1, 1.0f), "cancellation removed shown receipt");
            Equal("Unseen", ledger.State("first", "pending", 1, 1.0f), "cancellation retained source pending candidate");
            Equal("Pending", ledger.State("second", "pending", 1, 1.0f), "cancellation removed another source pending candidate");
        }

        private static OnceEventLedger NewLedger(string root, string name)
        {
            return new OnceEventLedger(Path.Combine(root, name + ".txt"));
        }

        private static void Mark(OnceEventLedger ledger, string source, string lesson, int revision, float now)
        {
            Check(ledger.Enqueue(source, lesson, revision, lesson, "icon", now), "mark enqueue " + source);
            OnceEventLedger.Candidate candidate = ledger.Next(now);
            Check(candidate != null && ledger.MarkShown(candidate, now), "mark shown " + source);
        }

        private static void Equal(string expected, string actual, string scenario)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(scenario + ": expected " + expected + ", got " + actual + ".");
            }
        }

        private static void Check(bool condition, string scenario)
        {
            if (!condition) throw new InvalidOperationException("OnceEventLedger test failed: " + scenario + ".");
        }
    }
}
