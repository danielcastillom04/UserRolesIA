using System.Security.Cryptography;

namespace UserRolesIA.Commands;

public static class CommandRunner
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public static string GenerateTicketNumber(string source = "MVC")
    {
        var prefix = source.Equals("API", StringComparison.OrdinalIgnoreCase) ? "API" : "TCK";
        var suffix = string.Create(4, 0, (characters, _) =>
        {
            for (var index = 0; index < characters.Length; index++)
                characters[index] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        });
        return $"{prefix}-{DateTime.UtcNow:yyyyMMdd}-{suffix}";
    }
}
