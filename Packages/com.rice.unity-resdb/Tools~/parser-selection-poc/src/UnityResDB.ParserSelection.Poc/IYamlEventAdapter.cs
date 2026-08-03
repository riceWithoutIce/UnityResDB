namespace Rice.UnityResDB.ParserSelection;

internal interface IYamlEventAdapter
{
    string CandidateName { get; }

    int MaximumRetainedScalarCharacters { get; }

    ParseOutcome Parse(
        string path,
        CancellationToken cancellationToken,
        long? maximumInputBytes = null);
}
