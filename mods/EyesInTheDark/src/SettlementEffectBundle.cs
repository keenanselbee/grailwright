using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace EyesInTheDark
{
    // This is a clone of one checked game bundle, never an editor for arbitrary assets.
    internal static class SettlementEffectBundle
    {
        internal const string SourceFileName = "9bade1d0abf539a952e42ba3e1a09995.bundle";
        internal const string SourceSha256 = "15ca63453100177c21dc5108ee0349408c814f923623ebaa37de93a124c7720e";
        internal const string EffectName = "VFX_WyrdNight_Runes_Wall";
        internal const string EffectAssetPath = "23cef6eaa5326714dafb7b4b68facb13";
        internal const string SourceCab = "CAB-538f044fefba298d47e176939e8e2269";
        internal const string SourceBundleName = "0fd28b293a88f62c9ce14caf0150330b.bundle";
        private const int MaximumBytes = 64 * 1024 * 1024;
        private const int ObjectOffset = 3922512;
        private const int ObjectSize = 10592;
        private const string ObjectSha256 = "12c5e73a7b5114ec3a6d316f4b13ef9f12eb659c62c206ff43e185965f3573c0";
        private static readonly int[] ColorOffsets = { 3532, 4232, 4248, 4400, 4416 };

        internal sealed class Node
        {
            internal long Offset;
            internal long Size;
            internal uint Flags;
            internal string Name;
        }

        internal sealed class Contents
        {
            internal byte[] Data;
            internal List<Node> Nodes;
        }

        internal static byte[] Create(byte[] source, float red, float green, float blue, float intensity)
        {
            if (source == null || source.Length > MaximumBytes || Hash(source, 0, source.Length) != SourceSha256)
                throw new InvalidDataException("The installed settlement effect bundle is not the supported game asset.");
            if (!Finite(red) || !Finite(green) || !Finite(blue) || red < 0 || green < 0 || blue < 0 ||
                red > 1 || green > 1 || blue > 1 || !Finite(intensity) || intensity < 0 || intensity > 16)
                throw new ArgumentOutOfRangeException("intensity", "Settlement hue and intensity are outside the supported range.");
            float peak = Math.Max(red, Math.Max(green, blue));
            if (peak <= 0) peak = 1;
            Contents contents = Read(source);
            Node asset = contents.Nodes.Find(n => n.Name == SourceCab);
            if (asset == null || ObjectOffset > asset.Size - ObjectSize)
                throw new InvalidDataException("The settlement effect asset layout is unsupported.");
            int objectStart = checked((int)asset.Offset + ObjectOffset);
            if (Hash(contents.Data, objectStart, ObjectSize) != ObjectSha256)
                throw new InvalidDataException("The settlement effect object does not match the checked layout.");
            foreach (int offset in ColorOffsets)
            {
                int start = checked(objectStart + offset);
                float originalPeak = Math.Max(ReadFloat(contents.Data, start),
                    Math.Max(ReadFloat(contents.Data, start + 4), ReadFloat(contents.Data, start + 8)));
                WriteFloat(contents.Data, start, red / peak * originalPeak * intensity);
                WriteFloat(contents.Data, start + 4, green / peak * originalPeak * intensity);
                WriteFloat(contents.Data, start + 8, blue / peak * originalPeak * intensity);
            }
            string identity = Guid.NewGuid().ToString("N");
            ReplaceAscii(contents.Data, SourceCab, "CAB-" + identity);
            foreach (Node node in contents.Nodes) node.Name = node.Name.Replace(SourceCab, "CAB-" + identity);
            ReplaceAscii(contents.Data, SourceBundleName, identity + ".bundle");
            return Write(contents);
        }

        internal static Contents Read(byte[] source)
        {
            if (source == null || source.Length > MaximumBytes) throw new InvalidDataException("Bundle size is unsupported.");
            Reader reader = new Reader(source);
            if (reader.String() != "UnityFS" || reader.U32() != 8 || reader.String() != "5.x.x" || reader.String() != "0.0.0")
                throw new InvalidDataException("UnityFS header is unsupported.");
            if (reader.U64() != (ulong)source.Length) throw new InvalidDataException("Bundle length is inconsistent.");
            int compressedInfoSize = reader.Length();
            int rawInfoSize = reader.Length();
            uint flags = reader.U32();
            if ((flags & ~0x3ffu) != 0 || (flags & 0x80) != 0 || (flags & 0x40) == 0)
                throw new InvalidDataException("UnityFS flags are unsupported.");
            reader.Align16();
            byte[] info = Decode(reader.Bytes(compressedInfoSize), rawInfoSize, flags & 63);
            if ((flags & 0x200) != 0) reader.Align16();
            Reader table = new Reader(info);
            table.Bytes(16); // Source hash is not an authentication mechanism; Create checks SHA-256.
            int blockCount = table.Count(1024);
            List<byte[]> blocks = new List<byte[]>();
            int totalSize = 0;
            for (int i = 0; i < blockCount; i++)
            {
                int rawSize = table.Length();
                int compressedSize = table.Length();
                uint blockFlags = table.U16();
                if ((blockFlags & ~0x7fu) != 0) throw new InvalidDataException("UnityFS block flags are unsupported.");
                if (rawSize > MaximumBytes - totalSize) throw new InvalidDataException("UnityFS data exceeds its bound.");
                totalSize += rawSize;
                blocks.Add(Decode(reader.Bytes(compressedSize), rawSize, blockFlags & 63));
            }
            int nodeCount = table.Count(16);
            if (nodeCount == 0) throw new InvalidDataException("Bundle has no nodes.");
            List<Node> nodes = new List<Node>();
            for (int i = 0; i < nodeCount; i++)
            {
                ulong offset = table.U64();
                ulong size = table.U64();
                uint nodeFlags = table.U32();
                string name = table.String();
                if (offset > (ulong)totalSize || size > (ulong)totalSize - offset || name.Length == 0 || nodes.Exists(n => n.Name == name))
                    throw new InvalidDataException("UnityFS node range or name is invalid.");
                nodes.Add(new Node { Offset = (long)offset, Size = (long)size, Flags = nodeFlags, Name = name });
            }
            if (!table.End || !reader.End) throw new InvalidDataException("Unexpected trailing UnityFS data.");
            byte[] data = new byte[totalSize];
            int destination = 0;
            foreach (byte[] block in blocks)
            {
                Buffer.BlockCopy(block, 0, data, destination, block.Length);
                destination += block.Length;
            }
            return new Contents { Data = data, Nodes = nodes };
        }

        private static byte[] Write(Contents contents)
        {
            byte[] info;
            using (MemoryStream stream = new MemoryStream())
            {
                stream.Write(new byte[16], 0, 16);
                Put(stream, 1, 4);
                Put(stream, (ulong)contents.Data.Length, 4);
                Put(stream, (ulong)contents.Data.Length, 4);
                Put(stream, 0, 2);
                Put(stream, (ulong)contents.Nodes.Count, 4);
                foreach (Node node in contents.Nodes)
                {
                    Put(stream, (ulong)node.Offset, 8);
                    Put(stream, (ulong)node.Size, 8);
                    Put(stream, node.Flags, 4);
                    PutString(stream, node.Name);
                }
                info = stream.ToArray();
            }
            using (MemoryStream stream = new MemoryStream())
            {
                PutString(stream, "UnityFS");
                Put(stream, 8, 4);
                PutString(stream, "5.x.x");
                PutString(stream, "0.0.0");
                Put(stream, (ulong)(48 + info.Length + contents.Data.Length), 8);
                Put(stream, (ulong)info.Length, 4);
                Put(stream, (ulong)info.Length, 4);
                Put(stream, 0x40, 4);
                while (stream.Length % 16 != 0) stream.WriteByte(0);
                stream.Write(info, 0, info.Length);
                stream.Write(contents.Data, 0, contents.Data.Length);
                return stream.ToArray();
            }
        }

        private static byte[] Decode(byte[] source, int expected, uint mode)
        {
            if (mode == 0)
            {
                if (source.Length != expected) throw new InvalidDataException("Uncompressed block length differs.");
                return source;
            }
            if (mode != 2 && mode != 3) throw new InvalidDataException("UnityFS compression is unsupported.");
            return DecodeLz4(source, expected);
        }

        internal static byte[] DecodeLz4(byte[] source, int expected)
        {
            if (source == null || source.Length > MaximumBytes || expected < 0 || expected > MaximumBytes)
                throw new InvalidDataException("LZ4 size exceeds its bound.");
            byte[] result = new byte[expected];
            int input = 0;
            int output = 0;
            while (input < source.Length)
            {
                int token = source[input++];
                int literalCount = ExtendedLength(source, ref input, token >> 4);
                if (literalCount > source.Length - input || literalCount > expected - output)
                    throw new InvalidDataException("LZ4 literals exceed the block.");
                Buffer.BlockCopy(source, input, result, output, literalCount);
                input += literalCount;
                output += literalCount;
                if (input == source.Length) break;
                if (source.Length - input < 2) throw new InvalidDataException("LZ4 match offset is truncated.");
                int distance = source[input] | source[input + 1] << 8;
                input += 2;
                if (distance == 0 || distance > output) throw new InvalidDataException("LZ4 match offset is invalid.");
                int matchCount = ExtendedLength(source, ref input, token & 15);
                if (matchCount > expected - output - 4) throw new InvalidDataException("LZ4 match exceeds the block.");
                matchCount += 4;
                for (int i = 0; i < matchCount; i++) result[output + i] = result[output + i - distance];
                output += matchCount;
            }
            if (output != expected) throw new InvalidDataException("LZ4 output length differs.");
            return result;
        }

        private static int ExtendedLength(byte[] source, ref int position, int length)
        {
            if (length != 15) return length;
            int extra;
            do
            {
                if (position == source.Length) throw new InvalidDataException("LZ4 length is truncated.");
                extra = source[position++];
                if (length > MaximumBytes - extra) throw new InvalidDataException("LZ4 length exceeds its bound.");
                length += extra;
            } while (extra == 255);
            return length;
        }

        private static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }

        private static float ReadFloat(byte[] data, int start)
        {
            byte[] value = new byte[4];
            Buffer.BlockCopy(data, start, value, 0, 4);
            if (!BitConverter.IsLittleEndian) Array.Reverse(value);
            return BitConverter.ToSingle(value, 0);
        }

        private static void WriteFloat(byte[] data, int start, float value)
        {
            byte[] encoded = BitConverter.GetBytes(value);
            if (!BitConverter.IsLittleEndian) Array.Reverse(encoded);
            Buffer.BlockCopy(encoded, 0, data, start, 4);
        }

        private static void ReplaceAscii(byte[] data, string original, string replacement)
        {
            if (original.Length != replacement.Length) throw new InvalidDataException("Identity lengths differ.");
            byte[] needle = Encoding.ASCII.GetBytes(original);
            byte[] changed = Encoding.ASCII.GetBytes(replacement);
            for (int i = 0; i <= data.Length - needle.Length; i++)
            {
                int j = 0;
                while (j < needle.Length && data[i + j] == needle[j]) j++;
                if (j != needle.Length) continue;
                Buffer.BlockCopy(changed, 0, data, i, changed.Length);
                i += changed.Length - 1;
            }
        }

        internal static string Hash(byte[] data, int offset, int length)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data, offset, length)).Replace("-", "").ToLowerInvariant();
        }

        private static void Put(Stream stream, ulong value, int count)
        {
            for (int i = count - 1; i >= 0; i--) stream.WriteByte((byte)(value >> (i * 8)));
        }

        private static void PutString(Stream stream, string value)
        {
            byte[] data = Encoding.ASCII.GetBytes(value);
            stream.Write(data, 0, data.Length);
            stream.WriteByte(0);
        }

        private sealed class Reader
        {
            private readonly byte[] data;
            private int position;
            internal Reader(byte[] value) { data = value; }
            internal bool End { get { return position == data.Length; } }
            internal byte[] Bytes(int length)
            {
                if (length < 0 || length > data.Length - position) throw new InvalidDataException("UnityFS field is truncated.");
                byte[] value = new byte[length];
                Buffer.BlockCopy(data, position, value, 0, length);
                position += length;
                return value;
            }
            internal ulong U64()
            {
                if (data.Length - position < 8) throw new InvalidDataException("UnityFS integer is truncated.");
                ulong value = 0;
                for (int i = 0; i < 8; i++) value = value << 8 | data[position++];
                return value;
            }
            internal uint U32()
            {
                if (data.Length - position < 4) throw new InvalidDataException("UnityFS integer is truncated.");
                uint value = 0;
                for (int i = 0; i < 4; i++) value = value << 8 | data[position++];
                return value;
            }
            internal uint U16()
            {
                if (data.Length - position < 2) throw new InvalidDataException("UnityFS integer is truncated.");
                uint value = (uint)(data[position] << 8 | data[position + 1]);
                position += 2;
                return value;
            }
            internal int Length()
            {
                uint value = U32();
                if (value > MaximumBytes) throw new InvalidDataException("UnityFS length exceeds its bound.");
                return (int)value;
            }
            internal int Count(int maximum)
            {
                uint value = U32();
                if (value > maximum) throw new InvalidDataException("UnityFS count exceeds its bound.");
                return (int)value;
            }
            internal string String()
            {
                int start = position;
                while (position < data.Length && data[position] != 0 && position - start < 256)
                {
                    if (data[position] > 127) throw new InvalidDataException("UnityFS name is not ASCII.");
                    position++;
                }
                if (position == data.Length || position - start >= 256) throw new InvalidDataException("UnityFS name is unterminated.");
                string value = Encoding.ASCII.GetString(data, start, position - start);
                position++;
                return value;
            }
            internal void Align16()
            {
                int padding = (16 - position % 16) % 16;
                if (padding > data.Length - position) throw new InvalidDataException("UnityFS padding is truncated.");
                position += padding;
            }
        }
    }
}
