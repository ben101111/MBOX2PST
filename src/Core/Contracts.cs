namespace MboxPst;

public sealed record AnalyzedMailbox(Mailbox Box, long Count, DateTime? FirstUtc, DateTime? LastUtc, string? Warning, string Sha256, string Folder);
public sealed record Analysis(AnalyzedMailbox[] Mailboxes, string[] Warnings)
{
    internal string FallbackAccount { get; init; } = OutputNames.BaseName;
}
public enum SplitMode { Together, Account, Archive, TopFolder, Year }
public enum CheckLevel { Structure, Metadata, Full }
public sealed record JobOptions
{
    public string[] SelectedPaths { get; init; } = [];
    public string OutputFolder { get; init; } = "";
    public string BaseName { get; init; } = OutputNames.BaseName;
    public SplitMode Split { get; init; }
    public int MaxMiB { get; init; } = 1024;
    public bool RecoverDeleted { get; init; }
    public bool SaveErrors { get; init; }
    public bool Deduplicate { get; init; }
    public bool MapStandardFolders { get; init; }
    public CheckLevel Verification { get; init; } = CheckLevel.Full;
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public string Customer { get; init; } = "";
    public string Project { get; init; } = "";
    public string Technician { get; init; } = "";
    public string TargetMailbox { get; init; } = "";
    public bool TargetArchive { get; init; }
}
public sealed record JobProgress(string Phase, string Folder, string File, long Done, long Total, long Bytes, int Warnings, int Errors);
public sealed record OutputFile(string Name, long Bytes, long Count, string Sha256);
public sealed record JobResult(string Status, string Directory, OutputFile[] Files, long Converted, long WithWarnings, long Excluded, long Failed, string[] Warnings, TimeSpan Elapsed);
public sealed record PreviewItem(string Subject, string Sender, DateTime? SentUtc);
public sealed record Plan(string[] Files, string[] Warnings, long RequiredBytes, long AvailableBytes);
