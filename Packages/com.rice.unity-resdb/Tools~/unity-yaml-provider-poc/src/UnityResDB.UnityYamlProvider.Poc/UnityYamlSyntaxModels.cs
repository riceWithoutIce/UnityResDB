using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.UnityYamlProvider;

internal enum UnityYamlSyntaxEventKind
{
    StreamStart,
    StreamEnd,
    DocumentStart,
    DocumentEnd,
    MappingStart,
    MappingEnd,
    SequenceStart,
    SequenceEnd,
    Scalar
}

internal sealed record UnityDocumentEnvelope(
    long ClassId,
    long Anchor,
    bool Stripped,
    long SourceLine);

// Scalar strings are owned immutable YamlDotNet values, never borrowed reader buffers.
// Only reference extraction data crosses the ordinary production boundary.
internal readonly record struct UnityYamlReferenceEvent(
    UnityYamlSyntaxEventKind Kind,
    int DocumentIndex,
    int Depth,
    bool IsKey,
    string? ScalarValue,
    long StartLine,
    long StartColumn,
    UnityDocumentEnvelope? Envelope,
    UnityYamlSubtreeProcessing Processing = UnityYamlSubtreeProcessing.ExtractReferences)
{
    public static UnityYamlReferenceEvent FromDiagnostic(UnityYamlSyntaxEvent value) => new(
        value.Kind, value.DocumentIndex, value.Depth, value.IsKey, value.ScalarValue,
        value.StartLine, value.StartColumn, value.Envelope);
}

internal sealed record UnityYamlSyntaxEvent(
    UnityYamlSyntaxEventKind Kind,
    int DocumentIndex,
    int Depth,
    string Style,
    string? Tag,
    string? Anchor,
    bool IsKey,
    string? ScalarValue,
    int ScalarLength,
    string? ScalarSha256,
    long StartLine,
    long StartColumn,
    long EndLine,
    long EndColumn,
    UnityDocumentEnvelope? Envelope);

internal sealed record UnityYamlDocumentSummary(
    int DocumentIndex,
    long ClassId,
    long Anchor,
    bool Stripped,
    long HeaderLine,
    string RootType);

internal sealed record UnityYamlParseSummary(
    int EventCount,
    int DocumentCount,
    int StrippedDocumentCount,
    int MappingCount,
    int SequenceCount,
    int ScalarCount,
    int MaximumDepth,
    int MaximumScalarCharacters,
    IReadOnlyDictionary<string, int> ScalarStyles,
    string? EventSha256,
    IReadOnlyList<UnityYamlDocumentSummary> Documents);

internal sealed record UnityYamlParseOutcome(
    bool Success,
    string? FailureCode,
    string? FailureMessage,
    UnityYamlParseSummary? Summary)
{
    public static UnityYamlParseOutcome Passed(UnityYamlParseSummary? summary)
    {
        return new UnityYamlParseOutcome(true, null, null, summary);
    }

    public static UnityYamlParseOutcome Failed(string code, Exception exception)
    {
        return new UnityYamlParseOutcome(false, code, exception.Message, null);
    }
}

internal sealed class UnityYamlParseException : Exception
{
    public UnityYamlParseException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

internal sealed class UnityYamlParseSummaryBuilder : IDisposable
{
    private readonly IncrementalHash? digest;
    private readonly Dictionary<string, int> scalarStyles = new(StringComparer.Ordinal);
    private readonly List<UnityYamlDocumentSummary>? documents;
    private int eventCount;
    private int documentCount;
    private int strippedDocumentCount;
    private int mappingCount;
    private int sequenceCount;
    private int scalarCount;
    private int maximumDepth;
    private int maximumScalarCharacters;

    public UnityYamlParseSummaryBuilder(
        bool captureDiagnosticFingerprint = true,
        bool retainDocumentSummaries = true)
    {
        if (captureDiagnosticFingerprint)
        {
            digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        }

        if (retainDocumentSummaries)
        {
            documents = new List<UnityYamlDocumentSummary>();
        }
    }

    public void Accept(UnityYamlSyntaxEvent value)
    {
        eventCount++;
        maximumDepth = Math.Max(maximumDepth, value.Depth);
        switch (value.Kind)
        {
            case UnityYamlSyntaxEventKind.MappingStart:
                mappingCount++;
                break;
            case UnityYamlSyntaxEventKind.SequenceStart:
                sequenceCount++;
                break;
            case UnityYamlSyntaxEventKind.Scalar:
                scalarCount++;
                maximumScalarCharacters = Math.Max(maximumScalarCharacters, value.ScalarLength);
                scalarStyles[value.Style] = scalarStyles.GetValueOrDefault(value.Style) + 1;
                break;
        }

        if (digest == null)
        {
            return;
        }

        var fingerprint = string.Join(
            "|",
            value.Kind,
            value.DocumentIndex,
            value.Depth,
            value.Style,
            value.Tag ?? string.Empty,
            value.Anchor ?? string.Empty,
            value.IsKey ? "key" : "value",
            value.ScalarLength,
            value.ScalarSha256 ?? string.Empty,
            value.Envelope?.ClassId.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            value.Envelope?.Anchor.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            value.Envelope?.Stripped == true ? "stripped" : string.Empty);
        digest.AppendData(Encoding.UTF8.GetBytes(fingerprint + "\n"));
    }

    public void CompleteDocument(
        int documentIndex,
        long classId,
        long anchor,
        bool stripped,
        long headerLine,
        string rootType)
    {
        documentCount++;
        if (stripped)
        {
            strippedDocumentCount++;
        }

        documents?.Add(new UnityYamlDocumentSummary(
            documentIndex,
            classId,
            anchor,
            stripped,
            headerLine,
            rootType));
    }

    public UnityYamlParseSummary Complete()
    {
        return new UnityYamlParseSummary(
            eventCount,
            documentCount,
            strippedDocumentCount,
            mappingCount,
            sequenceCount,
            scalarCount,
            maximumDepth,
            maximumScalarCharacters,
            new Dictionary<string, int>(scalarStyles, StringComparer.Ordinal),
            digest == null
                ? null
                : Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant(),
            documents?.ToArray() ?? Array.Empty<UnityYamlDocumentSummary>());
    }

    public void Dispose()
    {
        digest?.Dispose();
    }
}
