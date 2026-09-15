using System;
using System.IO;

namespace SoulAndService
{
    internal static class RaisedPersistenceCodecTests
    {
        internal static void Run()
        {
            // Generated once using the exact writer and snapshot class from
            // checkpoint 93a03c0. Future runs need neither Git nor an old writer.
            string historical = File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory, "raised-persistence-v4.txt")).Trim();
            int version;
            RaisedPersistenceSnapshot[] loaded =
                RaisedPersistenceCodecUnderTest.DeserializeRaisedPersistencePayload(
                    historical, out version);
            RaisedPersistenceSnapshot expected = ExpectedHistoricalRecord();
            Check(version == 4 && loaded.Length == 1,
                "Historical v4 record/version changed.");
            Check(RaisedPersistenceCodecUnderTest.AreEquivalentRaisedPersistenceSnapshots(
                expected, loaded[0]), "Historical investment, rank or High Soul fields changed.");
            Check(loaded[0].SummonerState == null,
                "Historical saves must not invent descendant state.");
            Check(RaisedPersistenceCodecUnderTest.IsValidRaisedPersistenceSnapshot(loaded[0]),
                "Historical record failed current validation.");

            expected.SummonerState = UnityEngine.JsonUtility.ToJson(new SummonerSnapshot
            {
                Version = 1,
                Cooldowns = new[] { new SummonerCooldownSnapshot
                {
                    TemplateGuid = "563a22cd1e62aee44bc418ddeb9913c3", Remaining = 12.5f
                } },
                Children = new[] { new SummonerChildSnapshot
                {
                    OwnerIndex = -1,
                    TemplateGuid = "563a22cd1e62aee44bc418ddeb9913c3",
                    NpcTemplateGuid = "11111111111111111111111111111111",
                    HealthFraction = 0.35f,
                    Cooldowns = new SummonerCooldownSnapshot[0]
                } }
            });
            RaisedPersistenceSnapshot pending = new RaisedPersistenceSnapshot
            {
                Phase = 0, SourceId = "pending-source", SourceInteractability = "Hidden",
                InvestedSoulVigor = 25, EmpowermentSoulVigorInvestment = 5
            };
            string current = RaisedPersistenceCodecUnderTest.SerializeRaisedPersistencePayload(
                new[] { expected, pending });
            loaded = RaisedPersistenceCodecUnderTest.DeserializeRaisedPersistencePayload(
                current, out version);
            Check(version == 5 && loaded.Length == 2,
                "Current v5 record/version changed.");
            Check(RaisedPersistenceCodecUnderTest.AreEquivalentRaisedPersistenceSnapshots(
                expected, loaded[0]) &&
                RaisedPersistenceCodecUnderTest.AreEquivalentRaisedPersistenceSnapshots(
                pending, loaded[1]), "Current codec lost host or descendant state.");

            byte[] bytes = Convert.FromBase64String(current.Substring(7));
            byte[] unsupported = (byte[])bytes.Clone();
            BitConverter.GetBytes(99).CopyTo(unsupported, 4);
            RejectRead(unsupported, "Unsupported version accepted.");
            byte[] tooMany = (byte[])bytes.Clone();
            BitConverter.GetBytes(257).CopyTo(tooMany, 8);
            RejectRead(tooMany, "Excessive record count accepted.");
            byte[] trailing = new byte[bytes.Length + 1];
            bytes.CopyTo(trailing, 0);
            RejectRead(trailing, "Trailing bytes accepted.");
            Array.Resize(ref bytes, bytes.Length - 1);
            RejectRead(bytes, "Truncated record accepted.");
            expected.SourceDisplayName = new string('x', 16385);
            Reject(() => RaisedPersistenceCodecUnderTest.SerializeRaisedPersistencePayload(
                new[] { expected }), "Oversized string accepted.");
            expected.SourceDisplayName = "valid";
            expected.SummonerState = "invalid-json";
            Reject(() => RaisedPersistenceCodecUnderTest.SerializeRaisedPersistencePayload(
                new[] { expected }), "Invalid descendant snapshot accepted.");
            Console.WriteLine("Raised persistence codec: historical v4 and current v5 passed.");
        }

        private static RaisedPersistenceSnapshot ExpectedHistoricalRecord()
        {
            return new RaisedPersistenceSnapshot
            {
                Phase = 1, SourceId = "fixture-source-v4", SourceInteractability = "Inactive",
                SpawnTemplateGuid = "563a22cd1e62aee44bc418ddeb9913c3",
                SourceDisplayName = "Historical empowered summoner",
                CorpseFingerprint = "fixture-corpse-v4", Quality01 = 0.75f, QualityTier = 3,
                InvestedSoulVigor = 125, NativeSoulVigor = 40, HealthFraction = 0.375f,
                SoulforgedOriginalMaximumHealth = 360f, SoulforgedDamageDealt = 1234.5f,
                SoulforgedRank = 7, EmpowermentMultiplier = 1.25f,
                EmpowermentSoulVigorInvestment = 45, IsMiniboss = true,
                HighSoulFingerprint = "fixture-high-soul-v4", HighSoulExtractionValue = 120,
                HighSoulServiceCycle = 2
            };
        }

        private static void RejectRead(byte[] bytes, string message)
        {
            Reject(() =>
            {
                int version;
                RaisedPersistenceCodecUnderTest.DeserializeRaisedPersistencePayload(
                    "SASRP2:" + Convert.ToBase64String(bytes), out version);
            }, message);
        }

        private static void Reject(Action action, string message)
        {
            try { action(); }
            catch (InvalidDataException) { return; }
            catch (EndOfStreamException) { return; }
            catch (InvalidOperationException) { return; }
            throw new Exception(message);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }
    }
}
