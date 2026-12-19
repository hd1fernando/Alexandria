namespace Alexandria.Services.Purchases;

internal static class DocumentValidator
{
    public static bool TryNormalize(string? document, out string normalized)
    {
        normalized = string.Empty;

        if (string.IsNullOrWhiteSpace(document))
        {
            return false;
        }

        var sanitized = new string(document
            .Where(c => !char.IsWhiteSpace(c) && c != '.' && c != '-' && c != '/')
            .Select(char.ToUpperInvariant)
            .ToArray());

        if (sanitized.Length == 11 && sanitized.All(char.IsAsciiDigit))
        {
            if (!IsValidCpf(sanitized))
            {
                return false;
            }

            normalized = sanitized;
            return true;
        }

        if (sanitized.Length == 14
            && sanitized.Take(12).All(IsAsciiLetterOrDigit)
            && sanitized.Skip(12).All(char.IsAsciiDigit))
        {
            if (!IsValidCnpj(sanitized))
            {
                return false;
            }

            normalized = sanitized;
            return true;
        }

        return false;
    }

    private static bool IsValidCpf(string cpf)
    {
        if (cpf.All(c => c == cpf[0]))
        {
            return false;
        }

        var firstDigit = CalculateCpfDigit(cpf.AsSpan(0, 9));
        if (cpf[9] - '0' != firstDigit)
        {
            return false;
        }

        var secondDigit = CalculateCpfDigit(cpf.AsSpan(0, 10));
        return cpf[10] - '0' == secondDigit;
    }

    private static int CalculateCpfDigit(ReadOnlySpan<char> digits)
    {
        var sum = 0;
        var weight = digits.Length + 1;

        foreach (var character in digits)
        {
            sum += (character - '0') * weight;
            weight--;
        }

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }

    private static bool IsValidCnpj(string cnpj)
    {
        if (cnpj.All(c => c == cnpj[0]))
        {
            return false;
        }

        var firstDigit = CalculateCnpjDigit(cnpj.AsSpan(0, 12));
        if (cnpj[12] - '0' != firstDigit)
        {
            return false;
        }

        var secondDigit = CalculateCnpjDigit(cnpj.AsSpan(0, 13));
        return cnpj[13] - '0' == secondDigit;
    }

    private static int CalculateCnpjDigit(ReadOnlySpan<char> characters)
    {
        var sum = 0;
        var weight = 2;

        for (var i = characters.Length - 1; i >= 0; i--)
        {
            sum += (characters[i] - 48) * weight;
            weight = weight == 9 ? 2 : weight + 1;
        }

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }

    private static bool IsAsciiLetterOrDigit(char character)
    {
        return character is >= '0' and <= '9' or >= 'A' and <= 'Z';
    }
}
