#nullable disable

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBExternalQueryWireRequest
    {
        public UnityResDBExternalQueryWireRequest(
            string requestId,
            string pipeName,
            byte[] bytes,
            IDictionary<string, object> document)
        {
            RequestId = requestId;
            PipeName = pipeName;
            Bytes = bytes;
            Document = document;
        }

        public string RequestId { get; }
        public string PipeName { get; }
        public byte[] Bytes { get; }
        public IDictionary<string, object> Document { get; }
    }

    internal sealed class UnityResDBExternalQueryWireError
    {
        public UnityResDBExternalQueryWireError(string code, string message)
        {
            Code = code;
            Message = message;
        }

        public string Code { get; }
        public string Message { get; }
    }

    internal sealed class UnityResDBExternalQueryWireResponse
    {
        public UnityResDBExternalQueryWireResponse(
            string requestId,
            bool ok,
            IDictionary<string, object> result,
            UnityResDBExternalQueryWireError error,
            IDictionary<string, object> document,
            int byteCount)
        {
            RequestId = requestId;
            Ok = ok;
            Result = result;
            Error = error;
            Document = document;
            ByteCount = byteCount;
        }

        public string RequestId { get; }
        public bool Ok { get; }
        public IDictionary<string, object> Result { get; }
        public UnityResDBExternalQueryWireError Error { get; }
        public IDictionary<string, object> Document { get; }
        public int ByteCount { get; }
    }

    internal interface IUnityResDBExternalQueryTransport
    {
        Task<byte[]> RoundTripAsync(
            string pipeName,
            byte[] requestBytes,
            CancellationToken cancellationToken);
    }

    internal sealed class UnityResDBNamedPipeQueryTransport : IUnityResDBExternalQueryTransport
    {
        private readonly int connectTimeoutMilliseconds;

        public UnityResDBNamedPipeQueryTransport(
            int connectTimeoutMilliseconds =
                UnityResDBExternalQueryWireProtocol.DefaultConnectTimeoutMilliseconds)
        {
            if (connectTimeoutMilliseconds < 1 || connectTimeoutMilliseconds > 30000)
            {
                throw new ArgumentOutOfRangeException(nameof(connectTimeoutMilliseconds));
            }

            this.connectTimeoutMilliseconds = connectTimeoutMilliseconds;
        }

        public async Task<byte[]> RoundTripAsync(
            string pipeName,
            byte[] requestBytes,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(pipeName))
            {
                throw new ArgumentException("Query pipe name is required.", nameof(pipeName));
            }

            using (var pipe = new NamedPipeClientStream(
                ".",
                pipeName,
                PipeDirection.InOut,
                PipeOptions.Asynchronous,
                TokenImpersonationLevel.Identification))
            using (cancellationToken.Register(state => ((NamedPipeClientStream)state).Dispose(), pipe))
            {
                try
                {
                    await pipe.ConnectAsync(
                        connectTimeoutMilliseconds,
                        cancellationToken).ConfigureAwait(false);
                    await UnityResDBExternalQueryWireProtocol.WriteFrameAsync(
                        pipe,
                        requestBytes,
                        UnityResDBExternalQueryWireProtocol.MaximumRequestBytes,
                        cancellationToken).ConfigureAwait(false);
                    var response = await UnityResDBExternalQueryWireProtocol.ReadFrameAsync(
                        pipe,
                        UnityResDBExternalQueryWireProtocol.MaximumResponseBytes,
                        cancellationToken).ConfigureAwait(false);
                    if (response == null)
                    {
                        throw new EndOfStreamException("Project Query Manager closed the pipe.");
                    }

                    return response;
                }
                catch (Exception) when (cancellationToken.IsCancellationRequested)
                {
                    throw new OperationCanceledException(cancellationToken);
                }
            }
        }
    }

    internal static class UnityResDBExternalQueryWireProtocol
    {
        public const string RequestSchema = "resdb-query-ipc-request-v1";
        public const string ResponseSchema = "resdb-query-ipc-response-v1";
        public const int MaximumRequestBytes = 1024 * 1024;
        public const int MaximumResponseBytes = 8 * 1024 * 1024;
        public const int DefaultConnectTimeoutMilliseconds = 2000;
        public const int MaximumJsonDepth = 64;

        private const string PipePrefix = "unity-resdb-v1-";

        public static UnityResDBExternalQueryWireRequest CreateRequest(
            UnityResDBExternalProjectConfiguration configuration,
            UnityResDBExternalQueryBatch batch,
            string requestId = null)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            if (batch == null)
            {
                throw new ArgumentNullException(nameof(batch));
            }

            requestId = UnityResDBProtocol.RequireUuidV4(
                requestId ?? Guid.NewGuid().ToString("D"),
                "query request ID");
            if (!UnityResDBExternalQueryBatch.IsLowerHex(configuration.InstanceId, 64) ||
                !UnityResDBExternalQueryBatch.IsLowerHex(configuration.ConfigurationHash, 64))
            {
                throw new InvalidDataException("Query project identity is invalid.");
            }

            var document = UnityResDBJson.Object(
                UnityResDBJson.Member("config_hash", configuration.ConfigurationHash),
                UnityResDBJson.Member("instance_id", configuration.InstanceId),
                UnityResDBJson.Member("operation", batch.OperationName),
                UnityResDBJson.Member("project_id", configuration.ProjectId),
                UnityResDBJson.Member("request_id", requestId),
                UnityResDBJson.Member("requests", batch.ToRequestMembers()),
                UnityResDBJson.Member("require_fresh", batch.RequireFresh),
                UnityResDBJson.Member("schema", RequestSchema));
            var bytes = UnityResDBJson.Serialize(document);
            RequireBounded(bytes, MaximumRequestBytes, "query request");
            return new UnityResDBExternalQueryWireRequest(
                requestId,
                GetPipeName(configuration.InstanceId),
                bytes,
                document);
        }

        public static UnityResDBExternalQueryWireRequest CreateStatusRequest(
            UnityResDBExternalProjectConfiguration configuration,
            string requestId = null)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            requestId = UnityResDBProtocol.RequireUuidV4(
                requestId ?? Guid.NewGuid().ToString("D"),
                "query status request ID");
            if (!configuration.IsFormalBinding ||
                !UnityResDBExternalQueryBatch.IsLowerHex(configuration.InstanceId, 64) ||
                !UnityResDBExternalQueryBatch.IsLowerHex(
                    configuration.ConfigurationHash,
                    64))
            {
                throw new InvalidDataException(
                    "Query status requires a valid formal project binding.");
            }

            var document = UnityResDBJson.Object(
                UnityResDBJson.Member("config_hash", configuration.ConfigurationHash),
                UnityResDBJson.Member("instance_id", configuration.InstanceId),
                UnityResDBJson.Member("operation", "status"),
                UnityResDBJson.Member("project_id", configuration.ProjectId),
                UnityResDBJson.Member("request_id", requestId),
                UnityResDBJson.Member("requests", new List<object>()),
                UnityResDBJson.Member("require_fresh", false),
                UnityResDBJson.Member("schema", RequestSchema));
            var bytes = UnityResDBJson.Serialize(document);
            RequireBounded(bytes, MaximumRequestBytes, "query status request");
            return new UnityResDBExternalQueryWireRequest(
                requestId,
                GetPipeName(configuration.InstanceId),
                bytes,
                document);
        }

        public static UnityResDBExternalQueryWireResponse ParseResponse(
            byte[] bytes,
            string expectedRequestId)
        {
            RequireBounded(bytes, MaximumResponseBytes, "query response");
            RequireMaximumNesting(bytes, MaximumJsonDepth);
            var root = UnityResDBJson.RequireObject(
                UnityResDBJson.Parse(bytes),
                "query_response");
            UnityResDBJson.RequireExactMembers(
                root,
                "query_response",
                "error",
                "ok",
                "request_id",
                "result",
                "schema");
            if (!BytesEqual(bytes, UnityResDBJson.Serialize(root)))
            {
                throw new InvalidDataException("Query response is not canonical UTF-8 JSON.");
            }

            if (!string.Equals(
                    UnityResDBJson.RequireString(root, "schema", "query_response"),
                    ResponseSchema,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException("Query response schema is invalid.");
            }

            var requestId = UnityResDBProtocol.RequireUuidV4(
                UnityResDBJson.RequireString(root, "request_id", "query_response"),
                "query response request ID");
            if (!string.Equals(requestId, expectedRequestId, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Query response request ID does not match.");
            }

            var ok = UnityResDBJson.RequireBoolean(root, "ok", "query_response");
            var resultValue = UnityResDBJson.RequireMember(root, "result", "query_response");
            var errorValue = UnityResDBJson.RequireMember(root, "error", "query_response");
            if (ok)
            {
                if (errorValue != null)
                {
                    throw new InvalidDataException("Successful query response contains an error.");
                }

                return new UnityResDBExternalQueryWireResponse(
                    requestId,
                    true,
                    UnityResDBJson.RequireObject(resultValue, "query_response.result"),
                    null,
                    root,
                    bytes.Length);
            }

            if (resultValue != null)
            {
                throw new InvalidDataException("Failed query response contains a result.");
            }

            var error = UnityResDBJson.RequireObject(errorValue, "query_response.error");
            UnityResDBJson.RequireExactMembers(
                error,
                "query_response.error",
                "code",
                "message");
            var code = UnityResDBJson.RequireString(error, "code", "query_response.error");
            var message = UnityResDBJson.RequireString(error, "message", "query_response.error");
            ValidatePublicError(code, message);
            return new UnityResDBExternalQueryWireResponse(
                requestId,
                false,
                null,
                new UnityResDBExternalQueryWireError(code, message),
                root,
                bytes.Length);
        }

        public static string GetPipeName(string instanceId)
        {
            if (!UnityResDBExternalQueryBatch.IsLowerHex(instanceId, 64))
            {
                throw new InvalidDataException("Query transport instance ID is invalid.");
            }

            return PipePrefix + instanceId;
        }

        public static async Task WriteFrameAsync(
            Stream stream,
            byte[] payload,
            int maximumBytes,
            CancellationToken cancellationToken)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            RequireBounded(payload, maximumBytes, "query frame");
            var length = payload.Length;
            var header = new[]
            {
                (byte)length,
                (byte)(length >> 8),
                (byte)(length >> 16),
                (byte)(length >> 24)
            };
            await stream.WriteAsync(header, 0, header.Length, cancellationToken)
                .ConfigureAwait(false);
            await stream.WriteAsync(payload, 0, payload.Length, cancellationToken)
                .ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }

        public static async Task<byte[]> ReadFrameAsync(
            Stream stream,
            int maximumBytes,
            CancellationToken cancellationToken)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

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
                throw new EndOfStreamException("Query frame header ended early.");
            }

            var length = header[0] |
                header[1] << 8 |
                header[2] << 16 |
                header[3] << 24;
            if (length < 2 || length > maximumBytes)
            {
                throw new InvalidDataException("Query frame length is outside its bound.");
            }

            var payload = new byte[length];
            if (await ReadExactlyOrEofAsync(stream, payload, cancellationToken)
                    .ConfigureAwait(false) != payload.Length)
            {
                throw new EndOfStreamException("Query frame payload ended early.");
            }

            return payload;
        }

        private static async Task<int> ReadExactlyOrEofAsync(
            Stream stream,
            byte[] buffer,
            CancellationToken cancellationToken)
        {
            var offset = 0;
            while (offset < buffer.Length)
            {
                var read = await stream.ReadAsync(
                    buffer,
                    offset,
                    buffer.Length - offset,
                    cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                offset += read;
            }

            return offset;
        }

        private static void RequireMaximumNesting(byte[] bytes, int maximumDepth)
        {
            var depth = 0;
            var inString = false;
            var escaped = false;
            for (var index = 0; index < bytes.Length; index++)
            {
                var value = bytes[index];
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (value == '\\')
                    {
                        escaped = true;
                    }
                    else if (value == '"')
                    {
                        inString = false;
                    }

                    continue;
                }

                if (value == '"')
                {
                    inString = true;
                }
                else if (value == '{' || value == '[')
                {
                    depth++;
                    if (depth > maximumDepth)
                    {
                        throw new InvalidDataException("Query response JSON exceeds its depth bound.");
                    }
                }
                else if (value == '}' || value == ']')
                {
                    depth--;
                    if (depth < 0)
                    {
                        throw new InvalidDataException("Query response JSON nesting is invalid.");
                    }
                }
            }
        }

        internal static void ValidatePublicError(string code, string message)
        {
            if (string.IsNullOrEmpty(code) || code.Length > 64 ||
                code.Any(character =>
                    (character < 'a' || character > 'z') &&
                    (character < '0' || character > '9') &&
                    character != '_') ||
                string.IsNullOrEmpty(message) || message.Length > 1024 ||
                message.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0)
            {
                throw new InvalidDataException("Query response error is invalid.");
            }
        }

        private static void RequireBounded(byte[] bytes, int maximumBytes, string context)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            if (bytes.Length < 2 || bytes.Length > maximumBytes)
            {
                throw new InvalidDataException(context + " is outside its byte bound.");
            }
        }

        private static bool BytesEqual(byte[] first, byte[] second)
        {
            if (first.Length != second.Length)
            {
                return false;
            }

            for (var index = 0; index < first.Length; index++)
            {
                if (first[index] != second[index])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
