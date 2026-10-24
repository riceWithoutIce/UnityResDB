using YamlDotNet.Core.Events;

namespace Rice.UnityResDB.UnityYamlProvider;

// The engine event is consumed synchronously and never crosses the raw boundary.
// No event wrapper, box or lazy closure is retained downstream.
internal static class YamlDotNetSyntaxInputAdapter
{
    public static UnityYamlSyntaxInput Adapt(ParsingEvent value)
    {
        var kind = value switch
        {
            StreamStart => UnityYamlRawEventKind.StreamStart,
            StreamEnd => UnityYamlRawEventKind.StreamEnd,
            DocumentStart => UnityYamlRawEventKind.DocumentStart,
            DocumentEnd => UnityYamlRawEventKind.DocumentEnd,
            MappingStart => UnityYamlRawEventKind.MappingStart,
            MappingEnd => UnityYamlRawEventKind.MappingEnd,
            SequenceStart => UnityYamlRawEventKind.SequenceStart,
            SequenceEnd => UnityYamlRawEventKind.SequenceEnd,
            Scalar => UnityYamlRawEventKind.Scalar,
            AnchorAlias => UnityYamlRawEventKind.AnchorAlias,
            _ => UnityYamlRawEventKind.Unsupported
        };
        var node = value as NodeEvent;
        return new(kind,
            new(value.Start.Index, value.Start.Line, value.Start.Column),
            new(value.End.Index, value.End.Line, value.End.Column),
            node != null, node == null ? null : Normalize(node.Tag.ToString()),
            node == null ? null : Normalize(node.Anchor.ToString()),
            (value as Scalar)?.Value,
            value is Scalar scalar ? scalar.Style switch
            {
                YamlDotNet.Core.ScalarStyle.Any => UnityYamlScalarStyle.Any,
                YamlDotNet.Core.ScalarStyle.Plain => UnityYamlScalarStyle.Plain,
                YamlDotNet.Core.ScalarStyle.SingleQuoted => UnityYamlScalarStyle.SingleQuoted,
                YamlDotNet.Core.ScalarStyle.DoubleQuoted => UnityYamlScalarStyle.DoubleQuoted,
                YamlDotNet.Core.ScalarStyle.Literal => UnityYamlScalarStyle.Literal,
                YamlDotNet.Core.ScalarStyle.Folded => UnityYamlScalarStyle.Folded,
                YamlDotNet.Core.ScalarStyle.ForcePlain => UnityYamlScalarStyle.ForcePlain,
                _ => (UnityYamlScalarStyle)(int)scalar.Style
            } : default,
            value is MappingStart mapping ? mapping.Style switch
            {
                YamlDotNet.Core.Events.MappingStyle.Any => UnityYamlMappingStyle.Any,
                YamlDotNet.Core.Events.MappingStyle.Block => UnityYamlMappingStyle.Block,
                YamlDotNet.Core.Events.MappingStyle.Flow => UnityYamlMappingStyle.Flow,
                _ => (UnityYamlMappingStyle)(int)mapping.Style
            } : default,
            value is SequenceStart sequence ? sequence.Style switch
            {
                YamlDotNet.Core.Events.SequenceStyle.Any => UnityYamlSequenceStyle.Any,
                YamlDotNet.Core.Events.SequenceStyle.Block => UnityYamlSequenceStyle.Block,
                YamlDotNet.Core.Events.SequenceStyle.Flow => UnityYamlSequenceStyle.Flow,
                _ => (UnityYamlSequenceStyle)(int)sequence.Style
            } : default,
            kind == UnityYamlRawEventKind.Unsupported ? value.GetType().FullName : null);
    }

    private static string? Normalize(string value) =>
        string.IsNullOrEmpty(value) || value == "[empty]" ? null : value;
}
