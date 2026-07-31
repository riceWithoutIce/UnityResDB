namespace Rice.UnityResDB.UnityYamlProvider;

internal static class UnityGuid
{
    public static string NormalizeNonZero(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        if (!TryNormalize(value, out var normalized, out var isZero) || isZero)
        {
            throw new ArgumentException(
                "Cross-resource identities require a nonzero 32-character hexadecimal GUID.",
                parameterName);
        }

        return normalized;
    }

    public static bool TryNormalize(
        string? value,
        out string normalized,
        out bool isZero)
    {
        normalized = string.Empty;
        isZero = false;
        if (value == null || value.Length != 32)
        {
            return false;
        }

        var zero = true;
        foreach (var character in value)
        {
            if (!Uri.IsHexDigit(character))
            {
                return false;
            }

            zero &= character == '0';
        }

        normalized = value.ToLowerInvariant();
        isZero = zero;
        return true;
    }
}
