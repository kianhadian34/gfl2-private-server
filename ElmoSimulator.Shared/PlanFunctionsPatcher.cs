using System;
using System.Collections.Generic;
using System.IO;

namespace ElmoSimulator.Setup;

/// <summary>
/// Releases the post-Cecilia dolls in a client's <c>PlanFunctionsData.bytes</c> by rewriting the
/// 2050 placeholder timestamps in place.
/// </summary>
/// <remarks>
/// <para>
/// The client's doll visibility gate is <c>PlanFunctionsData</c> (f4 = start_time) — see audit P601.
/// Eagletta 1081, Agent 1083 and Colphne Doppelgaenger 1084 carry <c>2050-01-01</c> placeholders, so
/// their rows are rewritten to a date before the server clock pin. The rows keep their original
/// varint width (5 bytes), so no record or header offset moves.
/// </para>
/// <para>
/// This is a port of the one-off patch applied to the live client at P601 — the machines that install
/// the game do not have Python. Only the file under the selected game folder is ever touched.
/// </para>
/// </remarks>
public static class PlanFunctionsPatcher
{
    /// <summary>2027-01-15 08:00 UTC — after Cecilia (2026-12-31) and before <see cref="InstallerService.ServerClockPin"/>.</summary>
    public const long ReleaseTime = 1800000000;

    private const long PlaceholderThreshold = 2_000_000_000;

    /// <summary>
    /// The PlanFunctionsData row ids belonging to Eagletta 1081, Agent 1083 and Colphne 1084 (their doll
    /// rows, weapons, costumes, skills, keys, titles and avatars in table set 1245937 — 76 rows).
    /// </summary>
    private static readonly HashSet<uint> FutureDollRows =
    [
        41081, 41083, 41084,
        251081, 251083, 251084,
        291081, 291083,
        301081, 301083, 301084,
        610811, 610812, 610813, 610831, 610832, 610833, 610843,
        923411, 923413, 923414, 923511, 923513,
        1121282, 1121283, 1121284, 1121291, 1121293,
        1121511, 1121513, 1121514, 1121811, 1121813,
        1224317, 1224319, 1224403, 1224408, 2725041, 2725045,
        31208101, 31208102, 31208103, 31208104, 31208105, 31208106,
        31208301, 31208302, 31208303, 31208304, 31208305, 31208306,
        31208401, 31208402, 31208403, 31208404, 31208405, 31208406,
        31901081, 31901083, 31901084, 31911081, 31911083,
        73111585, 73111633, 73111674, 73111675, 73115605, 73115665, 73115715,
        74331635, 74335655, 87331635, 87331655,
        231108101, 231108301, 231108400,
    ];

    public sealed record Report(bool Ok, int Found, int Changed, string? Backup, string Message);

    /// <summary>
    /// Rewrite every future-doll <c>start_time</c> that is still a 2050 placeholder to
    /// <paramref name="releaseTime"/>, keeping the varint width. Idempotent.
    /// </summary>
    public static Report Patch(string path, long releaseTime = ReleaseTime, bool dryRun = false)
    {
        if (!File.Exists(path))
            return new Report(false, 0, 0, null, $"not found: {path}");

        byte[] data;
        try
        {
            data = File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new Report(false, 0, 0, null,
                $"cannot read {path} ({ex.GetType().Name}) — close the game first, it holds the table open");
        }

        int bodyStart;
        try
        {
            if (data.Length < 8) return new Report(false, 0, 0, null, "file too small to be a table");
            int headerSize = BitConverter.ToInt32(data, 0);
            if (headerSize <= 0 || 4 + headerSize > data.Length)
                return new Report(false, 0, 0, null, $"implausible header length {headerSize}");
            bodyStart = 4 + headerSize;
        }
        catch (Exception ex)
        {
            return new Report(false, 0, 0, null, $"table did not parse ({ex.GetType().Name}: {ex.Message})");
        }

        List<(int At, byte[] Bytes)> writes = [];
        int found = 0;
        try
        {
            int pos = bodyStart;
            while (pos < data.Length)
            {
                if (data[pos] != 0x0A) break;
                (long rowLength, int after) = ReadVarint(data, pos + 1);
                int rowStart = after;
                int rowEnd = rowStart + (int)rowLength;
                if (rowLength <= 0 || rowEnd > data.Length) break;

                uint? rowId = null;
                long startTime = 0;
                int startAt = -1, startWidth = 0;

                int fieldPos = rowStart;
                while (fieldPos < rowEnd)
                {
                    (long tag, int afterTag) = ReadVarint(data, fieldPos);
                    int number = (int)(tag >> 3);
                    int wire = (int)(tag & 7);
                    fieldPos = afterTag;
                    if (wire == 0)
                    {
                        int valueAt = fieldPos;
                        (long value, int afterValue) = ReadVarint(data, fieldPos);
                        fieldPos = afterValue;
                        if (number == 1) rowId = (uint)value;
                        else if (number == 4)
                        {
                            startTime = value;
                            startAt = valueAt;
                            startWidth = afterValue - valueAt;
                        }
                    }
                    else if (wire == 2)
                    {
                        (long length, int afterLength) = ReadVarint(data, fieldPos);
                        fieldPos = afterLength + (int)length;
                    }
                    else if (wire == 1) fieldPos += 8;
                    else if (wire == 5) fieldPos += 4;
                    else break;
                }

                if (rowId is uint id && FutureDollRows.Contains(id))
                {
                    found++;
                    if (startAt >= 0 && startTime >= PlaceholderThreshold)
                    {
                        if (!TryEncode(releaseTime, startWidth, out byte[]? encoded))
                        {
                            return new Report(false, found, 0, null,
                                $"cannot encode {releaseTime} in {startWidth} bytes for row {id}");
                        }
                        writes.Add((startAt, encoded));
                    }
                }

                pos = rowEnd;
            }
        }
        catch (Exception ex)
        {
            return new Report(false, found, 0, null,
                $"table did not parse ({ex.GetType().Name}: {ex.Message})");
        }

        if (found == 0)
            return new Report(false, 0, 0, null, "no future-doll rows found — unsupported table set");

        if (writes.Count == 0)
            return new Report(true, found, 0, null, $"nothing to do — {found} future-doll rows already released");

        if (dryRun)
            return new Report(true, found, writes.Count, null,
                $"dry run: {writes.Count} start_time value(s) would move to {releaseTime}");

        string backup = $"{path}.pre-future-doll-{DateTime.Now:yyyyMMddHHmmss}.bak";
        for (int n = 2; File.Exists(backup); n++)
            backup = $"{path}.pre-future-doll-{DateTime.Now:yyyyMMddHHmmss}-{n}.bak";
        try
        {
            File.Copy(path, backup, overwrite: false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new Report(false, found, writes.Count, null, $"cannot write backup {backup} ({ex.Message})");
        }

        byte[] patched = (byte[])data.Clone();
        foreach ((int at, byte[] bytes) in writes)
        {
            if (at < 0 || at + bytes.Length > patched.Length)
                return new Report(false, found, 0, backup, "write offset outside the table");
            Array.Copy(bytes, 0, patched, at, bytes.Length);
        }

        try
        {
            File.WriteAllBytes(path, patched);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new Report(false, found, 0, backup,
                $"cannot write {path} ({ex.GetType().Name}) — close the game and try again");
        }

        if (patched.Length != data.Length)
        {
            File.Copy(backup, path, overwrite: true);
            return new Report(false, found, 0, backup, "patched size differs from original — backup restored");
        }

        PlanFunctionsPatcherVerification check = Verify(path, releaseTime);
        if (!check.Ok)
        {
            File.Copy(backup, path, overwrite: true);
            return new Report(false, found, 0, backup, $"verification failed ({check.Message}) — backup restored");
        }

        return new Report(true, found, writes.Count, backup,
            $"{writes.Count} start_time value(s) released to {releaseTime} (backup: {Path.GetFileName(backup)})");
    }

    private readonly record struct PlanFunctionsPatcherVerification(bool Ok, string Message);

    private static PlanFunctionsPatcherVerification Verify(string path, long releaseTime)
    {
        byte[] data = File.ReadAllBytes(path);
        if (data.Length < 8) return new( false, "too small");
        int headerSize = BitConverter.ToInt32(data, 0);
        if (headerSize <= 0 || 4 + headerSize > data.Length) return new(false, "bad header");
        int pos = 4 + headerSize, found = 0;
        try
        {
            while (pos < data.Length)
            {
                if (data[pos] != 0x0A) break;
                (long rowLength, int after) = ReadVarint(data, pos + 1);
                int rowStart = after, rowEnd = rowStart + (int)rowLength;
                if (rowLength <= 0 || rowEnd > data.Length) break;
                uint? id = null;
                long startTime = 0;
                int fieldPos = rowStart;
                while (fieldPos < rowEnd)
                {
                    (long tag, int afterTag) = ReadVarint(data, fieldPos);
                    int number = (int)(tag >> 3), wire = (int)(tag & 7);
                    fieldPos = afterTag;
                    if (wire == 0)
                    {
                        (long value, int afterValue) = ReadVarint(data, fieldPos);
                        fieldPos = afterValue;
                        if (number == 1) id = (uint)value;
                        else if (number == 4) startTime = value;
                    }
                    else if (wire == 2)
                    {
                        (long length, int afterLength) = ReadVarint(data, fieldPos);
                        fieldPos = afterLength + (int)length;
                    }
                    else if (wire == 1) fieldPos += 8;
                    else if (wire == 5) fieldPos += 4;
                    else break;
                }
                if (id is uint rid && FutureDollRows.Contains(rid))
                {
                    found++;
                    if (startTime >= PlaceholderThreshold)
                        return new(false, $"row {rid} still has start_time {startTime}");
                }
                pos = rowEnd;
            }
        }
        catch (Exception ex)
        {
            return new(false, $"{ex.GetType().Name}: {ex.Message}");
        }
        if (found == 0) return new(false, "no future-doll rows after patch");
        return new(true, $"{found} future-doll rows checked, new time {releaseTime}");
    }

    private static (long Value, int Next) ReadVarint(byte[] data, int pos)
    {
        long value = 0;
        int shift = 0;
        while (true)
        {
            if (pos >= data.Length) throw new InvalidDataException("varint runs past end of file");
            byte b = data[pos++];
            value |= (long)(b & 0x7F) << shift;
            if ((b & 0x80) == 0) return (value, pos);
            shift += 7;
            if (shift > 63) throw new InvalidDataException("varint too long");
        }
    }

    /// <summary>Encode in exactly <paramref name="width"/> bytes: minimal form, continuation bit set, zero blocks appended.</summary>
    private static bool TryEncode(long value, int width, out byte[] bytes)
    {
        List<byte> body = [];
        long rest = value;
        do
        {
            byte b = (byte)(rest & 0x7F);
            rest >>= 7;
            if (rest != 0) b |= 0x80;
            body.Add(b);
        }
        while (rest != 0);

        if (body.Count > width)
        {
            bytes = [];
            return false;
        }

        while (body.Count < width)
        {
            body[^1] |= 0x80;
            body.Add(0x00);
        }

        bytes = [.. body];
        return true;
    }
}
