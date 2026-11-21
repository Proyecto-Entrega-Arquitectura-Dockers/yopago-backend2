using System.Security.Cryptography;

namespace YoPagoBackEnd.Services;

/// <summary>PBKDF2-SHA256 con sal por usuario. Formato almacenado: base64(sal):base64(hash).</summary>
public static class Passwords
{
    public static string Hash(string password)
    {
        var sal = RandomNumberGenerator.GetBytes(16);
        return Convert.ToBase64String(sal) + ":" + Convert.ToBase64String(Derivar(password, sal));
    }

    public static bool Verificar(string password, string almacenado)
    {
        try
        {
            var partes = almacenado.Split(':');
            var sal = Convert.FromBase64String(partes[0]);
            return CryptographicOperations.FixedTimeEquals(Convert.FromBase64String(partes[1]), Derivar(password, sal));
        }
        catch (FormatException) { return false; }
        catch (IndexOutOfRangeException) { return false; }
    }

    private static byte[] Derivar(string password, byte[] sal) =>
        Rfc2898DeriveBytes.Pbkdf2(password, sal, 100_000, HashAlgorithmName.SHA256, 32);
}
