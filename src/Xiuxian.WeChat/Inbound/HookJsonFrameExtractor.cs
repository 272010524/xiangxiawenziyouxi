using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

namespace Xiuxian.WeChat.Inbound;

/// <summary>
/// 从 TCP 流中提取完整 JSON 帧（兼容长度前缀、HTTP 信封、换行分隔、UTF-16、裸 JSON）。
/// </summary>
public static class HookJsonFrameExtractor
{
    private const int MaxFrameBytes = 8 * 1024 * 1024;

    public static void Append(List<byte> buffer, ReadOnlySpan<byte> chunk)
    {
        if (chunk.IsEmpty) return;
        buffer.AddRange(chunk.ToArray());
    }

    /// <summary>无长度前缀时，尝试把缓冲区中所有完整 JSON 对象取出。</summary>
    public static void TryDispatchRawJson(List<byte> buffer, out List<string> frames)
    {
        frames = new List<string>();
        var guard = 0;
        while (buffer.Count > 0 && guard++ < 64)
        {
            TryNormalizeBuffer(buffer);
            if (!TryTakeJsonObject(buffer, out var json))
                break;
            frames.Add(json);
        }
    }

    public static List<string> ExtractFrames(List<byte> buffer)
    {
        var frames = new List<string>();
        var guard = 0;
        while (buffer.Count > 0 && guard++ < 256)
        {
            TryNormalizeBuffer(buffer);

            if (TryTakeLengthPrefixed(buffer, littleEndian: true, out var le))
            {
                frames.Add(le);
                continue;
            }

            if (TryTakeLengthPrefixed(buffer, littleEndian: false, out var be))
            {
                frames.Add(be);
                continue;
            }

            if (TryTakeLineDelimited(buffer, out var line))
            {
                frames.Add(line);
                continue;
            }

            if (TryTakeNullTerminated(buffer, out var nul))
            {
                frames.Add(nul);
                continue;
            }

            if (TryTakeJsonObject(buffer, out var json))
            {
                frames.Add(json);
                continue;
            }

            break;
        }

        return frames;
    }

    /// <summary>剥离 HTTP 风格信封、UTF-16、BOM、GZIP，并跳到 JSON 起始。</summary>
    public static void TryNormalizeBuffer(List<byte> buffer)
    {
        if (buffer.Count == 0) return;

        if (TryDecompressGzip(buffer))
            return;

        if (TryConvertUtf16LeToUtf8(buffer))
            return;

        TryStripHttpEnvelope(buffer);
        SkipLeadingNoiseToJson(buffer);
    }

    private static bool TryTakeLengthPrefixed(List<byte> buffer, bool littleEndian, out string frame)
    {
        frame = "";
        if (buffer.Count < 4) return false;

        var len = littleEndian
            ? BitConverter.ToInt32([buffer[0], buffer[1], buffer[2], buffer[3]], 0)
            : (buffer[0] << 24) | (buffer[1] << 16) | (buffer[2] << 8) | buffer[3];

        if (len <= 0 || len > MaxFrameBytes) return false;
        if (buffer.Count < 4 + len) return false;

        var payload = buffer.GetRange(4, len);
        buffer.RemoveRange(0, 4 + len);
        frame = DecodeUtf8(payload);
        return frame.Length > 0;
    }

    private static bool TryTakeLineDelimited(List<byte> buffer, out string frame)
    {
        frame = "";
        var idx = buffer.IndexOf((byte)'\n');
        if (idx < 0) return false;

        var lineBytes = buffer.GetRange(0, idx);
        buffer.RemoveRange(0, idx + 1);
        while (lineBytes.Count > 0 && (lineBytes[^1] == '\r' || lineBytes[^1] == '\n'))
            lineBytes.RemoveAt(lineBytes.Count - 1);

        frame = DecodeUtf8(lineBytes);
        return frame.Length > 0;
    }

    private static bool TryTakeNullTerminated(List<byte> buffer, out string frame)
    {
        frame = "";
        var idx = buffer.IndexOf((byte)0);
        if (idx < 0) return false;

        var payload = buffer.GetRange(0, idx);
        buffer.RemoveRange(0, idx + 1);
        frame = DecodeUtf8(payload);
        return frame.Length > 0;
    }

    private static bool TryTakeJsonObject(List<byte> buffer, out string frame)
    {
        frame = "";
        SkipLeadingNoiseToJson(buffer);
        if (buffer.Count == 0 || buffer[0] is not ((byte)'{' or (byte)'['))
            return false;

        var depth = 0;
        var inString = false;
        var escape = false;
        var open = (char)buffer[0];
        var close = open == '{' ? '}' : ']';

        for (var i = 0; i < buffer.Count; i++)
        {
            var c = (char)buffer[i];
            if (inString)
            {
                if (escape) escape = false;
                else if (c == '\\') escape = true;
                else if (c == '"') inString = false;
                continue;
            }

            if (c == '"')
            {
                inString = true;
                continue;
            }

            if (c == open) depth++;
            else if (c == close)
            {
                depth--;
                if (depth == 0)
                {
                    var len = i + 1;
                    var slice = buffer.GetRange(0, len);
                    buffer.RemoveRange(0, len);
                    frame = DecodeUtf8(slice);
                    return frame.Length > 0;
                }
            }
        }

        if (buffer.Count > MaxFrameBytes)
            buffer.Clear();

        return false;
    }

    private static void TryStripHttpEnvelope(List<byte> buffer)
    {
        if (buffer.Count < 8) return;

        ReadOnlySpan<byte> put = "PUT "u8;
        ReadOnlySpan<byte> post = "POST "u8;
        ReadOnlySpan<byte> patch = "PATCH "u8;
        var span = CollectionsMarshal.AsSpan(buffer);
        if (!span.StartsWith(put) && !span.StartsWith(post) && !span.StartsWith(patch))
            return;

        var sepCrlf = FindSequence(span, "\r\n\r\n"u8);
        if (sepCrlf >= 0)
        {
            buffer.RemoveRange(0, sepCrlf + 4);
            return;
        }

        var sepLf = FindSequence(span, "\n\n"u8);
        if (sepLf >= 0)
            buffer.RemoveRange(0, sepLf + 2);
    }

    private static void SkipLeadingNoiseToJson(List<byte> buffer)
    {
        while (buffer.Count > 0)
        {
            if (buffer[0] is (byte)'{' or (byte)'[')
                return;

            if (buffer[0] == 0xEF && buffer.Count >= 3 && buffer[1] == 0xBB && buffer[2] == 0xBF)
            {
                buffer.RemoveRange(0, 3);
                continue;
            }

            var idx = -1;
            for (var i = 0; i < buffer.Count; i++)
            {
                if (buffer[i] is (byte)'{' or (byte)'[')
                {
                    idx = i;
                    break;
                }
            }

            if (idx < 0)
            {
                if (buffer.Count > 64 * 1024)
                    buffer.Clear();
                return;
            }

            if (idx > 0)
                buffer.RemoveRange(0, idx);
            return;
        }
    }

    private static bool TryConvertUtf16LeToUtf8(List<byte> buffer)
    {
        if (buffer.Count < 4) return false;

        if (buffer[0] == 0xFF && buffer[1] == 0xFE)
        {
            var text = Encoding.Unicode.GetString(buffer.ToArray(), 2, buffer.Count - 2);
            ReplaceBufferWithUtf8(buffer, text);
            return true;
        }

        var sample = Math.Min(buffer.Count, 200);
        var zeroAtOdd = 0;
        for (var i = 1; i < sample; i += 2)
        {
            if (buffer[i] == 0) zeroAtOdd++;
        }

        if (zeroAtOdd < sample / 4) return false;

        var utf16 = Encoding.Unicode.GetString(buffer.ToArray());
        if (!utf16.Contains('{') && !utf16.Contains('[')) return false;

        ReplaceBufferWithUtf8(buffer, utf16);
        return true;
    }

    private static bool TryDecompressGzip(List<byte> buffer)
    {
        if (buffer.Count < 10 || buffer[0] != 0x1F || buffer[1] != 0x8B)
            return false;

        try
        {
            using var input = new MemoryStream(buffer.ToArray());
            using var gzip = new GZipStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            gzip.CopyTo(output);
            buffer.Clear();
            buffer.AddRange(output.ToArray());
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void ReplaceBufferWithUtf8(List<byte> buffer, string text)
    {
        buffer.Clear();
        buffer.AddRange(Encoding.UTF8.GetBytes(text));
    }

    private static int FindSequence(ReadOnlySpan<byte> haystack, ReadOnlySpan<byte> needle)
    {
        for (var i = 0; i <= haystack.Length - needle.Length; i++)
        {
            if (haystack.Slice(i, needle.Length).SequenceEqual(needle))
                return i;
        }
        return -1;
    }

    private static string DecodeUtf8(List<byte> bytes)
    {
        if (bytes.Count == 0) return "";
        var s = Encoding.UTF8.GetString(bytes.ToArray()).Trim();
        if (s.Length == 0) return "";
        if (s[0] is '{' or '[') return s;
        return "";
    }
}
