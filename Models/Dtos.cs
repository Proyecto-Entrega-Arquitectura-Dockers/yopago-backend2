namespace YoPagoBackEnd.Models;

/// <summary>SSO → YoPago: una compra pendiente de pago (cédula, número de compra y valor).</summary>
public record SolicitudPago(string Cedula, string NumeroCompra, decimal Valor);

/// <summary>Fila de DB_YoPago.</summary>
public record Transaccion(string NumeroCompra, string Cedula, decimal Valor, string Estado,
                          decimal? ValorPagado, DateTime? FechaPago);

/// <summary>YoPago → SSO: cédula, número de compra y valor pagado. Estado: PENDIENTE | PAGADO.</summary>
public record EstadoPago(string NumeroCompra, string Cedula, string Estado, decimal? ValorPagado);

public record Cliente(string Cedula, string Nombre, string PasswordHash);

public record LoginRequest(string Cedula, string Password);
public record LoginResponse(string Token, string Nombre, string Cedula);
public record PagarRequest(string NumeroCompra);
