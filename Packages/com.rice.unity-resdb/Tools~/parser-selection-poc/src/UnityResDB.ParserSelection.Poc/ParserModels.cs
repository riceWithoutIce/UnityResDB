using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.ParserSelection;

internal enum NormalizedEventKind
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
    int SourceLine);

internal sealed record ParserCandidateAssembly(
    string AssemblyVersion,
    string InformationalVersion);

internal sealed record NormalizedYamlEvent(
    NormalizedEventKind Kind,
    int DocumentIndex,
    int Depth,
    string Style,
    string? Tag,
    string? Anchor,
    bool IsKey,
    int ScalarLength,
    string? ScalarValue,
    string? ScalarSha256,
    long StartLine,
    long StartColumn,
    long EndLine,
    long EndColumn,
    UnityDocumentEnvelope? Document)
{
    public string Fingerprint()
    {
        return string.Join(
            "|",
            Kind,
            DocumentIndex,
            Depth,
            Style,
            Tag ?? string.Empty,
            Anchor ?? string.Empty,
            IsKey ? "key" : "value",
            ScalarLength,
            ScalarValue ?? string.Empty,
            ScalarSha256 ?? string.Empty,
            Document?.ClassId.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            Document?.Anchor.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            Document?.Stripped == true ? "stripped" : string.Empty);
    }
}

internal sealed record ParseSummarySnapshot(
    int EventCount,
    int DocumentCount,
    int StrippedDocumentCount,
    int MappingCount,
    int SequenceCount,
    int ScalarCount,
    int KeyCount,
    int MaxDepth,
    int MaxScalarChars,
    int GuidTokenCount,
    IReadOnlyDictionary<string, int> ScalarStyles,
    string EventSha256,
    IReadOnlyList<string> SignificantEvents);

internal sealed class ParseSummaryBuilder
{
    private const int MaxSignificantEvents = 4096;

    private readonly IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private readonly Dictionary<string, int> scalarStyles = new(StringComparer.Ordinal);
    private readonly List<string> significantEvents = new();
    private int eventCount;
    private int documentCount;
    private int strippedDocumentCount;
    private int mappingCount;
    private int sequenceCount;
    private int scalarCount;
    private int keyCount;
    private int maxDepth;
    private int maxScalarChars;
    private int guidTokenCount;

    public void Accept(NormalizedYamlEvent value)
    {
        eventCount++;
        maxDepth = Math.Max(maxDepth, value.Depth);
        switch (value.Kind)
        {
            case NormalizedEventKind.DocumentStart:
                documentCount++;
                if (value.Document?.Stripped == true)
                {
                    strippedDocumentCount++;
                }
                break;
            case NormalizedEventKind.MappingStart:
                mappingCount++;
                break;
            case NormalizedEventKind.SequenceStart:
                sequenceCount++;
                break;
            case NormalizedEventKind.Scalar:
                scalarCount++;
                maxScalarChars = Math.Max(maxScalarChars, value.ScalarLength);
                if (value.IsKey)
                {
                    keyCount++;
                }
                else if (IsGuidToken(value.ScalarValue))
                {
                    guidTokenCount++;
                }
                scalarStyles[value.Style] = scalarStyles.GetValueOrDefault(value.Style) + 1;
                break;
        }

        var fingerprint = value.Fingerprint();
        digest.AppendData(Encoding.UTF8.GetBytes(fingerprint + "\n"));
        if (significantEvents.Count < MaxSignificantEvents &&
            (value.Kind == NormalizedEventKind.DocumentStart ||
             value.Kind == NormalizedEventKind.MappingStart ||
             value.Kind == NormalizedEventKind.SequenceStart ||
             value.Kind == NormalizedEventKind.Scalar))
        {
            significantEvents.Add(fingerprint);
        }
    }

    public ParseSummarySnapshot Complete()
    {
        return new ParseSummarySnapshot(
            eventCount,
            documentCount,
            strippedDocumentCount,
            mappingCount,
            sequenceCount,
            scalarCount,
            keyCount,
            maxDepth,
            maxScalarChars,
            guidTokenCount,
            new Dictionary<string, int>(scalarStyles, StringComparer.Ordinal),
            Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant(),
            significantEvents.ToArray());
    }

    private static bool IsGuidToken(string? value)
    {
        if (value is not { Length: 32 })
        {
            return false;
        }

        var nonzero = false;
        foreach (var character in value)
        {
            if (!Uri.IsHexDigit(character))
            {
                return false;
            }
            nonzero |= character != '0';
        }
        return nonzero;
    }
}

internal sealed record ParseOutcome(
    bool Success,
    string? FailureCode,
    string? FailureMessage,
    ParseSummarySnapshot? Summary)
{
    public static ParseOutcome Passed(ParseSummarySnapshot summary)
    {
        return new ParseOutcome(true, null, null, summary);
    }

    public static ParseOutcome Failed(string code, Exception exception)
    {
        return new ParseOutcome(false, code, exception.Message, null);
    }
}

internal sealed class ParserSelectionException : Exception
{
    public ParserSelectionException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
