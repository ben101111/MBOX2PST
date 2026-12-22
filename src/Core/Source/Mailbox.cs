namespace MboxPst;

/// <summary>Source is the selected archive, Path the absolute file, Segments starts with the account.</summary>
public sealed record Mailbox(string Source, string Path, string[] Segments, long Size, string? Warning = null, bool IsVirtual = false);

public sealed record DiscoveryResult(IReadOnlyList<Mailbox> Mailboxes, IReadOnlyList<string> Warnings);
