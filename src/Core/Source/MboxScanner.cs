using static MboxPst.Localization;
using System.Buffers.Text;
using System.Text;
using System.Text.RegularExpressions;

namespace MboxPst;

/// <summary>Raw byte range after the complete separator. Length includes any MBOX padding.</summary>
public readonly record struct MboxRecord(long Offset, long Length, string Envelope, string? Warning, string? Error)
{
    internal int Padding { get; init; }
    internal bool LengthDelimited { get; init; }
}

public enum MboxQuoting { Auto, MboxRd, MboxO, None }

/// <summary>Sequential, bounded-memory MBOX framing. To recover exact bytes, use Read(..., false).</summary>
public static partial class MboxScanner
{
    internal const int HeaderLimit = 1024 * 1024;
    private const int PrefixLimit = 4096;

    // asctime with single/double-digit day, optional zone before or after year.
    [GeneratedRegex(@"^From [^ \t]+[ \t]+(?:Mon|Tue|Wed|Thu|Fri|Sat|Sun)[ \t]+(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[ \t]+\d{1,2}[ \t]+\d\d?:\d\d(?::\d\d)?[ \t]+(?:[A-Z+\-0-9:]{1,8}[ \t]+)?\d{2,4}(?:[ \t]+.*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex EnvelopePattern();

    /// <summary>Scan a seekable stream from byte zero. A caller may seek in the same stream between records.</summary>
    public static IEnumerable<MboxRecord> Scan(Stream input, CancellationToken token = default)
    {
        if (!input.CanRead || !input.CanSeek) throw new ArgumentException(T("The input stream must support reading and seeking.", "Lesbarer, positionierbarer Stream erforderlich."), nameof(input));
        token.ThrowIfCancellationRequested();
        if (input.Length == 0) yield break;
        var reader = new Lines(input, token);
        Frame? frame = null;
        long lastBlank = -1;
        bool terminated = true;
        while (reader.Next())
        {
            long start = reader.Start;
            terminated = reader.Terminated;
            if (reader.Line.IsEmpty)
            {
                lastBlank = start;
                continue;
            }

            bool blankBefore = lastBlank >= 0;
            long previousBlank = lastBlank;
            lastBlank = -1;
            if (reader.Line[0] == '>')
            {
                if (frame != null && IsQuoted(reader.Line, MboxQuoting.MboxRd))
                    frame.Quoted = true;
                continue;
            }
            if (!reader.Line.StartsWith("From "u8)) continue;

            long offset = reader.Position;
            string envelope = Encoding.Latin1.GetString(reader.Line);
            bool standard = !reader.Truncated && EnvelopePattern().IsMatch(envelope);
            if (frame?.BodyEnd > start)
            {
                // A plausible mboxcl2 body may itself contain a full message. A contradictory
                // storage status could, however, be the deletion flag of a second record.
                // Never let an incorrect Content-Length leak this into an ordinary PST body.
                var nested = InspectHeader(reader);
                reader.Position = offset;
                if (nested.StorageStatus)
                    frame.Error ??= T($"A separator at byte {start} has its own storage status within the declared Content-Length. Isolated the entire range because it may include deleted messages.", $"Trennzeile mit eigenem Speicherstatus bei Byte {start} innerhalb von Content-Length. Gesamten Bereich wegen möglicher Löschmarkierung isoliert.");
                if (standard) frame.Ambiguity ??= T($"A separator at byte {start} falls within the declared Content-Length. Check the message boundaries.", $"Trennzeile bei Byte {start} innerhalb gültiger Content-Length. Grenzen kontrollieren.");
                continue;
            }

            Header header = InspectHeader(reader);
            reader.Position = offset;
            // Do not turn arbitrary unescaped body text into two messages.
            bool separator = start == 0 || header.StorageStatus || (standard && (header.Fields > 0 || header.EmptyRecord))
                || (header.Known >= 2 && (blankBefore || envelope.StartsWith("From - ", StringComparison.Ordinal) || envelope.Contains('@')));
            if (!separator)
            {
                if (frame != null)
                {
                    if (standard)
                        frame.Error ??= T($"Possible message start at byte {start} without a recognizable header. Check this range separately.", $"Möglicher Nachrichtenbeginn bei Byte {start} ohne erkennbaren Header. Bereich separat prüfen.");
                    else
                        frame.Ambiguity ??= T($"Preserved the ambiguous From line at byte {start} as text.", $"Nicht eindeutige From-Zeile bei Byte {start} als Text erhalten.");
                }
                continue;
            }

            bool weak = frame != null && !blankBefore && !frame.BodyEnd.HasValue && !header.StorageStatus;
            token.ThrowIfCancellationRequested();
            if (frame != null)
                yield return frame.Finish(start, previousBlank, true);
            else if (start > 0)
                yield return new MboxRecord(0, start, "", null, T("Data found before the first recognizable MBOX separator.", "Daten vor dem ersten erkennbaren MBOX-Trenner."));

            frame = new Frame(offset, envelope, header, standard);
            if (weak || header.Known == 0)
                frame.Ambiguity = T($"Separator at byte {start} lacks the usual blank line or a recognized header. Check the message boundary.", $"Trennzeile bei Byte {start} ohne übliche Leerzeile oder bekannte Kopfzeile. Grenze prüfen.");
            if (header.Body >= 0 && header.Length is long length)
            {
                if (length <= input.Length - header.Body && IsBoundary(reader, header.Body + length))
                    frame.BodyEnd = header.Body + length;
                else
                    frame.LengthError = true;
            }
            if (header.Body >= 0)
            {
                reader.Position = header.Body;
                terminated = true;
            }
        }
        token.ThrowIfCancellationRequested();
        if (frame == null)
            yield return new MboxRecord(0, input.Length, "", null, T("No valid MBOX separator found.", "Kein gültiger MBOX-Trenner gefunden."));
        else
            yield return frame.Finish(input.Length, lastBlank, terminated);
    }

    private sealed class Frame(long offset, string envelope, Header header, bool standard)
    {
        public long? BodyEnd;
        public bool LengthError = header.BadLength;
        public string? Error = header.Error;
        public bool Quoted;
        public string? Ambiguity;

        public MboxRecord Finish(long end, long lastBlank, bool terminated)
        {
            var issues = new List<string>(3);
            if (!standard) issues.Add(T("Unusual MBOX separator. Check the message boundaries.", "Abweichende MBOX-Trennzeile. Zuordnung prüfen."));
            if (!terminated) issues.Add(T("The final line has no line break. Check that the message is complete.", "Letzte Zeile ohne Zeilenumbruch. Vollständigkeit prüfen."));
            if (LengthError) issues.Add(T("Invalid or inconsistent Content-Length. Used separator lines to identify messages.", "Content-Length ungültig oder widersprüchlich. Trennzeilen verwendet."));
            if (Ambiguity != null) issues.Add(Ambiguity);
            if (Quoted) issues.Add(BodyEnd.HasValue
                ? T("Ambiguous escaping. Lines starting with >From are preserved when Content-Length is valid.", "Maskierung mehrdeutig. Bei Content-Length bleiben >From-Zeilen unverändert.")
                : T("Interpreted an escaped From line using Thunderbird/mboxrd rules.", "Maskierte From-Zeile nach Thunderbird/mboxrd interpretiert."));
            long payloadEnd = end;
            if (Error == null)
            {
                if (BodyEnd is long accurate && end >= accurate && end - accurate <= 4) payloadEnd = accurate;
                else if (lastBlank >= header.Body && lastBlank >= offset) payloadEnd = lastBlank;
            }
            return new MboxRecord(offset, end - offset, envelope,
                issues.Count == 0 ? null : string.Join(" ", issues), Error)
            {
                Padding = checked((int)(end - payloadEnd)),
                LengthDelimited = BodyEnd.HasValue
            };
        }
    }

    private sealed class Header
    {
        public long Body = -1;
        public long? Length;
        public int Fields;
        public int Known;
        public bool StorageStatus;
        public bool BadLength;
        public bool EmptyRecord;
        public string? Error;
    }

    private static Header InspectHeader(Lines reader)
    {
        var result = new Header();
        long offset = reader.Position;
        while (reader.Next(offset + HeaderLimit + 1))
        {
            ReadOnlySpan<byte> line = reader.Line;
            if (reader.Position - offset > HeaderLimit || result.Fields >= 10000)
            {
                result.Error = T("The message header exceeds the safety limit.", "Sicherheitsgrenze für Nachrichtenheader überschritten.");
                return result;
            }
            if (line.IsEmpty)
            {
                result.Body = reader.Position;
                if (result.Fields == 0)
                    result.Error = T("Empty message header.", "Leerer Nachrichtenheader.");
                result.EmptyRecord = result.Fields == 0 && (!reader.Next(reader.Position + PrefixLimit) || reader.Line.StartsWith("From "u8));
                return result;
            }
            if (line[0] is 9 or 32 && result.Fields > 0) continue;
            int colon = line.IndexOf((byte)':');
            if (colon <= 0 || line[..colon].ContainsAnyExceptInRange((byte)33, (byte)126))
            {
                result.Error = T("Invalid header line or missing blank line before the message body.", "Ungültige Headerzeile oder fehlende Leerzeile vor dem Inhalt.");
                result.EmptyRecord = result.Fields == 0 && line.StartsWith("From "u8);
                return result;
            }
            result.Fields++;
            ReadOnlySpan<byte> key = line[..colon];
            if (key.EqualsLower("x-mozilla-status"u8) || key.EqualsLower("x-mozilla-status2"u8)
                || key.EqualsLower("x-status"u8)) result.StorageStatus = true;
            if (key.EqualsLower("content-length"u8))
            {
                var value = line[(colon + 1)..].Trim((byte)' ').Trim((byte)9);
                if (reader.Truncated || result.Length.HasValue || !Utf8Parser.TryParse(value, out long length, out int used)
                    || used != value.Length || length < 0)
                    result.BadLength = true;
                else result.Length = length;
                if (result.BadLength) result.Length = null;
            }
            if (key.EqualsLower("from"u8) || key.EqualsLower("to"u8) || key.EqualsLower("date"u8) ||
                key.EqualsLower("subject"u8) || key.EqualsLower("message-id"u8) || key.EqualsLower("received"u8)
                || key.EqualsLower("x-mozilla-status"u8) || key.EqualsLower("return-path"u8))
                result.Known++;
        }
        result.EmptyRecord = result.Fields == 0;
        result.Error = T("The file ends before the message header is complete.", "Header vor Dateiende unvollständig.");
        return result;
    }

    private static bool EqualsLower(this ReadOnlySpan<byte> key, ReadOnlySpan<byte> expected)
    {
        if (key.Length != expected.Length) return false;
        for (int i = 0; i < key.Length; i++)
            if ((key[i] | 32) != expected[i]) return false;
        return true;
    }

    // Only trust lengths ending at EOF or at a plausible separator, allowing MBOX blank padding.
    private static bool IsBoundary(Lines reader, long offset)
    {
        long saved = reader.Position;
        try
        {
            if (offset > 0)
            {
                reader.Position = offset - 1;
                if (reader.Next(offset) && !reader.Terminated && reader.Position < reader.Size)
                {
                    reader.Position = offset;
                    if (!reader.Next(offset + 2) || !reader.Line.IsEmpty) return false;
                }
            }
            reader.Position = offset;
            for (int i = 0; i < 3; i++)
            {
                if (!reader.Next(offset + PrefixLimit + 4)) return true;
                if (!reader.Line.IsEmpty) return reader.Line.StartsWith("From "u8);
            }
            return false;
        }
        finally { reader.Position = saved; }
    }

    /// <summary>Reads one range. Check record.Length against your per-message limit first.</summary>
    public static byte[] Read(Stream input, MboxRecord record, bool unescape = true)
    {
        if (!unescape) return Raw(input, record.Offset, record.Length);
        return Read(input, record, MboxQuoting.Auto);
    }

    public static byte[] Read(Stream input, MboxRecord record, MboxQuoting quoting)
    {
        var bytes = Raw(input, record.Offset, record.Length - record.Padding);
        if (quoting == MboxQuoting.Auto) quoting = record.LengthDelimited ? MboxQuoting.None : MboxQuoting.MboxRd;
        if (quoting == MboxQuoting.None) return bytes;

        int written = 0, begin = 0;
        for (int pos = 0; pos < bytes.Length;)
        {
            var tail = bytes.AsSpan(pos);
            if (tail[0] == '>' && IsQuoted(tail, quoting))
            {
                bytes.AsSpan(begin, pos - begin).CopyTo(bytes.AsSpan(written));
                written += pos - begin;
                begin = pos + 1;
            }
            int next = tail.IndexOfAny((byte)'\n', (byte)'\r');
            if (next < 0) break;
            pos += next + 1;
            if (pos < bytes.Length && bytes[pos - 1] == '\r' && bytes[pos] == '\n') pos++;
        }
        if (begin == 0) return bytes;
        bytes.AsSpan(begin).CopyTo(bytes.AsSpan(written));
        Array.Resize(ref bytes, written + bytes.Length - begin);
        return bytes;
    }

    private static bool IsQuoted(ReadOnlySpan<byte> line, MboxQuoting quoting)
    {
        if (line.IsEmpty || line[0] != '>') return false;
        var rest = quoting == MboxQuoting.MboxO ? line[1..] : line.TrimStart((byte)'>');
        return rest.StartsWith("From "u8);
    }

    private static byte[] Raw(Stream input, long offset, long count)
    {
        if (count < 0 || count > Array.MaxLength || offset < 0 || offset > input.Length - count)
            throw new InvalidDataException(T("The message range is invalid or too large.", "Ungültiger oder zu großer Nachrichtenbereich."));
        input.Position = offset;
        byte[] raw = GC.AllocateUninitializedArray<byte>((int)count);
        input.ReadExactly(raw);
        return raw;
    }

    // Keep only a prefix per line. Very long lines are consumed incrementally.
    private sealed class Lines(Stream stream, CancellationToken token)
    {
        private readonly byte[] buffer = new byte[128 * 1024];
        private readonly byte[] prefix = new byte[PrefixLimit];
        private long bufferStart;
        private int count;
        private int copy;
        public long Size { get; } = stream.Length;
        public long Position { get; set; }
        public long Start { get; private set; }
        public bool Terminated { get; private set; }
        public bool Truncated { get; private set; }
        public ReadOnlySpan<byte> Line => prefix.AsSpan(0, copy);

        private ReadOnlySpan<byte> Window()
        {
            long index = Position - bufferStart;
            if (index >= 0 && index < count) return buffer.AsSpan((int)index, count - (int)index);
            token.ThrowIfCancellationRequested();
            bufferStart = Position;
            if (stream.Position != Position) stream.Position = Position;
            count = stream.Read(buffer, 0, (int)Math.Min(Size - Position, buffer.Length));
            if (count == 0) throw new EndOfStreamException(T("The source file was truncated during analysis.", "Quelldatei während der Analyse gekürzt."));
            return buffer.AsSpan(0, count);
        }

        public bool Next(long limit = long.MaxValue)
        {
            long end = Math.Min(limit, Size);
            if (Position >= end) return false;
            Start = Position;
            copy = 0;
            Terminated = Truncated = false;
            while (Position < end)
            {
                var data = Window();
                if (end - Position < data.Length) data = data[..(int)(end - Position)];
                int eol = data.IndexOfAny((byte)'\r', (byte)'\n');
                int n = eol < 0 ? data.Length : eol;
                int take = Math.Min(n, PrefixLimit - copy);
                if (take != n) Truncated = true;
                data[..take].CopyTo(prefix.AsSpan(copy));
                copy += take;
                Position += n;
                if (eol < 0) continue;
                Position++;
                if (data[eol] == '\r' && Position < end && Window()[0] == '\n') Position++;
                Terminated = true;
                break;
            }
            return true;
        }
    }
}
