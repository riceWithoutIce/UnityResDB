#if RESDB_PROVIDER_VALIDATION_HARNESS
using Microsoft.Data.Sqlite;

namespace Rice.UnityResDB.FactAggregator;

// Comparison control is entirely absent from the Production assembly.
internal static class CandidateWriteCostHarnessControl
{
    public static readonly AsyncLocal<Action?> BeforeWriterBatchCommit = new();
    public static readonly AsyncLocal<Action<AggregatorConsumerCollectionPolicy, bool>?> AggregatorCreated = new();
    public static readonly AsyncLocal<AggregatorStoragePolicy?> StorageOverride = new();
    public static readonly AsyncLocal<Action<string, int>?> SettingsObserved = new();
    public static readonly AsyncLocal<Action<SqliteConnection, SqliteTransaction,
        ProviderFileStarted, int, int, ReferenceFactInput>?> OriginalInsert = new();

    // Faithful pre-TASK-091 InsertProvisional: identical SQL, AddWithValue,
    // nullable handling, constraint translation, row count and disposal.
    public static void InsertOriginal(
        SqliteConnection connection, SqliteTransaction transaction,
        ProviderFileStarted started, int batchSequence, int factOrdinal,
        ReferenceFactInput fact)
    {
        var document = fact.Evidence.SourceDocument;
        var meta = fact.Evidence.MetaFirst;
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO provisional_reference_facts(
              attempt_id, batch_sequence, fact_ordinal,
              source_guid, target_guid, relation, target_state,
              source_path, provider,
              document_index, document_class_id, document_anchor,
              document_stripped, field_path, source_line, source_column,
              target_file_id, serialized_type,
              meta_first_type, meta_first_assembly, meta_first_name)
            VALUES (
              $attempt, $batch, $ordinal,
              $source, $target, $relation, $state,
              $path, $provider,
              $document_index, $document_class, $document_anchor,
              $document_stripped, $field, $line, $column,
              $file_id, $serialized_type,
              $meta_type, $meta_assembly, $meta_name);
            """;
        command.Parameters.AddWithValue("$attempt", started.AttemptId);
        command.Parameters.AddWithValue("$batch", batchSequence);
        command.Parameters.AddWithValue("$ordinal", factOrdinal);
        command.Parameters.AddWithValue("$source", fact.SourceGuid);
        command.Parameters.AddWithValue("$target", fact.TargetGuid);
        command.Parameters.AddWithValue("$relation", Text(fact.Relation));
        command.Parameters.AddWithValue("$state", Text(fact.TargetState));
        command.Parameters.AddWithValue("$path", fact.Evidence.SourcePath);
        command.Parameters.AddWithValue("$provider", fact.Evidence.Provider);
        AddNullable(command, "$document_index", document?.DocumentIndex);
        AddNullable(command, "$document_class", document?.ClassId);
        AddNullable(command, "$document_anchor", document?.Anchor);
        AddNullable(command, "$document_stripped", document == null ? null : document.Stripped ? 1 : 0);
        command.Parameters.AddWithValue("$field", fact.Evidence.FieldPath);
        command.Parameters.AddWithValue("$line", fact.Evidence.SourceLine);
        command.Parameters.AddWithValue("$column", fact.Evidence.SourceColumn);
        AddNullable(command, "$file_id", fact.Evidence.TargetFileId);
        AddNullable(command, "$serialized_type", fact.Evidence.SerializedType);
        AddNullable(command, "$meta_type", meta?.Type);
        AddNullable(command, "$meta_assembly", meta?.Assembly);
        AddNullable(command, "$meta_name", meta?.Name);
        try
        {
            var affected = command.ExecuteNonQuery();
            if (affected != 1)
                throw new AggregatorContractException("sqlite_row_count_mismatch",
                    $"insert provisional reference fact affected {affected} rows.");
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new AggregatorContractException("sqlite_constraint_failure",
                "insert provisional reference fact violated a staging uniqueness or integrity constraint: " +
                exception.Message);
        }
    }

    private static void AddNullable(SqliteCommand command, string name, object? value) =>
        command.Parameters.AddWithValue(name, value ?? DBNull.Value);

    private static string Text<T>(T value) where T : struct, Enum =>
        System.Text.Json.JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());
}
#endif
