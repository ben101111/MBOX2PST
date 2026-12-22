using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MimeKit;
using MimeKit.Utils;
using PstBuilder.Ltp;
using PstBuilder.Messaging;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Proof")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Regression")]
namespace MboxPst;

internal static partial class Mapping
{
    static Mapping() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    public static readonly Guid Set = new("8726dc1d-437e-4959-bbc2-aaabbc224dc7");
    public static MimeMessage Parse(byte[] raw)
    {
        using var buffer = new MemoryStream(raw, false);
        return MimeMessage.Load(new ParserOptions { MaxMimeDepth = 40 }, buffer);
    }

    public static uint Status(HeaderList headers)
    {
        uint result = 0;
        foreach (var h in headers)
            if (h.Field.Equals("X-Mozilla-Status", StringComparison.OrdinalIgnoreCase) ||
                h.Field.Equals("X-Mozilla-Status2", StringComparison.OrdinalIgnoreCase))
            {
                if (!uint.TryParse(h.Value.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var bits))
                    throw new InvalidDataException("Mozilla-Status unlesbar. Löschstatus ungeklärt.");
                result |= bits;
            }
        if (headers["Status"]?.Contains('R') == true) result |= 1;
        if (headers["X-Status"]?.Contains('D') == true) result |= 8;
        return result;
    }

    static DateTime? ReadDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 1024 ||
            !Regex.IsMatch(value, @"\b(?:\d{2}|\d{4})\s+(?:[01]?\d|2[0-3]):[0-5]\d(?::[0-5]\d)?\s+(?:[+-](?:(?:0\d|1[0-3])[0-5]\d|1400)|GMT|UT|UTC|[ECMP][SD]T)\s*(?:\([^()]*\)\s*)*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking) ||
            value.Contains("-0000", StringComparison.Ordinal)) return null;
        return DateUtils.TryParse(value, out var d) && d.Year >= 1602 ? d.UtcDateTime : null;
    }

    public static (DateTime? Sent, DateTime? Received) Dates(HeaderList headers, string? envelope, List<string> warnings)
    {
        var sent = ReadDate(headers["Date"]);
        var received = headers.Where(h => h.Id == HeaderId.Received)
            .Select(h => ReadDate(h.Value[(h.Value.LastIndexOf(';') + 1)..].Trim())).FirstOrDefault(d => d.HasValue);
        if (!received.HasValue && !sent.HasValue && envelope?.StartsWith("From - ", StringComparison.Ordinal) == true &&
            DateTime.TryParseExact(envelope[7..], "ddd MMM d HH:mm:ss yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var stamp) && stamp.Year >= 1602)
        {
            received = stamp;
            warnings.Add("Nur MBOX-Zeit (UTC), mögliches Speicherdatum.");
        }
        if (!sent.HasValue) warnings.Add("Versandzeit unbekannt, Empfang als Ersatz.");
        if (!received.HasValue) warnings.Add("Empfangszeit unbekannt, Versand als Ersatz.");
        if (received < sent) warnings.Add("Empfang vor Versand.");
        if (headers.Count(h => h.Id == HeaderId.Date) > 1) warnings.Add("Mehrere Date-Felder, erstes verwendet.");
        return (sent ?? received, received ?? sent);
    }

    public static MessageItem Convert(MimeMessage m, string path, string? envelope, byte[] raw, string id, out string notices)
    {
        var warnings = new List<string>();
        var status = Status(m.Headers);
        if ((status & 0x400) != 0) throw new InvalidDataException("Nur teilweise lokal gespeichert.");
        var (sent, received) = Dates(m.Headers, envelope, warnings);
        if (sent is null || received is null) throw new InvalidDataException("Kein belastbarer Zeitstempel.");
        var from = m.From.Mailboxes.FirstOrDefault() ?? m.Sender;
        if (from == null) warnings.Add("Absender nicht bestimmbar.");
        foreach (var field in new[] { "From", "To", "Cc", "Bcc", "Reply-To" })
        {
            var value = m.Headers[field];
            if (string.IsNullOrWhiteSpace(value)) continue;
            if (!InternetAddressList.TryParse(value, out var addresses) || !addresses.Mailboxes.Any() ||
                addresses.Mailboxes.Any(x => !x.Address.Contains('@')) || m.Headers.Count(h => string.Equals(h.Field, field, StringComparison.OrdinalIgnoreCase)) > 1)
                warnings.Add($"Uneindeutige Adressliste ({field}). Transportkopf prüfen.");
        }
        if (m.From.Mailboxes.Skip(1).Any() || (m.Sender != null && m.Sender.Address != from?.Address))
            warnings.Add("Weitere Absender im Transportkopf.");
        if (!string.IsNullOrWhiteSpace(m.Headers["X-Mozilla-Keys"])) warnings.Add("Schlagwörter nur im Transportkopf.");
        if (m.Headers.Contains("Importance") || m.Headers.Contains("Sensitivity") || m.Headers.Contains("X-Priority"))
            warnings.Add("Wichtigkeit/Vertraulichkeit nur im Transportkopf.");
        var special = path.Split('/').Last().ToLowerInvariant();
        bool draft = special is "drafts" or "entwürfe" || m.Headers["X-Unsent"] == "1";
        if (draft && m.Headers["X-Unsent"] != "1") warnings.Add("Entwurf anhand des Ordnernamens erkannt.");
        var item = new MessageItem
        {
            Subject = m.Subject ?? "",
            SenderEmail = from?.Address ?? "",
            SenderName = Display(from),
            SubmitTimeUtc = sent.Value,
            DeliveryTimeUtc = received.Value,
            CreationTimeUtc = received.Value,
            LastModificationTimeUtc = received.Value,
            Flags = (int)(status & 1) | (draft ? 8 : 0) | (special is "sent" or "gesendet" or "sent items" ? 32 : 0),
        };
        item.NamedProperties.Add(NamedProperty.String(Set, "MboxPstSource", PropertyType.String, Encoding.Unicode.GetBytes(id)));
        string AddRecipients(InternetAddressList list, int type)
        {
            foreach (var r in list.Mailboxes)
                item.Recipients.Add(new() { DisplayName = Display(r), EmailAddress = r.Address, RecipientType = type });
            return string.Join("; ", list.Mailboxes.Select(Display));
        }
        void Text(ushort tag, string? value)
        {
            if (!string.IsNullOrEmpty(value)) item.Properties.Add(Property.Unicode(tag, value));
        }
        item.DisplayTo = AddRecipients(m.To, 1);
        Text(0x0E03, AddRecipients(m.Cc, 2));
        Text(0x0E02, AddRecipients(m.Bcc, 3));
        if (item.Recipients.Count > 1000) throw new InvalidDataException("Über 1000 Empfänger.");
        if (from != null)
        {
            Text(0x0C1E, "SMTP"); Text(0x0064, "SMTP"); Text(0x5D01, from.Address); Text(0x5D02, from.Address);
        }
        Text(0x1035, m.Headers["Message-Id"]);
        Text(0x1042, m.Headers["In-Reply-To"]);
        Text(0x1039, m.Headers["References"]);
        Text(0x0050, m.Headers["Reply-To"]);
        Text(0x007D, Headers(m, raw));
        item.Properties.Add(Property.Int32(0x3FDE, 65001));
        if ((status & 4) != 0) item.Properties.Add(Property.Int32(0x1090, 2));
        if ((status & 0x1002) != 0) item.Properties.Add(Property.Int32(0x1081, (status & 0x1000) != 0 ? 104 : 102));
        Content(item, m, raw, warnings);
        notices = string.Join(" ", warnings.Distinct());
        return item;
    }

    static string Display(MailboxAddress? address) => string.IsNullOrEmpty(address?.Name) ? address?.Address ?? "" : address.Name;
    static string Headers(MimeMessage m, byte[] raw)
    {
        int end = raw.AsSpan().IndexOf("\r\n\r\n"u8);
        if (end < 0) end = raw.AsSpan().IndexOf("\n\n"u8);
        if (end < 0) return string.Concat(m.Headers.Select(h => $"{h.Field}: {h.Value}\r\n"));
        try { return new UTF8Encoding(false, true).GetString(raw, 0, end) + "\r\n"; }
        catch (DecoderFallbackException) { return Encoding.Latin1.GetString(raw, 0, end) + "\r\n"; }
    }
}
