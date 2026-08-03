namespace Rice.UnityResDB.ParserSelection;

internal interface IYamlEventAdapter
{
    string CandidateName { get; }

    ParseOutcome Parse(
        string path,
        CancellationToken cancellationToken,
        long? maximumInputBytes = null);
}
