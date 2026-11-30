using System.Text.Json.Serialization;

namespace RiceWithoutIce.ResDb.Scanner;

/// <summary>Actual UPM package location supplied by the launching Editor or an offline caller.</summary>
internal sealed record RegisteredPackageRoot(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("resolvedPath")] string ResolvedPath);
