using System.Globalization;
using Microsoft.Data.Sqlite;
using YoPagoBackEnd.Models;
using YoPagoBackEnd.Services;

namespace YoPagoBackEnd.Data;

/// <summary>
/// Acceso a DB_YoPago con ADO.NET (Microsoft.Data.Sqlite). Los valores monetarios se guardan como texto
/// (invariante) para no perder precisión decimal.
/// </summary>
public class ReposTransacciones
{
    private readonly string _cadena;

    public ReposTransacciones(IConfiguration config)
    {
        _cadena = config.GetConnectionString("DB_YoPago") ?? "Data Source=yopago.db";
    }

    private SqliteConnection Abrir()
    {
        var c = new SqliteConnection(_cadena);
        c.Open();
        return c;
    }

    public void Inicializar()
    {
        using var c = Abrir();
        Ejecutar(c, @"CREATE TABLE IF NOT EXISTS Clientes (
                         Cedula TEXT PRIMARY KEY, Nombre TEXT NOT NULL, PasswordHash TEXT NOT NULL);");
        Ejecutar(c, @"CREATE TABLE IF NOT EXISTS Transacciones (
                         NumeroCompra TEXT PRIMARY KEY, Cedula TEXT NOT NULL, Valor TEXT NOT NULL,
                         Estado TEXT NOT NULL, ValorPagado TEXT NULL, FechaCreacion TEXT NOT NULL, FechaPago TEXT NULL);");

        // Clientes de prueba: las mismas cédulas que existen en el Autenticador de SSO. Clave: yopago123
        foreach (var (cedula, nombre) in new[] { ("1012345678", "Ana Pérez"), ("1020304050", "Luis Gómez"),
                                                 ("1000000001", "Cliente OFAC Rechazado"), ("9000000001", "Cliente OFAC En Proceso"),
                                                 ("1030000001", "David Ontiveros"), ("1030000002", "J Araque"),
                                                 ("1030000003", "Andres Beltran"), ("1030000004", "JS Urbano") })
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT OR IGNORE INTO Clientes (Cedula, Nombre, PasswordHash) VALUES ($c, $n, $h)";
            cmd.Parameters.AddWithValue("$c", cedula);
            cmd.Parameters.AddWithValue("$n", nombre);
            cmd.Parameters.AddWithValue("$h", Passwords.Hash("yopago123"));
            cmd.ExecuteNonQuery();
        }
    }

    public Cliente? ObtenerCliente(string cedula)
    {
        using var c = Abrir();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Cedula, Nombre, PasswordHash FROM Clientes WHERE Cedula = $c";
        cmd.Parameters.AddWithValue("$c", cedula);
        using var r = cmd.ExecuteReader();
        return r.Read() ? new Cliente(r.GetString(0), r.GetString(1), r.GetString(2)) : null;
    }

    /// <summary>Crea la solicitud o, si sigue pendiente, actualiza su valor. Una ya pagada no se toca (idempotente).</summary>
    public void GuardarSolicitud(SolicitudPago s)
    {
        using var c = Abrir();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO Transacciones (NumeroCompra, Cedula, Valor, Estado, FechaCreacion)
                            VALUES ($n, $c, $v, 'PENDIENTE', $f)
                            ON CONFLICT(NumeroCompra) DO UPDATE SET Cedula = excluded.Cedula, Valor = excluded.Valor
                            WHERE Transacciones.Estado = 'PENDIENTE'";
        cmd.Parameters.AddWithValue("$n", s.NumeroCompra);
        cmd.Parameters.AddWithValue("$c", s.Cedula);
        cmd.Parameters.AddWithValue("$v", Texto(s.Valor));
        cmd.Parameters.AddWithValue("$f", DateTime.UtcNow.ToString("O"));
        cmd.ExecuteNonQuery();
    }

    public Transaccion? Obtener(string numeroCompra)
    {
        using var c = Abrir();
        using var cmd = c.CreateCommand();
        cmd.CommandText = SelectTransaccion + " WHERE NumeroCompra = $n";
        cmd.Parameters.AddWithValue("$n", numeroCompra);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Leer(r) : null;
    }

    public List<Transaccion> ListarPendientes(string cedula)
    {
        using var c = Abrir();
        using var cmd = c.CreateCommand();
        cmd.CommandText = SelectTransaccion + " WHERE Cedula = $c AND Estado = 'PENDIENTE' ORDER BY FechaCreacion";
        cmd.Parameters.AddWithValue("$c", cedula);
        using var r = cmd.ExecuteReader();
        var lista = new List<Transaccion>();
        while (r.Read()) lista.Add(Leer(r));
        return lista;
    }

    /// <summary>Marca como pagada solo si sigue pendiente y es de ese cliente. Devuelve filas afectadas (1 = pagó ahora).</summary>
    public int MarcarPagada(string numeroCompra, string cedula, decimal valorPagado)
    {
        using var c = Abrir();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"UPDATE Transacciones SET Estado = 'PAGADO', ValorPagado = $v, FechaPago = $f
                            WHERE NumeroCompra = $n AND Cedula = $c AND Estado = 'PENDIENTE'";
        cmd.Parameters.AddWithValue("$v", Texto(valorPagado));
        cmd.Parameters.AddWithValue("$f", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("$n", numeroCompra);
        cmd.Parameters.AddWithValue("$c", cedula);
        return cmd.ExecuteNonQuery();
    }

    // ---------------------------------------------------------------- utilidades

    private const string SelectTransaccion =
        "SELECT NumeroCompra, Cedula, Valor, Estado, ValorPagado, FechaPago FROM Transacciones";

    private static Transaccion Leer(SqliteDataReader r) => new(
        r.GetString(0), r.GetString(1), Decimal(r.GetString(2)), r.GetString(3),
        r.IsDBNull(4) ? null : Decimal(r.GetString(4)),
        r.IsDBNull(5) ? null : DateTime.Parse(r.GetString(5), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

    private static string Texto(decimal d) => d.ToString(CultureInfo.InvariantCulture);
    private static decimal Decimal(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);

    private static void Ejecutar(SqliteConnection c, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }
}
