using System.Buffers.Binary;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.QueryTransport;

internal static class ExternalQueryOperations
{
    public const string Status = "status";
    public const string Search = "search";
    public const string Get = "get";
    public const string Dependencies = "dependencies";
    public const string References = "references";

    public static bool IsKnown(string value)
    {
        return value is Status or Search or Get or Dependencies or References;
    }
}

internal sealed record ExternalQueryWireIdentity(
    string ProjectId,
    string InstanceId,
    string ConfigHash)
{
    public ExternalQueryWireIdentity Validate()
    {
        if (!Guid.TryParseExact(ProjectId, "D", out var projectId) ||
            projectId.Version != 4 ||
            !string.Equals(ProjectId, projectId.ToString("D"), StringComparison.Ordinal) ||
            !ExternalQueryWireProtocol.IsLowerHex(InstanceId, 64) ||
            !ExternalQueryWireProtocol.IsLowerHex(ConfigHash, 64))
        {
            throw new InvalidDataException("Query transport project identity is invalid.");
        }

        return this;
    }
}

internal sealed record ExternalQueryWireRequest(
    string Schema,
    string RequestId,
    ExternalQueryWireIdentity Identity,
    string Operation,
    bool RequireFresh,
    JsonElement Requests);

internal sealed record ExternalQueryWireError(string Code, string Message)
{
    public ExternalQueryWireError Validate()
    {
        if (string.IsNullOrEmpty(Code) || Code.Length > 64 ||
            Code.Any(character =>
                (character < 'a' || character > 'z') &&
                (character < '0' || character > '9') &&
                character != '_') ||
            string.IsNullOrEmpty(Message) || Message.Length > 1024 ||
            Message.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0)
        {
            throw new InvalidDataException("Query transport error is invalid.");
        }

        return this;
    }
}

internal sealed record ExternalQueryWireResponse(
    string Schema,
    string RequestId,
    bool Ok,
    JsonElement? Result,
    ExternalQueryWireError? Error);

internal sealed class ExternalQueryRemoteException : Exception
{
    public ExternalQueryRemoteException(string code, string publicMessage)
        : base(publicMessage)
    {
        Code = code;
        PublicMessage = publicMessage;
    }

    public string Code { get; }

    public string PublicMessage { get; }
}

internal sealed class ExternalQueryPipeClient : IDisposable, IAsyncDisposable
{
    private readonly ExternalQueryWireIdentity identity;
    private readonly string pipeName;
    private readonly int connectTimeoutMilliseconds;
    private readonly SemaphoreSlim requestGate = new(1, 1);
    private NamedPipeClientStream? pipe;
    private bool disposed;

    public ExternalQueryPipeClient(
        ExternalQueryWireIdentity identity,
        int connectTimeoutMilliseconds =
            ExternalQueryWireProtocol.DefaultConnectTimeoutMilliseconds)
    {
        this.identity = (identity ?? throw new ArgumentNullException(nameof(identity))).Validate();
        if (connectTimeoutMilliseconds < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(connectTimeoutMilliseconds));
        }

        pipeName = ExternalQueryWireProtocol.GetPipeName(identity.InstanceId);
        this.connectTimeoutMilliseconds = connectTimeoutMilliseconds;
    }

    public async Task<JsonElement> CallAsync(
        string operation,
        JsonElement requests,
        bool requireFresh = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await requestGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            var request = ExternalQueryWireProtocol.CreateRequest(
                identity,
                operation,
                requireFresh,
                requests);
            var requestBytes = ExternalQueryWireProtocol.SerializeRequest(request);
            var stream = await GetConnectedPipeAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await ExternalQueryWireProtocol.WriteFrameAsync(
                    stream,
                    requestBytes,
                    ExternalQueryWireProtocol.MaximumRequestBytes,
                    cancellationToken).ConfigureAwait(false);
                var responseBytes = await ExternalQueryWireProtocol.ReadFrameAsync(
                    stream,
                    ExternalQueryWireProtocol.MaximumResponseBytes,
                    cancellationToken).ConfigureAwait(false) ??
                    throw new EndOfStreamException("Project Query Manager closed the pipe.");
                var response = ExternalQueryWireProtocol.ParseResponse(responseBytes);
                if (response.RequestId != request.RequestId)
                {
                    throw new InvalidDataException("Query transport response ID does not match.");
                }

                if (!response.Ok)
                {
                    var error = response.Error ?? throw new InvalidDataException(
                        "Failed query transport response omitted its error.");
                    throw new ExternalQueryRemoteException(error.Code, error.Message);
                }

                return response.Result?.Clone() ?? throw new InvalidDataException(
                    "Successful query transport response omitted its result.");
            }
            catch
            {
                DisposePipe();
                throw;
            }
        }
        finally
        {
            requestGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        await requestGate.WaitAsync().ConfigureAwait(false);
        try
        {
            DisposePipe();
        }
        finally
        {
            requestGate.Release();
            requestGate.Dispose();
        }
    }

    public void Dispose()
    {
        DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    private async Task<NamedPipeClientStream> GetConnectedPipeAsync(
        CancellationToken cancellationToken)
    {
        if (pipe is { IsConnected: true })
        {
            return pipe;
        }

        DisposePipe();
        var candidate = new NamedPipeClientStream(
            ".",
            pipeName,
            PipeDirection.InOut,
            PipeOptions.Asynchronous,
            System.Security.Principal.TokenImpersonationLevel.Identification);
        try
        {
            await candidate.ConnectAsync(
                connectTimeoutMilliseconds,
                cancellationToken).ConfigureAwait(false);
            pipe = candidate;
            return candidate;
        }
        catch
        {
            candidate.Dispose();
            throw;
        }
    }

    private void DisposePipe()
    {
        Interlocked.Exchange(ref pipe, null)?.Dispose();
    }
}

internal static class ExternalQueryWireProtocol
{
    public const string RequestSchema = "resdb-query-ipc-request-v1";
    public const string ResponseSchema = "resdb-query-ipc-response-v1";
    public const int MaximumRequestBytes = 1024 * 1024;
    public const int MaximumResponseBytes = 8 * 1024 * 1024;
    public const int MaximumPipeClients = 8;
    public const int DefaultConnectTimeoutMilliseconds = 2000;

    private const string PipePrefix = "unity-resdb-v1-";

    public static string GetPipeName(string instanceId)
    {
        if (!IsLowerHex(instanceId, 64))
        {
            throw new InvalidDataException("Query transport instance ID is invalid.");
        }

        return PipePrefix + instanceId;
    }

    public static ExternalQueryWireRequest CreateRequest(
        ExternalQueryWireIdentity identity,
        string operation,
        bool requireFresh,
        JsonElement requests,
        string? requestId = null)
    {
        identity = (identity ?? throw new ArgumentNullException(nameof(identity))).Validate();
        if (!ExternalQueryOperations.IsKnown(operation) ||
            requests.ValueKind != JsonValueKind.Array ||
            operation == ExternalQueryOperations.Status && requests.GetArrayLength() != 0)
        {
            throw new InvalidDataException("Query transport request operation is invalid.");
        }

        requestId ??= Guid.NewGuid().ToString("D");
        RequireUuidV4(requestId, "request ID");
        return new ExternalQueryWireRequest(
            RequestSchema,
            requestId,
            identity,
            operation,
            requireFresh,
            requests.Clone());
    }

    public static byte[] SerializeRequest(ExternalQueryWireRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Identity.Validate();
        RequireUuidV4(request.RequestId, "request ID");
        if (request.Schema != RequestSchema ||
            !ExternalQueryOperations.IsKnown(request.Operation) ||
            request.Requests.ValueKind != JsonValueKind.Array ||
            request.Operation == ExternalQueryOperations.Status &&
            request.Requests.GetArrayLength() != 0)
        {
            throw new InvalidDataException("Query transport request is invalid.");
        }

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("config_hash", request.Identity.ConfigHash);
            writer.WriteString("instance_id", request.Identity.InstanceId);
            writer.WriteString("operation", request.Operation);
            writer.WriteString("project_id", request.Identity.ProjectId);
            writer.WriteString("request_id", request.RequestId);
            writer.WritePropertyName("requests");
            WriteCanonical(writer, request.Requests);
            writer.WriteBoolean("require_fresh", request.RequireFresh);
            writer.WriteString("schema", RequestSchema);
            writer.WriteEndObject();
        }

        var bytes = stream.ToArray();
        RequireBounded(bytes, MaximumRequestBytes, "query transport request");
        return bytes;
    }

    public static ExternalQueryWireRequest ParseRequest(byte[] bytes)
    {
        RequireBounded(bytes, MaximumRequestBytes, "query transport request");
        using var document = JsonDocument.Parse(bytes, DocumentOptions);
        var root = RequireObject(document.RootElement, "query transport request");
        RequireExactMembers(
            root,
            "config_hash",
            "instance_id",
            "operation",
            "project_id",
            "request_id",
            "requests",
            "require_fresh",
            "schema");
        var request = CreateRequest(
            new ExternalQueryWireIdentity(
                RequireString(root, "project_id"),
                RequireString(root, "instance_id"),
                RequireString(root, "config_hash")),
            RequireString(root, "operation"),
            RequireBoolean(root, "require_fresh"),
            RequireArray(root, "requests"),
            RequireString(root, "request_id"));
        if (RequireString(root, "schema") != RequestSchema ||
            !bytes.AsSpan().SequenceEqual(SerializeRequest(request)))
        {
            throw new InvalidDataException("Query transport request is not canonical.");
        }

        return request;
    }

    public static ExternalQueryWireResponse Success(string requestId, JsonElement result)
    {
        RequireUuidV4(requestId, "request ID");
        if (result.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("Successful query transport result must be an object.");
        }

        return new ExternalQueryWireResponse(
            ResponseSchema,
            requestId,
            Ok: true,
            result.Clone(),
            Error: null);
    }

    public static ExternalQueryWireResponse Failure(
        string requestId,
        string code,
        string message)
    {
        RequireUuidV4(requestId, "request ID");
        return new ExternalQueryWireResponse(
            ResponseSchema,
            requestId,
            Ok: false,
            Result: null,
            new ExternalQueryWireError(code, message).Validate());
    }

    public static byte[] SerializeResponse(ExternalQueryWireResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        RequireUuidV4(response.RequestId, "request ID");
        if (response.Schema != ResponseSchema ||
            response.Ok && (!response.Result.HasValue || response.Error != null) ||
            !response.Ok && (response.Result.HasValue || response.Error == null) ||
            response.Result is { ValueKind: not JsonValueKind.Object })
        {
            throw new InvalidDataException("Query transport response shape is invalid.");
        }

        response.Error?.Validate();
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WritePropertyName("error");
            if (response.Error == null)
            {
                writer.WriteNullValue();
            }
            else
            {
                writer.WriteStartObject();
                writer.WriteString("code", response.Error.Code);
                writer.WriteString("message", response.Error.Message);
                writer.WriteEndObject();
            }

            writer.WriteBoolean("ok", response.Ok);
            writer.WriteString("request_id", response.RequestId);
            writer.WritePropertyName("result");
            if (response.Result == null)
            {
                writer.WriteNullValue();
            }
            else
            {
                WriteCanonical(writer, response.Result.Value);
            }

            writer.WriteString("schema", ResponseSchema);
            writer.WriteEndObject();
        }

        var bytes = stream.ToArray();
        RequireBounded(bytes, MaximumResponseBytes, "query transport response");
        return bytes;
    }

    public static ExternalQueryWireResponse ParseResponse(byte[] bytes)
    {
        RequireBounded(bytes, MaximumResponseBytes, "query transport response");
        using var document = JsonDocument.Parse(bytes, DocumentOptions);
        var root = RequireObject(document.RootElement, "query transport response");
        RequireExactMembers(root, "error", "ok", "request_id", "result", "schema");
        if (RequireString(root, "schema") != ResponseSchema)
        {
            throw new InvalidDataException("Query transport response schema is invalid.");
        }

        var requestId = RequireString(root, "request_id");
        var ok = RequireBoolean(root, "ok");
        var resultElement = root.GetProperty("result");
        var errorElement = root.GetProperty("error");
        ExternalQueryWireResponse response;
        if (ok)
        {
            if (errorElement.ValueKind != JsonValueKind.Null ||
                resultElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("Successful query transport response is invalid.");
            }

            response = Success(requestId, resultElement);
        }
        else
        {
            if (resultElement.ValueKind != JsonValueKind.Null ||
                errorElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("Failed query transport response is invalid.");
            }

            RequireExactMembers(errorElement, "code", "message");
            response = Failure(
                requestId,
                RequireString(errorElement, "code"),
                RequireString(errorElement, "message"));
        }

        if (!bytes.AsSpan().SequenceEqual(SerializeResponse(response)))
        {
            throw new InvalidDataException("Query transport response is not canonical.");
        }

        return response;
    }

    public static JsonElement SerializeToElement<T>(T value)
    {
        return JsonSerializer.SerializeToElement(value, JsonOptions);
    }

    public static byte[] SerializeCanonicalElement(JsonElement value)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            WriteCanonical(writer, value);
        }

        return stream.ToArray();
    }

    public static async Task WriteFrameAsync(
        Stream stream,
        byte[] payload,
        int maximumBytes,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        RequireBounded(payload, maximumBytes, "query transport frame");
        var header = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(header, payload.Length);
        await stream.WriteAsync(header, cancellationToken).ConfigureAwait(false);
        await stream.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    public static async Task<byte[]?> ReadFrameAsync(
        Stream stream,
        int maximumBytes,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var header = new byte[sizeof(int)];
        var headerBytes = await ReadExactlyOrEofAsync(
            stream,
            header,
            cancellationToken).ConfigureAwait(false);
        if (headerBytes == 0)
        {
            return null;
        }

        if (headerBytes != header.Length)
        {
            throw new EndOfStreamException("Query transport frame header ended early.");
        }

        var length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length < 2 || length > maximumBytes)
        {
            throw new InvalidDataException("Query transport frame length is outside its bound.");
        }

        var payload = new byte[length];
        if (await ReadExactlyOrEofAsync(stream, payload, cancellationToken).ConfigureAwait(false) !=
            payload.Length)
        {
            throw new EndOfStreamException("Query transport frame payload ended early.");
        }

        return payload;
    }

    internal static bool IsLowerHex(string? value, int length)
    {
        return value != null && value.Length == length && value.All(character =>
            (character >= '0' && character <= '9') ||
            (character >= 'a' && character <= 'f'));
    }

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = 64
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false
    };

    private static async Task<int> ReadExactlyOrEofAsync(
        Stream stream,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var read = await stream.ReadAsync(
                buffer.AsMemory(offset, buffer.Length - offset),
                cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            offset += read;
        }

        return offset;
    }

    private static void WriteCanonical(Utf8JsonWriter writer, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                {
                    writer.WriteStartObject();
                    var properties = value.EnumerateObject()
                        .OrderBy(property => property.Name, StringComparer.Ordinal)
                        .ToArray();
                    for (var index = 0; index < properties.Length; index++)
                    {
                        if (index > 0 && properties[index - 1].Name == properties[index].Name)
                        {
                            throw new InvalidDataException("Canonical JSON object has duplicate members.");
                        }

                        writer.WritePropertyName(properties[index].Name);
                        WriteCanonical(writer, properties[index].Value);
                    }

                    writer.WriteEndObject();
                    break;
                }
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in value.EnumerateArray())
                {
                    WriteCanonical(writer, item);
                }

                writer.WriteEndArray();
                break;
            case JsonValueKind.String:
                writer.WriteStringValue(value.GetString());
                break;
            case JsonValueKind.Number:
                if (value.TryGetInt64(out var integer))
                {
                    writer.WriteNumberValue(integer);
                }
                else if (value.TryGetDecimal(out var decimalValue))
                {
                    writer.WriteNumberValue(decimalValue);
                }
                else
                {
                    throw new InvalidDataException("Canonical JSON number is outside supported bounds.");
                }

                break;
            case JsonValueKind.True:
                writer.WriteBooleanValue(true);
                break;
            case JsonValueKind.False:
                writer.WriteBooleanValue(false);
                break;
            case JsonValueKind.Null:
                writer.WriteNullValue();
                break;
            default:
                throw new InvalidDataException("Canonical JSON contains an unsupported value.");
        }
    }

    private static JsonElement RequireObject(JsonElement value, string description)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException(description + " must be an object.");
        }

        return value;
    }

    private static JsonElement RequireArray(JsonElement value, string name)
    {
        if (!value.TryGetProperty(name, out var member) ||
            member.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException(name + " must be an array.");
        }

        return member;
    }

    private static string RequireString(JsonElement value, string name)
    {
        if (!value.TryGetProperty(name, out var member) ||
            member.ValueKind != JsonValueKind.String)
        {
            throw new InvalidDataException(name + " must be a string.");
        }

        return member.GetString() ?? throw new InvalidDataException(name + " is null.");
    }

    private static bool RequireBoolean(JsonElement value, string name)
    {
        if (!value.TryGetProperty(name, out var member) ||
            member.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            throw new InvalidDataException(name + " must be a boolean.");
        }

        return member.GetBoolean();
    }

    private static void RequireExactMembers(JsonElement value, params string[] names)
    {
        var actual = value.EnumerateObject()
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        var expected = names.OrderBy(name => name, StringComparer.Ordinal).ToArray();
        if (!actual.SequenceEqual(expected, StringComparer.Ordinal))
        {
            throw new InvalidDataException("Query transport object members are invalid.");
        }
    }

    private static void RequireUuidV4(string value, string description)
    {
        if (!Guid.TryParseExact(value, "D", out var guid) ||
            guid.Version != 4 ||
            !string.Equals(value, guid.ToString("D"), StringComparison.Ordinal))
        {
            throw new InvalidDataException(description + " must be a canonical UUID v4.");
        }
    }

    private static void RequireBounded(byte[]? bytes, int maximumBytes, string description)
    {
        if (bytes == null || bytes.Length < 2 || bytes.Length > maximumBytes)
        {
            throw new InvalidDataException(description + " is empty or exceeds its byte bound.");
        }
    }
}
