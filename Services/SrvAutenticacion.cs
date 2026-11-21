using System.Security.Cryptography;
using System.Text;
using YoPagoBackEnd.Data;
using YoPagoBackEnd.Models;

namespace YoPagoBackEnd.Services;

/// <summary>El cliente se identifica en YoPago con cédula y contraseña (credenciales propias de YoPago).</summary>
public class SrvAutenticacion
{
    private readonly ReposTransacciones _repo;
    private readonly byte[] _secreto;
    private readonly int _minutos;

    public SrvAutenticacion(ReposTransacciones repo, IConfiguration config)
    {
        _repo = repo;
        _secreto = Encoding.UTF8.GetBytes(config["Auth:Secreto"] ?? throw new InvalidOperationException("Falta Auth:Secreto"));
        _minutos = config.GetValue("Auth:TokenMinutos", 30);
    }

    public LoginResponse? Login(string cedula, string password)
    {
        var c = _repo.ObtenerCliente(cedula);
        if (c is null || !Passwords.Verificar(password, c.PasswordHash)) return null;
        return new LoginResponse(Firmar(c.Cedula), c.Nombre, c.Cedula);
    }

    /// <summary>Devuelve la cédula del token si es válido y no venció; si no, null.</summary>
    public string? ValidarToken(string? token)
    {
        if (string.IsNullOrEmpty(token)) return null;
        var punto = token.IndexOf('.');
        if (punto < 0) return null;
        try
        {
            var payload = token[..punto];
            var firma = Base64UrlDecode(token[(punto + 1)..]);
            if (!CryptographicOperations.FixedTimeEquals(firma, Hmac(payload))) return null;
            var partes = Encoding.UTF8.GetString(Base64UrlDecode(payload)).Split('|');
            return long.Parse(partes[1]) > DateTimeOffset.UtcNow.ToUnixTimeSeconds() ? partes[0] : null;
        }
        catch (Exception e) when (e is FormatException or IndexOutOfRangeException) { return null; }
    }

    private string Firmar(string cedula)
    {
        var exp = DateTimeOffset.UtcNow.AddMinutes(_minutos).ToUnixTimeSeconds();
        var payload = Base64UrlEncode(Encoding.UTF8.GetBytes($"{cedula}|{exp}"));
        return payload + "." + Base64UrlEncode(Hmac(payload));
    }

    private byte[] Hmac(string datos) => HMACSHA256.HashData(_secreto, Encoding.UTF8.GetBytes(datos));

    private static string Base64UrlEncode(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
    }
}
