using System;
using System.IO;
using System.Text;
using EyesInTheDark;

internal static class SettlementEffectBundleHarness
{
    private static int assertions;
    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }

    private static void Invalid(Action action, string scenario)
    {
        try { action(); }
        catch (InvalidDataException) { assertions++; return; }
        throw new Exception("Accepted malformed input: " + scenario);
    }

    private static int Mark(byte[] data, bool[] allowed, string text)
    {
        byte[] pattern = Encoding.ASCII.GetBytes(text);
        int count = 0;
        for (int i = 0; i <= data.Length - pattern.Length; i++)
        {
            int j = 0;
            while (j < pattern.Length && data[i + j] == pattern[j]) j++;
            if (j != pattern.Length) continue;
            count++;
            for (int k = 0; k < pattern.Length; k++) allowed[i + k] = true;
        }
        return count;
    }

    private static void Lz4()
    {
        byte[] literals = SettlementEffectBundle.DecodeLz4(new byte[] { 0x30, 65, 66, 67 }, 3);
        Check(Encoding.ASCII.GetString(literals) == "ABC", "Literal block differs.");
        byte[] overlap = SettlementEffectBundle.DecodeLz4(new byte[] { 0x14, 65, 1, 0 }, 9);
        Check(Encoding.ASCII.GetString(overlap) == "AAAAAAAAA", "Overlapping match differs.");
        byte[] repeated = SettlementEffectBundle.DecodeLz4(new byte[] { 0x2f, 65, 66, 2, 0, 1 }, 22);
        Check(Encoding.ASCII.GetString(repeated) == "ABABABABABABABABABABAB", "Extended overlapping match differs.");
        byte[] extended = new byte[18];
        extended[0] = 0xf0;
        extended[1] = 1;
        for (int i = 2; i < extended.Length; i++) extended[i] = 66;
        Check(SettlementEffectBundle.DecodeLz4(extended, 16).Length == 16, "Extended literal length differs.");
        Check(SettlementEffectBundle.DecodeLz4(new byte[0], 0).Length == 0, "Empty block differs.");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[] { 0xf0 }, 16), "truncated extension");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[] { 0xf0, 255 }, 16), "unterminated extension");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[] { 0x20, 65 }, 2), "literal input overrun");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[] { 0x20, 65, 66 }, 1), "literal output overrun");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[] { 0x10, 65, 1 }, 5), "truncated offset");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[] { 0x10, 65, 0, 0 }, 5), "zero offset");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[] { 0x10, 65, 2, 0 }, 5), "out-of-window offset");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[] { 0x1f, 65, 1, 0 }, 20), "truncated match extension");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[] { 0x14, 65, 1, 0 }, 8), "match output overrun");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[] { 0x10, 65 }, 2), "short result");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[0], -1), "negative expected length");
        Invalid(() => SettlementEffectBundle.DecodeLz4(new byte[0], int.MaxValue), "oversized result");
    }

    private static void Main(string[] args)
    {
        Lz4();
        if (args.Length != 2) throw new ArgumentException("Expected read-only source path and owned fixture path.");
        byte[] source = File.ReadAllBytes(args[0]);
        string sourceHash = SettlementEffectBundle.Hash(source, 0, source.Length);
        byte[] clone = SettlementEffectBundle.Create(source, 0.5f, 0.1f, 1, 1.5f);
        byte[] second = SettlementEffectBundle.Create(source, 0.5f, 0.1f, 1, 1.5f);
        byte[] black = SettlementEffectBundle.Create(source, 0, 0, 0, 1);
        SettlementEffectBundle.Contents original = SettlementEffectBundle.Read(source);
        SettlementEffectBundle.Contents changed = SettlementEffectBundle.Read(clone);
        SettlementEffectBundle.Contents another = SettlementEffectBundle.Read(second);
        SettlementEffectBundle.Contents dark = SettlementEffectBundle.Read(black);
        Check(sourceHash == SettlementEffectBundle.SourceSha256, "Unexpected source hash.");
        Check(SettlementEffectBundle.Hash(source, 0, source.Length) == sourceHash, "Source bytes changed.");
        Check(original.Nodes.Count == changed.Nodes.Count && original.Data.Length == changed.Data.Length, "Bundle shape changed.");
        Check(changed.Nodes[0].Name != another.Nodes[0].Name, "Clone identity was reused.");
        bool[] allowed = new bool[original.Data.Length];
        Check(Mark(original.Data, allowed, SettlementEffectBundle.SourceBundleName) == 2, "Checked bundle identity count differs.");
        Mark(original.Data, allowed, SettlementEffectBundle.SourceCab);
        int[] offsets = { 3926044, 3926744, 3926760, 3926912, 3926928 };
        foreach (int offset in offsets)
        {
            float peak = Math.Max(BitConverter.ToSingle(original.Data, offset),
                Math.Max(BitConverter.ToSingle(original.Data, offset + 4), BitConverter.ToSingle(original.Data, offset + 8)));
            float[] rgb = { 0.5f, 0.1f, 1 };
            for (int c = 0; c < 3; c++)
            {
                Check(BitConverter.ToSingle(changed.Data, offset + c * 4) == rgb[c] * peak * 1.5f, "HDR hue differs.");
                Check(BitConverter.ToSingle(dark.Data, offset + c * 4) == 0, "Black hue differs.");
            }
            for (int i = 0; i < 12; i++) allowed[offset + i] = true;
        }
        int differences = 0;
        for (int i = 0; i < allowed.Length; i++)
        {
            if (original.Data[i] == changed.Data[i]) continue;
            differences++;
            if (!allowed[i]) throw new Exception("Unrelated serialized byte changed at " + i);
        }
        Check(differences > 0, "Clone has no changes.");
        for (int i = 0; i < original.Nodes.Count; i++)
        {
            Check(original.Nodes[i].Offset == changed.Nodes[i].Offset && original.Nodes[i].Size == changed.Nodes[i].Size &&
                original.Nodes[i].Flags == changed.Nodes[i].Flags, "Node layout changed.");
        }
        byte[] bad = (byte[])source.Clone();
        bad[bad.Length - 1] ^= 1;
        Invalid(() => SettlementEffectBundle.Create(bad, 1, 0, 1, 1), "source hash mismatch");
        Invalid(() => SettlementEffectBundle.Create(null, 1, 0, 1, 1), "null source");
        try { SettlementEffectBundle.Create(source, float.NaN, 0, 1, 1); throw new Exception("Accepted NaN hue."); }
        catch (ArgumentOutOfRangeException) { assertions++; }
        try { SettlementEffectBundle.Create(source, 1, 0, 1, float.PositiveInfinity); throw new Exception("Accepted infinite intensity."); }
        catch (ArgumentOutOfRangeException) { assertions++; }
        byte[] truncated = new byte[43];
        Buffer.BlockCopy(source, 0, truncated, 0, truncated.Length);
        Invalid(() => SettlementEffectBundle.Read(truncated), "truncated header");
        byte[] unsupported = (byte[])source.Clone();
        unsupported[43] = 0x41;
        Invalid(() => SettlementEffectBundle.Read(unsupported), "unsupported compression");
        File.WriteAllBytes(args[1], clone);
        Console.WriteLine("Managed bundle checks passed: " + assertions + " assertions; " + differences +
            " allowed serialized bytes changed; clone " + clone.Length + " bytes; source SHA256 " + sourceHash + ".");
    }
}
