#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using Microsoft.Data.Sqlite;

namespace Rice.UnityResDB.FactAggregator;

// TASK-164 only. All scheduling, protocol checks and transaction collection stay in the existing writer.
internal sealed partial class AggregatorDatabase
{
    private const int InplaceApplicationId = 0x5253164;
    private readonly bool inplaceResultStorage;
    private readonly HashSet<string> inplaceStaleAllowed = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, long> InplaceCostTicks = new(StringComparer.Ordinal);
    internal static readonly AsyncLocal<Action<IReadOnlyDictionary<string,long>>?> InplaceCostsObserved = new();
    private const string InplaceInsertSql = """
        INSERT INTO inplace_facts(attempt_id,batch_sequence,fact_ordinal,target_guid,relation,
          document_index,document_class_id,document_anchor,document_stripped,field_path,
          source_line,source_column,target_file_id,serialized_type,meta_first_type,meta_first_assembly,meta_first_name)
        VALUES($attempt,$batch,$ordinal,$target,$relation,$document_index,$document_class,$document_anchor,
          $document_stripped,$field,$line,$column,$file_id,$serialized_type,$meta_type,$meta_assembly,$meta_name);
        """;

    private void InitializeInplaceStorage()
    {
        ExecuteNonQuery("""
            PRAGMA application_id=0x5253164;
            DROP TABLE reference_evidence;
            DROP TABLE provisional_reference_facts;
            CREATE TABLE inplace_layout(singleton INTEGER PRIMARY KEY CHECK(singleton=1),version TEXT NOT NULL) STRICT;
            INSERT INTO inplace_layout VALUES(1,'task164-inplace-v1');
            CREATE TABLE inplace_results(
              attempt_id TEXT PRIMARY KEY, source_guid TEXT NOT NULL,source_path TEXT NOT NULL,
              provider TEXT NOT NULL,registry_version TEXT NOT NULL,meta_sha256 TEXT NOT NULL,
              source_sha256 TEXT NOT NULL,source_evidence_kind TEXT NOT NULL,source_length INTEGER NOT NULL,
              sealed INTEGER NOT NULL CHECK(sealed IN(0,1)), batch_count INTEGER NOT NULL,
              fact_count INTEGER NOT NULL,serialized_bytes INTEGER NOT NULL,
              CHECK(length(meta_sha256)=64 AND length(source_sha256)=64),
              CHECK(batch_count>=0 AND fact_count>=0 AND serialized_bytes>=0)
            ) STRICT, WITHOUT ROWID;
            CREATE TABLE inplace_facts(
              evidence_id INTEGER PRIMARY KEY,
              attempt_id TEXT NOT NULL REFERENCES inplace_results(attempt_id) ON DELETE CASCADE,
              batch_sequence INTEGER NOT NULL CHECK(batch_sequence>=0),fact_ordinal INTEGER NOT NULL CHECK(fact_ordinal>=0),
              target_guid TEXT NOT NULL,relation TEXT NOT NULL,
              document_index INTEGER,document_class_id INTEGER,document_anchor INTEGER,
              document_stripped INTEGER CHECK(document_stripped IN(0,1)),
              field_path TEXT NOT NULL,source_line INTEGER NOT NULL CHECK(source_line>=1),
              source_column INTEGER NOT NULL CHECK(source_column>=1),target_file_id INTEGER,serialized_type INTEGER,
              meta_first_type TEXT,meta_first_assembly TEXT,meta_first_name TEXT,
              UNIQUE(attempt_id,batch_sequence,fact_ordinal),
              CHECK((document_index IS NULL)=(document_class_id IS NULL)),
              CHECK((document_index IS NULL)=(document_anchor IS NULL)),
              CHECK((document_index IS NULL)=(document_stripped IS NULL))
            ) STRICT;
            CREATE TABLE inplace_bindings(
              source_guid TEXT NOT NULL REFERENCES assets(guid) ON DELETE CASCADE,
              provider TEXT NOT NULL,attempt_id TEXT NOT NULL REFERENCES inplace_results(attempt_id),
              mode TEXT NOT NULL CHECK(mode IN('current','stale')),PRIMARY KEY(source_guid,provider)
            ) STRICT, WITHOUT ROWID;
            CREATE INDEX ix_inplace_facts_target ON inplace_facts(target_guid,attempt_id,relation);
            CREATE INDEX ix_inplace_bindings_attempt ON inplace_bindings(attempt_id,source_guid,provider);
            CREATE TRIGGER inplace_sealed_no_insert BEFORE INSERT ON inplace_facts
            WHEN (SELECT sealed FROM inplace_results WHERE attempt_id=NEW.attempt_id)<>0
            BEGIN SELECT RAISE(ABORT,'inplace_sealed_immutable'); END;
            CREATE TRIGGER inplace_sealed_no_update BEFORE UPDATE ON inplace_facts
            WHEN (SELECT sealed FROM inplace_results WHERE attempt_id=OLD.attempt_id)<>0
            BEGIN SELECT RAISE(ABORT,'inplace_sealed_immutable'); END;
            CREATE TRIGGER inplace_selected_no_delete BEFORE DELETE ON inplace_facts
            WHEN EXISTS(SELECT 1 FROM inplace_bindings WHERE attempt_id=OLD.attempt_id)
            BEGIN SELECT RAISE(ABORT,'inplace_selected_cleanup'); END;
            CREATE TRIGGER inplace_bind_only_sealed BEFORE INSERT ON inplace_bindings
            WHEN NOT EXISTS(SELECT 1 FROM inplace_results r WHERE r.attempt_id=NEW.attempt_id AND
                r.sealed=1 AND r.source_guid=NEW.source_guid AND r.provider=NEW.provider)
            BEGIN SELECT RAISE(ABORT,'inplace_unsealed_binding'); END;
            CREATE TRIGGER inplace_update_only_sealed BEFORE UPDATE ON inplace_bindings
            WHEN NOT EXISTS(SELECT 1 FROM inplace_results r WHERE r.attempt_id=NEW.attempt_id AND
                r.sealed=1 AND r.source_guid=NEW.source_guid AND r.provider=NEW.provider)
            BEGIN SELECT RAISE(ABORT,'inplace_unsealed_binding'); END;
            CREATE VIEW provisional_reference_facts AS
              SELECT f.* FROM inplace_facts f JOIN inplace_results r USING(attempt_id) WHERE r.sealed=0;
            CREATE VIEW reference_evidence AS
              SELECT f.evidence_id,b.source_guid,f.target_guid,f.relation,
                CASE WHEN f.target_guid IN('0000000000000000e000000000000000','0000000000000000f000000000000000','0000000000000000d000000000000000')
                  THEN 'external_builtin'
                  WHEN EXISTS(SELECT 1 FROM assets a WHERE a.guid=f.target_guid) THEN 'project_target'
                  WHEN EXISTS(SELECT 1 FROM target_catalog c WHERE c.guid=f.target_guid)
                    THEN (SELECT target_state FROM target_catalog c WHERE c.guid=f.target_guid)
                  ELSE 'missing_target' END AS target_state,
                a.source_path,b.provider,f.document_index,f.document_class_id,f.document_anchor,
                f.document_stripped,f.field_path,f.source_line,f.source_column,f.target_file_id,f.serialized_type,
                f.meta_first_type,f.meta_first_assembly,f.meta_first_name
              FROM inplace_bindings b JOIN inplace_results r ON r.attempt_id=b.attempt_id AND r.sealed=1
              JOIN inplace_facts f ON f.attempt_id=r.attempt_id JOIN assets a ON a.guid=b.source_guid;
            """);
    }

    private static bool IsInplaceDatabase(SqliteConnection candidate, long applicationId)
    {
        if (applicationId != InplaceApplicationId) return false;
        using var marker = candidate.CreateCommand();
        marker.CommandText = "SELECT version FROM inplace_layout WHERE singleton=1;";
        if (!Equals(marker.ExecuteScalar(), "task164-inplace-v1"))
            throw new InvalidDataException("Experimental layout marker mismatch.");
        return true;
    }

    private void StartInplaceResult(ProviderFileStarted message)
    {
        using var command=connection.CreateCommand(); command.Transaction=ambientWriterTransaction;
        command.CommandText="""
            INSERT INTO inplace_results
            SELECT $id,guid,source_path,$provider,$registry,meta_sha256,source_sha256,source_evidence_kind,
                   source_length,0,0,0,0 FROM assets WHERE guid=$guid AND source_path=$path;
            """;
        command.Parameters.AddWithValue("$id",message.AttemptId); command.Parameters.AddWithValue("$provider",message.Provider);
        command.Parameters.AddWithValue("$registry",message.RegistryVersion);command.Parameters.AddWithValue("$guid",message.SourceGuid);
        command.Parameters.AddWithValue("$path",message.SourcePath);RequireOne(command.ExecuteNonQuery(),"inplace result start");
    }

    private void CompleteInplaceResult(ProviderFileStarted started,ProviderFileCompleted message)
    {
        EnsureWritable();using var scope=BeginOperationTransaction();var transaction=scope.Transaction;
        var clock=Stopwatch.GetTimestamp();
        RequireAttemptCounts(transaction,message.AttemptId,message.BatchCount,message.FactCount,message.SerializedFactBytes);
        using(var seal=connection.CreateCommand())
        {
            seal.Transaction=transaction;seal.CommandText="""
                UPDATE inplace_results SET sealed=1,batch_count=$b,fact_count=$f,serialized_bytes=$s
                WHERE attempt_id=$id AND sealed=0
                  AND $f=(SELECT count(*) FROM inplace_facts WHERE attempt_id=$id)
                  AND EXISTS(SELECT 1 FROM assets a WHERE a.guid=inplace_results.source_guid AND a.source_path=inplace_results.source_path
                    AND a.meta_sha256=inplace_results.meta_sha256 AND a.source_sha256=inplace_results.source_sha256
                    AND a.source_evidence_kind=inplace_results.source_evidence_kind AND a.source_length=inplace_results.source_length);
                """;
            seal.Parameters.AddWithValue("$b",message.BatchCount);seal.Parameters.AddWithValue("$f",message.FactCount);
            seal.Parameters.AddWithValue("$s",message.SerializedFactBytes);seal.Parameters.AddWithValue("$id",message.AttemptId);
            RequireOne(seal.ExecuteNonQuery(),"inplace seal counts and input");
        }
        AddCost("seal",clock);clock=Stopwatch.GetTimestamp();
        using(var bind=connection.CreateCommand())
        {
            bind.Transaction=transaction;bind.CommandText="""
                INSERT INTO inplace_bindings VALUES($guid,$provider,$id,'current')
                ON CONFLICT(source_guid,provider) DO UPDATE SET attempt_id=excluded.attempt_id,mode='current';
                """;
            bind.Parameters.AddWithValue("$guid",started.SourceGuid);bind.Parameters.AddWithValue("$provider",started.Provider);
            bind.Parameters.AddWithValue("$id",message.AttemptId);RequireOne(bind.ExecuteNonQuery(),"inplace bind");
        }
        AddCost("binding",clock);
        UpdateAttemptTerminal(transaction,message.AttemptId,"completed",null,null,message.Evidence,message.FactCount);
        clock=Stopwatch.GetTimestamp();RebuildSourceEdges(transaction,started.SourceGuid);AddCost("edges",clock);
        UpdateAssetCoverage(transaction,started.SourceGuid,"complete","candidate",true,null);scope.Commit();
    }

    private void FailInplaceResult(ProviderFileStarted started,ProviderFileFailed message)
    {
        EnsureWritable();using var scope=BeginOperationTransaction();var transaction=scope.Transaction;
        RequireAttemptCounts(transaction,message.AttemptId,message.ProvisionalBatchCount,message.ProvisionalFactCount,null);
        var stale=inplaceStaleAllowed.Contains(started.SourceGuid+"|"+started.Provider) &&
            ScalarLong("SELECT count(*) FROM inplace_bindings WHERE source_guid='"+started.SourceGuid+"';")>0;
        using(var cleanup=connection.CreateCommand())
        {
            cleanup.Transaction=transaction;cleanup.CommandText="DELETE FROM inplace_results WHERE attempt_id=$id AND sealed=0;";
            cleanup.Parameters.AddWithValue("$id",message.AttemptId);RequireOne(cleanup.ExecuteNonQuery(),"inplace failed cleanup");
        }
        if(stale)
        {
            using var bind=connection.CreateCommand();bind.Transaction=transaction;
            bind.CommandText="UPDATE inplace_bindings SET mode='stale' WHERE source_guid=$guid AND provider=$provider;";
            bind.Parameters.AddWithValue("$guid",started.SourceGuid);bind.Parameters.AddWithValue("$provider",started.Provider);
            RequireOne(bind.ExecuteNonQuery(),"inplace stale binding");
        }
        else
        {
            using var unbind=connection.CreateCommand();unbind.Transaction=transaction;
            unbind.CommandText="DELETE FROM inplace_bindings WHERE source_guid=$guid AND provider=$provider;";
            unbind.Parameters.AddWithValue("$guid",started.SourceGuid);unbind.Parameters.AddWithValue("$provider",started.Provider);
            unbind.ExecuteNonQuery();
        }
        UpdateAttemptTerminal(transaction,message.AttemptId,message.Cancelled?"cancelled":"failed",message.FailureCode,
            message.FailureMessage,message.Evidence,0);
        RebuildSourceEdges(transaction,started.SourceGuid);
        UpdateAssetCoverage(transaction,started.SourceGuid,"unknown",stale?"stale":"candidate",false,message.FailureCode);
        scope.Commit();
    }

    private void ValidateInplaceResults()
    {
        var clock=Stopwatch.GetTimestamp();
        using(var command=connection.CreateCommand())
        {
            command.CommandText="""
                SELECT count(*) FROM inplace_bindings b JOIN inplace_results r ON r.attempt_id=b.attempt_id
                JOIN assets a ON a.guid=b.source_guid WHERE r.sealed<>1 OR b.provider<>r.provider OR
                  r.source_guid<>b.source_guid OR r.fact_count<>(SELECT count(*) FROM inplace_facts f WHERE f.attempt_id=r.attempt_id) OR
                  r.meta_sha256<>a.fact_meta_sha256 OR r.source_sha256<>a.fact_source_sha256;
                """;
            if(Convert.ToInt64(command.ExecuteScalar())!=0) throw new InvalidDataException("inplace_binding_provenance");
        }
        if(ScalarLong("""
            SELECT count(*) FROM file_attempts a WHERE state='completed' AND NOT EXISTS(
              SELECT 1 FROM inplace_bindings b WHERE b.source_guid=a.source_guid AND b.provider=a.provider AND b.attempt_id=a.attempt_id);
            """)!=0) throw new InvalidDataException("inplace_completed_binding_missing");
        // Reclaim only unselected terminal outcomes; started outcomes must fail the shared preflight.
        using(var cleanup=connection.CreateCommand())
        {
            cleanup.CommandText="""
                DELETE FROM inplace_results WHERE sealed=1 AND NOT EXISTS(
                  SELECT 1 FROM inplace_bindings b WHERE b.attempt_id=inplace_results.attempt_id);
                """;ExecuteAutocommit(cleanup);
        }
        AddCost("cleanup_and_binding_validation",clock);
    }

    private void ResolveInplaceTargets(InspectionCostDiagnostics costs)
    {
        var clock=Stopwatch.GetTimestamp();
        using(var timing=costs.Start("validation.target_resolution","overlap_check"))
        {
            if(ScalarLong("SELECT count(*) FROM target_catalog c JOIN assets a ON a.guid=c.guid;")!=0)
                throw new AggregatorContractException("target_catalog_overlap","Candidate target catalog overlap.");
            timing.Complete();
        }
        using var transaction=costs.Measure("validation.target_resolution","transaction_begin",BeginWriterTransaction);
        using(var timing=costs.Start("validation.target_resolution","projected_interpretation_check"))
        {
            if(ScalarLong("SELECT count(*) FROM reference_evidence WHERE target_state NOT IN('project_target','external_builtin','missing_target','excluded_target','package_unavailable');")!=0)
                throw new AggregatorContractException("unresolved_target_state","Inplace target interpretation incomplete.");
            timing.Complete();
        }
        costs.Measure("validation.target_resolution","transaction_commit",()=>CommitWriterTransaction(transaction));
        AddCost("target_interpretation_check",clock);
        InplaceCostsObserved.Value?.Invoke(new Dictionary<string,long>(InplaceCostTicks));
    }

    private void AddCost(string name,long started) => InplaceCostTicks[name]=InplaceCostTicks.GetValueOrDefault(name)+Stopwatch.GetTimestamp()-started;

    // Mechanism-only replacement: owns an in-candidate old outcome; no external baseline or migration.
    internal void InplacePrepareReplacement(AssetIdentityInput identity,string provider,bool allowStale)
    {
        if(!inplaceResultStorage) throw new InvalidOperationException("Inplace mechanism only.");EnsureWritable();
        using var scope=BeginOperationTransaction();using var command=connection.CreateCommand();command.Transaction=scope.Transaction;
        command.CommandText="""
            DELETE FROM file_attempts WHERE source_guid=$guid AND provider=$provider;
            UPDATE assets SET source_sha256=$source,source_evidence_digest=$source,meta_sha256=$meta,
              completeness='pending' WHERE guid=$guid AND source_path=$path;
            """;
        command.Parameters.AddWithValue("$guid",identity.Guid);command.Parameters.AddWithValue("$provider",provider);
        command.Parameters.AddWithValue("$source",identity.SourceSha256);command.Parameters.AddWithValue("$meta",identity.MetaSha256);
        command.Parameters.AddWithValue("$path",identity.SourcePath);command.ExecuteNonQuery();scope.Commit();
        if(allowStale) inplaceStaleAllowed.Add(identity.Guid+"|"+provider);
        else inplaceStaleAllowed.Remove(identity.Guid+"|"+provider);
    }

    internal long InplaceProbe(string sql) => ScalarLong(sql);
    internal void InplaceMutateForCheck(string sql) => ExecuteNonQuery(sql);
}
#endif
