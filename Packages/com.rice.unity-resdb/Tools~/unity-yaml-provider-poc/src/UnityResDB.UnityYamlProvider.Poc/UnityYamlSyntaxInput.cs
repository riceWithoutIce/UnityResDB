namespace Rice.UnityResDB.UnityYamlProvider;

// Producer facts only. Document identity, depth, key role and subtree meaning
// remain validator-owned. Scalar text is an owned immutable string.
internal enum UnityYamlRawEventKind
{
    StreamStart, StreamEnd, DocumentStart, DocumentEnd,
    MappingStart, MappingEnd, SequenceStart, SequenceEnd, Scalar, AnchorAlias, Unsupported
}

internal enum UnityYamlScalarStyle { Any, Plain, SingleQuoted, DoubleQuoted, Literal, Folded, ForcePlain }
internal enum UnityYamlMappingStyle { Any, Block, Flow }
internal enum UnityYamlSequenceStyle { Any, Block, Flow }

// Copy the engine mark verbatim; Envelope.SourceLine is a separate fact.
internal readonly record struct UnityYamlSyntaxMark(long Index, long Line, long Column);

internal readonly record struct UnityYamlSyntaxInput(
    UnityYamlRawEventKind Kind,
    UnityYamlSyntaxMark Start,
    UnityYamlSyntaxMark End,
    bool HasNodeMetadata,
    string? Tag,
    string? Anchor,
    string? ScalarValue,
    UnityYamlScalarStyle ScalarStyle,
    UnityYamlMappingStyle MappingStyle,
    UnityYamlSequenceStyle SequenceStyle,
    string? UnsupportedEventIdentity)
{
    public string StyleText => Kind switch
    {
        UnityYamlRawEventKind.Scalar => ScalarStyle.ToString(),
        UnityYamlRawEventKind.MappingStart => MappingStyle.ToString(),
        UnityYamlRawEventKind.SequenceStart => SequenceStyle.ToString(),
        _ => string.Empty
    };
}
