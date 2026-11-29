using System.Buffers.Binary;
using System.Text;

namespace LightsOut.Host;

/// <summary>Browser native-messaging framing: 4-byte little-endian length + UTF-8 JSON.</summary>
internal static class NativeMessaging
{
    private const int MaxMessage = 1024 * 1024;
    private static readonly object WriteLock = new();
    private static readonly Stream In = Console.OpenStandardInput();
    private static readonly Stream Out = Console.OpenStandardOutput();

    /// <summary>Returns null on EOF or any read error.</summary>
    public static string? Read()
    {
        try
        {
            Span<byte> hdr = stackalloc byte[4];
            if (!ReadExact(hdr)) return null;
            uint len = BinaryPrimitives.ReadUInt32LittleEndian(hdr);
            if (len > MaxMessage) return null;
            var buf = new byte[len];
            if (!ReadExact(buf)) return null;
            return Encoding.UTF8.GetString(buf);
        }
        catch { return null; }
    }

    private static bool ReadExact(Span<byte> dst)
    {
        int got = 0;
        while (got < dst.Length)
        {
            int n = In.Read(dst.Slice(got));
            if (n <= 0) return false;
            got += n;
        }
        return true;
    }

    public static void Write(string json)
    {
        byte[] body = Encoding.UTF8.GetBytes(json);
        byte[] frame = new byte[4 + body.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(frame, (uint)body.Length);
        body.CopyTo(frame, 4);
        lock (WriteLock)
        {
            try { Out.Write(frame); Out.Flush(); } catch { }
        }
    }
}
