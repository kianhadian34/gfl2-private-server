using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ElmoSimulator.Setup;

/// <summary>
/// Adds the post-Cecilia dolls to character banner 269001's rate-up pool and their signature weapons to
/// weapon banner 270001's rate-up pool in a client's <c>GachaData.bytes</c>.
/// </summary>
/// <remarks>
/// <para>
/// This is a C# port of the <c>scripts/gacha-add-banner.py --edit</c> operations used at P602 (dolls) and
/// P604 (weapons): the header index stores each row's (offset, length), and adding ids to f22/f27 or
/// f23/f29 changes row length — so the whole container is rebuilt with the same algorithm and checked
/// byte-for-byte on a round trip before anything is written.
/// </para>
/// <para>
/// Only the selected game folder's active-region GachaData is passed in by <see cref="InstallerService"/>.
/// </para>
/// </remarks>
public static class GachaRateUpPatcher
{
    public const uint CeciliaBannerId = 269001;
    public const uint CeciliaWeaponBannerId = 270001;
    public const uint CeciliaDollId = 1082;
    public const uint CeciliaWeaponId = 10823;

    /// <summary>Eagletta 1081, Agent 1083, Colphne Doppelgaenger 1084.</summary>
    public static readonly uint[] AddedDolls = [1081, 1083, 1084];

    /// <summary>Their signature 5★ weapons: Weapon_Eagletta_5 (10813), Weapon_Agent_5 (10833), Weapon_ColphneDoppelgaenger_5 (10843).</summary>
    public static readonly uint[] AddedWeapons = [10813, 10833, 10843];

    private sealed record BannerSpec(
        uint BannerId,
        int PoolField,
        int RateUpField,
        bool IsWeapon,
        uint FeaturedId,
        uint[] Ids);

    private static readonly BannerSpec[] Specs =
    [
        new(CeciliaBannerId, 22, 27, false, CeciliaDollId, AddedDolls),
        new(CeciliaWeaponBannerId, 23, 29, true, CeciliaWeaponId, AddedWeapons),
    ];

    public sealed record Report(bool Ok, bool Changed, string? Backup, string Message);

    private sealed record Entry(long Ordinal, int Offset, int Length, byte[] Row);

    private sealed record ParsedTable(byte[] Prefix, List<Entry> Entries);

    private sealed record BannerFields(
        uint Id,
        string? Featured30,
        string? F22,
        string? F23,
        string? F27,
        string? F29);

    private readonly record struct RawField(
        int Number,
        int Wire,
        long Value,
        int Start,
        int End,
        int ValueStart,
        int ValueLength);

    /// <summary>
    /// Add 1081/1083/1084 to banner 269001's f22/f27 and 10813/10833/10843 to banner 270001's f23/f29.
    /// Idempotent.
    /// </summary>
    public static Report Patch(string path, bool dryRun = false)
    {
        if (!File.Exists(path))
            return new Report(false, false, null, $"not found: {path}");

        byte[] data;
        try
        {
            data = File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new Report(false, false, null,
                $"cannot read {path} ({ex.GetType().Name}) — close the game first, it holds the table open");
        }

        try
        {
            ParsedTable table = ParseTable(data);

            // The writer must reproduce the input exactly before it is trusted with any edit.
            if (!BuildTable(table.Prefix, table.Entries).AsSpan().SequenceEqual(data))
                return new Report(false, false, null,
                    "the writer cannot reproduce this file byte-for-byte; nothing was changed");

            Dictionary<uint, byte[]> editedRows = [];
            List<string> notes = [];

            foreach (BannerSpec spec in Specs)
            {
                int targetIndex = table.Entries.FindIndex(e => RowId(e.Row) == spec.BannerId);
                if (targetIndex < 0)
                    return new Report(false, false, null, $"no row with id {spec.BannerId}");

                Entry target = table.Entries[targetIndex];
                BannerFields fields = ReadBannerFields(target.Row);

                if (fields.Id != spec.BannerId)
                    return new Report(false, false, null, $"row {spec.BannerId} decoded as {fields.Id}");
                if (!spec.IsWeapon && fields.Featured30 != spec.FeaturedId.ToString())
                    return new Report(false, false, null,
                        $"banner {spec.BannerId} features '{fields.Featured30 ?? "?"}', not {spec.FeaturedId} — refusing");

                string? pool = spec.PoolField switch
                {
                    22 => fields.F22,
                    23 => fields.F23,
                    _ => null,
                };
                string? rateUp = spec.RateUpField switch
                {
                    27 => fields.F27,
                    29 => fields.F29,
                    _ => null,
                };

                if (pool is null || rateUp is null)
                    return new Report(false, false, null,
                        $"banner {spec.BannerId} has no f{spec.PoolField}/f{spec.RateUpField} disclosure strings");

                // Weapon banners have no f30; their featured weapon heads f29's 5-star list.
                if (spec.IsWeapon && FirstFiveStarId(rateUp) != spec.FeaturedId)
                    return new Report(false, false, null,
                        $"banner {spec.BannerId} f29 does not lead with weapon {spec.FeaturedId} — refusing");

                if (!TryEnsureFiveStarIds(pool, spec.Ids, out string newPool) ||
                    !TryEnsureFiveStarIds(rateUp, spec.Ids, out string newRateUp))
                    return new Report(false, false, null,
                        $"banner {spec.BannerId} has no 5-star group in f{spec.PoolField}/f{spec.RateUpField}");

                if (newPool == pool && newRateUp == rateUp) continue;

                Dictionary<int, string> changes = [];
                if (newPool != pool) changes[spec.PoolField] = newPool;
                if (newRateUp != rateUp) changes[spec.RateUpField] = newRateUp;

                editedRows[spec.BannerId] = OverrideRow(target.Row, changes);
                notes.Add($"banner {spec.BannerId} f{spec.PoolField}/{spec.RateUpField} gained {string.Join("/", spec.Ids)}");
            }

            if (editedRows.Count == 0)
                return new Report(true, false, null,
                    "nothing to do — banners 269001 (dolls 1081/1083/1084) and 270001 (weapons 10813/10833/10843) already patched");

            List<Entry> entries = [];
            List<(Entry Target, byte[] Edited)> appended = [];
            foreach (Entry e in table.Entries)
            {
                if (editedRows.TryGetValue(RowId(e.Row), out byte[]? edited))
                    appended.Add((e, edited));
                else
                    entries.Add(e);
            }
            // Match scripts/gacha-add-banner.py: edited entries move to the end of the header index,
            // while BuildTable keeps physical order by the original record offset.
            foreach ((Entry target, byte[] edited) in appended)
                entries.Add(new Entry(target.Ordinal, target.Offset, target.Length, edited));

            byte[] outBytes = BuildTable(table.Prefix, entries);
            ParsedTable check = ParseTable(outBytes);
            if (!BuildTable(check.Prefix, check.Entries).AsSpan().SequenceEqual(outBytes) ||
                check.Entries.Count != table.Entries.Count)
                return new Report(false, false, null, "the rebuilt file does not parse back to itself");

            if (!VerifyOnlyChangedBanners(table.Entries, check.Entries, editedRows.Keys, out string why))
                return new Report(false, false, null, $"verification failed: {why}");

            if (dryRun)
                return new Report(true, true, null, $"dry run: {string.Join("; ", notes)}");

            string backup = $"{path}.pre-rateup-{DateTime.Now:yyyyMMddHHmmss}.bak";
            for (int n = 2; File.Exists(backup); n++)
                backup = $"{path}.pre-rateup-{DateTime.Now:yyyyMMddHHmmss}-{n}.bak";
            try
            {
                File.Copy(path, backup, overwrite: false);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new Report(false, false, null, $"cannot write backup {backup} ({ex.Message})");
            }

            try
            {
                File.WriteAllBytes(path, outBytes);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new Report(false, false, backup,
                    $"cannot write {path} ({ex.GetType().Name}) — close the game and try again");
            }

            ParsedTable written = ParseTable(File.ReadAllBytes(path));
            if (!BuildTable(written.Prefix, written.Entries).AsSpan().SequenceEqual(outBytes) ||
                !VerifyOnlyChangedBanners(table.Entries, written.Entries, editedRows.Keys, out why))
            {
                File.Copy(backup, path, overwrite: true);
                return new Report(false, false, backup, $"verification failed ({why}) — backup restored");
            }

            return new Report(true, true, backup,
                $"{string.Join("; ", notes)} (backup: {Path.GetFileName(backup)})");
        }
        catch (Exception ex)
        {
            return new Report(false, false, null, $"table did not parse ({ex.GetType().Name}: {ex.Message})");
        }
    }

    private static bool VerifyOnlyChangedBanners(
        List<Entry> before, List<Entry> after, ICollection<uint> editedBannerIds, out string why)
    {
        why = "";
        if (before.Count != after.Count)
        {
            why = $"row count changed {before.Count} -> {after.Count}";
            return false;
        }

        Dictionary<uint, byte[]> oldById = before.ToDictionary(e => RowId(e.Row), e => e.Row);
        Dictionary<uint, byte[]> newById = after.ToDictionary(e => RowId(e.Row), e => e.Row);
        if (oldById.Count != newById.Count)
        {
            why = "row ids changed";
            return false;
        }

        foreach ((uint id, byte[] oldRow) in oldById)
        {
            if (!newById.TryGetValue(id, out byte[]? newRow)) { why = $"row {id} disappeared"; return false; }
            if (editedBannerIds.Contains(id))
            {
                BannerSpec? spec = Specs.FirstOrDefault(s => s.BannerId == id);
                if (spec is null) { why = $"unexpected edited row {id}"; return false; }

                BannerFields f = ReadBannerFields(newRow);
                string? pool = spec.PoolField == 22 ? f.F22 : f.F23;
                string? rateUp = spec.RateUpField == 27 ? f.F27 : f.F29;
                if (pool is null || rateUp is null || !ContainsFiveStar(pool, spec.Ids) || !ContainsFiveStar(rateUp, spec.Ids))
                {
                    why = $"row {id} does not list all rate-up ids";
                    return false;
                }
            }
            else if (!oldRow.AsSpan().SequenceEqual(newRow))
            {
                why = $"row {id} changed unexpectedly";
                return false;
            }
        }
        return true;
    }

    private static uint? FirstFiveStarId(string text)
    {
        foreach (string group in text.Split(','))
        {
            if (!group.StartsWith("5:", StringComparison.Ordinal)) continue;
            string[] parts = group.Split(':');
            if (parts.Length > 1 && uint.TryParse(parts[1], out uint id)) return id;
            return null;
        }
        return null;
    }

    private static bool ContainsFiveStar(string text, uint[] dolls)
    {
        foreach (string group in text.Split(','))
        {
            if (!group.StartsWith("5:", StringComparison.Ordinal)) continue;
            string[] parts = group.Split(':');
            HashSet<string> present = new(parts.Skip(1));
            return dolls.All(d => present.Contains(d.ToString()));
        }
        return false;
    }

    private static bool TryEnsureFiveStarIds(string text, uint[] ids, out string result)
    {
        result = text;
        string[] groups = text.Split(',');

        for (int g = 0; g < groups.Length; g++)
        {
            if (!groups[g].StartsWith("5:", StringComparison.Ordinal)) continue;
            string[] parts = groups[g].Split(':');
            if (parts.Length < 2) return false;

            HashSet<string> present = new(parts.Skip(1));
            List<string> additions = [];
            foreach (uint id in ids)
            {
                string s = id.ToString();
                if (present.Add(s)) additions.Add(s);
            }

            if (additions.Count == 0)
            {
                result = text;
                return true;
            }

            // Keep the featured item first; the rest follow in their original order.
            List<string> rebuilt = [parts[0], parts[1]];
            rebuilt.AddRange(additions);
            for (int i = 2; i < parts.Length; i++) rebuilt.Add(parts[i]);
            groups[g] = string.Join(":", rebuilt);
            result = string.Join(",", groups);
            return true;
        }

        return false;
    }

    private static BannerFields ReadBannerFields(byte[] row)
    {
        uint id = 0;
        string? featured = null, f22 = null, f23 = null, f27 = null, f29 = null;

        foreach (RawField f in Walk(row, 0, row.Length))
        {
            switch (f.Number)
            {
                case 1 when f.Wire == 0:
                    id = (uint)f.Value;
                    break;
                case 30 when f.Wire == 2:
                    featured = Encoding.UTF8.GetString(Payload(row, f));
                    break;
                case 30 when f.Wire == 0:
                    featured = f.Value.ToString();
                    break;
                case 22 when f.Wire == 2:
                    f22 = Encoding.UTF8.GetString(Payload(row, f));
                    break;
                case 23 when f.Wire == 2:
                    f23 = Encoding.UTF8.GetString(Payload(row, f));
                    break;
                case 27 when f.Wire == 2:
                    f27 = Encoding.UTF8.GetString(Payload(row, f));
                    break;
                case 29 when f.Wire == 2:
                    f29 = Encoding.UTF8.GetString(Payload(row, f));
                    break;
            }
        }

        return new BannerFields(id, featured, f22, f23, f27, f29);
    }

    private static uint RowId(byte[] row)
    {
        foreach (RawField f in Walk(row, 0, row.Length))
        {
            if (f.Number == 1 && f.Wire == 0) return (uint)f.Value;
        }
        return 0;
    }

    private static byte[] OverrideRow(byte[] row, Dictionary<int, string> changes)
    {
        using MemoryStream output = new();
        HashSet<int> seen = [];

        foreach (RawField f in Walk(row, 0, row.Length))
        {
            if (changes.TryGetValue(f.Number, out string? value))
            {
                byte[] encoded = StringField(f.Number, value);
                output.Write(encoded);
                seen.Add(f.Number);
            }
            else
            {
                output.Write(row.AsSpan(f.Start, f.End - f.Start));
            }
        }

        if (seen.Count != changes.Count)
            throw new InvalidDataException("row has no field(s) to override");

        return output.ToArray();
    }

    private static byte[] StringField(int field, string text)
    {
        byte[] payload = Encoding.UTF8.GetBytes(text);
        using MemoryStream stream = new();
        WriteVarint(stream, (field << 3) | 2);
        WriteVarint(stream, payload.Length);
        stream.Write(payload);
        return stream.ToArray();
    }

    private static ParsedTable ParseTable(byte[] data)
    {
        if (data.Length < 8) throw new InvalidDataException("file too small to be a table");
        int headerSize = BinaryPrimitives.ReadInt32LittleEndian(data);
        if (headerSize <= 0 || 4 + headerSize > data.Length)
            throw new InvalidDataException($"implausible header length {headerSize}");

        byte[] header = data.AsSpan(4, headerSize).ToArray();
        int bodyStart = 4 + headerSize;
        using MemoryStream prefixStream = new();
        List<Entry> entries = [];

        foreach (RawField f in Walk(header, 0, header.Length))
        {
            if (f.Number != 3 || f.Wire != 2)
            {
                prefixStream.Write(header.AsSpan(f.Start, f.End - f.Start));
                continue;
            }

            byte[] entryBytes = Payload(header, f);
            long ordinal = 0, offset = 0, length = 0;
            foreach (RawField e in Walk(entryBytes, 0, entryBytes.Length))
            {
                if (e.Number == 1 && e.Wire == 0) ordinal = e.Value;
                else if (e.Number == 2 && e.Wire == 2)
                {
                    byte[] nested = Payload(entryBytes, e);
                    foreach (RawField n in Walk(nested, 0, nested.Length))
                    {
                        if (n.Wire != 0) continue;
                        if (n.Number == 1) offset = n.Value;
                        else if (n.Number == 2) length = n.Value;
                    }
                }
            }

            if (length <= 0) continue;
            int at = bodyStart + (int)offset;
            if (at < 0 || at + length > data.Length || data[at] != 0x0A)
                throw new InvalidDataException($"record at {at} does not start with 0x0A");

            (long rowLength, int rowAt) = ReadVarint(data, at + 1);
            int rowLengthInt = (int)rowLength;
            if (rowLengthInt <= 0 || rowAt + rowLengthInt > data.Length)
                throw new InvalidDataException($"record at {at} declares {rowLength} bytes, file is shorter");
            byte[] row = data.AsSpan(rowAt, rowLengthInt).ToArray();
            entries.Add(new Entry(ordinal, (int)offset, (int)length, row));
        }

        return new ParsedTable(prefixStream.ToArray(), entries);
    }

    private static byte[] BuildTable(byte[] prefix, List<Entry> entries)
    {
        int[] physical = Enumerable.Range(0, entries.Count).OrderBy(i => entries[i].Offset).ToArray();
        using MemoryStream body = new();
        int[] newOffset = new int[entries.Count];

        foreach (int i in physical)
        {
            newOffset[i] = (int)body.Length;
            body.WriteByte(0x0A);
            WriteVarint(body, entries[i].Row.Length);
            body.Write(entries[i].Row);
        }

        using MemoryStream index = new();
        for (int i = 0; i < entries.Count; i++)
        {
            int offset = newOffset[i];
            int length = 1 + VarintLength(entries[i].Row.Length) + entries[i].Row.Length;

            using MemoryStream nested = new();
            if (offset > 0)
            {
                WriteVarint(nested, (1 << 3) | 0);
                WriteVarint(nested, offset);
            }
            WriteVarint(nested, (2 << 3) | 0);
            WriteVarint(nested, length);
            byte[] nestedBytes = nested.ToArray();

            using MemoryStream entry = new();
            WriteVarint(entry, (1 << 3) | 0);
            WriteVarint(entry, entries[i].Ordinal);
            WriteVarint(entry, (2 << 3) | 2);
            WriteVarint(entry, nestedBytes.Length);
            entry.Write(nestedBytes);
            byte[] entryBytes = entry.ToArray();

            WriteVarint(index, (3 << 3) | 2);
            WriteVarint(index, entryBytes.Length);
            index.Write(entryBytes);
        }

        byte[] indexBytes = index.ToArray();
        byte[] header = new byte[prefix.Length + indexBytes.Length];
        Buffer.BlockCopy(prefix, 0, header, 0, prefix.Length);
        Buffer.BlockCopy(indexBytes, 0, header, prefix.Length, indexBytes.Length);

        byte[] bodyBytes = body.ToArray();
        byte[] output = new byte[4 + header.Length + bodyBytes.Length];
        BinaryPrimitives.WriteInt32LittleEndian(output.AsSpan(0, 4), header.Length);
        Buffer.BlockCopy(header, 0, output, 4, header.Length);
        Buffer.BlockCopy(bodyBytes, 0, output, 4 + header.Length, bodyBytes.Length);
        return output;
    }

    private static List<RawField> Walk(byte[] buffer, int start, int end)
    {
        List<RawField> fields = [];
        int pos = start;

        while (pos < end)
        {
            int rawStart = pos;
            (long tag, int afterTag) = ReadVarint(buffer, pos);
            int number = (int)(tag >> 3);
            int wire = (int)(tag & 7);
            pos = afterTag;

            if (wire == 0)
            {
                int valueStart = pos;
                (long value, int afterValue) = ReadVarint(buffer, pos);
                pos = afterValue;
                fields.Add(new RawField(number, wire, value, rawStart, pos, valueStart, pos - valueStart));
            }
            else if (wire == 2)
            {
                (long length, int afterLength) = ReadVarint(buffer, pos);
                int valueLength = (int)length;
                int valueStart = afterLength;
                if (valueLength < 0 || valueStart + valueLength > end)
                    throw new InvalidDataException("length-delimited field runs past its message");
                pos = valueStart + valueLength;
                fields.Add(new RawField(number, wire, 0, rawStart, pos, valueStart, valueLength));
            }
            else
            {
                throw new InvalidDataException($"unsupported wire type {wire}");
            }
        }

        return fields;
    }

    private static byte[] Payload(byte[] buffer, RawField field)
    {
        byte[] result = new byte[field.ValueLength];
        Buffer.BlockCopy(buffer, field.ValueStart, result, 0, field.ValueLength);
        return result;
    }

    private static (long Value, int Next) ReadVarint(byte[] buffer, int pos)
    {
        long value = 0;
        int shift = 0;
        while (true)
        {
            if (pos >= buffer.Length) throw new InvalidDataException("varint runs past end of file");
            byte b = buffer[pos++];
            value |= (long)(b & 0x7F) << shift;
            if ((b & 0x80) == 0) return (value, pos);
            shift += 7;
            if (shift > 63) throw new InvalidDataException("varint too long");
        }
    }

    private static int VarintLength(long value)
    {
        int length = 0;
        do
        {
            length++;
            value >>= 7;
        }
        while (value != 0);
        return length;
    }

    private static void WriteVarint(Stream stream, long value)
    {
        while (true)
        {
            byte b = (byte)(value & 0x7F);
            value >>= 7;
            if (value != 0)
            {
                stream.WriteByte((byte)(b | 0x80));
            }
            else
            {
                stream.WriteByte(b);
                return;
            }
        }
    }
}
