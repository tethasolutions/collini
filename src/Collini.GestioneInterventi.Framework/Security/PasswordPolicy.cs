using Collini.GestioneInterventi.Framework.Exceptions;

namespace Collini.GestioneInterventi.Framework.Security;

/// <summary>Requisiti minimi di ogni password impostata. Gli stessi controlli sono ripetuti nel frontend.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 64;

    public static void Validate(string? password, string? userName)
    {
        if (password == null
            || password.Length < MinLength
            || password.Length > MaxLength
            || !password.Any(char.IsUpper)
            || !password.Any(char.IsLower)
            || !password.Any(char.IsDigit))
        {
            throw new ColliniException(
                $"La password deve avere da {MinLength} a {MaxLength} caratteri, con almeno una maiuscola, una minuscola e un numero.");
        }

        if (string.Equals(password, userName, StringComparison.OrdinalIgnoreCase))
        {
            throw new ColliniException("La password non può essere uguale al nome utente.");
        }
    }
}
