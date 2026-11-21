using Microsoft.AspNetCore.Mvc;
using YoPagoBackEnd.Models;
using YoPagoBackEnd.Services;

namespace YoPagoBackEnd.Controllers;

/// <summary>Entrada del backend de YoPago. /solicitudes lo usa SSO (red interna); el resto, el frontend de YoPago.</summary>
[ApiController]
[Route("api/pagos")]
public class WSPagos : ControllerBase
{
    private readonly SrvAutenticacion _auth;
    private readonly SrvProcesarPago _pagos;
    private readonly SrvConsultarPendientes _consultas;

    public WSPagos(SrvAutenticacion auth, SrvProcesarPago pagos, SrvConsultarPendientes consultas)
    {
        _auth = auth;
        _pagos = pagos;
        _consultas = consultas;
    }

    // ---------------------------------------------------------------- SSO → YoPago

    [HttpPost("solicitudes")]
    public IActionResult CrearSolicitudes([FromBody] List<SolicitudPago> solicitudes)
    {
        if (solicitudes is null || solicitudes.Count == 0 ||
            solicitudes.Any(s => string.IsNullOrWhiteSpace(s.Cedula) || string.IsNullOrWhiteSpace(s.NumeroCompra) || s.Valor <= 0))
            return BadRequest(new { error = "Cada solicitud necesita cedula, numeroCompra y valor mayor que cero" });

        _pagos.RegistrarSolicitudes(solicitudes);
        return Ok(new { recibidas = solicitudes.Count });
    }

    [HttpGet("solicitudes/{numeroCompra}")]
    public IActionResult EstadoDeCompra(string numeroCompra)
    {
        var estado = _consultas.EstadoDe(numeroCompra);
        return estado is null ? NotFound(new { error = "Compra desconocida" }) : Ok(estado);
    }

    // ---------------------------------------------------------------- frontend de YoPago → backend

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest req)
    {
        var r = _auth.Login(req.Cedula ?? "", req.Password ?? "");
        return r is null ? Unauthorized(new { error = "Cédula o contraseña incorrecta" }) : Ok(r);
    }

    [HttpGet("pendientes")]
    public IActionResult Pendientes()
    {
        var cedula = CedulaDelToken();
        return cedula is null ? Unauthorized(new { error = "Sesión inválida o vencida" }) : Ok(_consultas.PendientesDe(cedula));
    }

    [HttpPost("pagar")]
    public IActionResult Pagar([FromBody] PagarRequest req)
    {
        var cedula = CedulaDelToken();
        if (cedula is null) return Unauthorized(new { error = "Sesión inválida o vencida" });
        var r = _pagos.Pagar(cedula, req.NumeroCompra ?? "");
        return r is null ? NotFound(new { error = "La compra no existe o no es suya" }) : Ok(r);
    }

    private string? CedulaDelToken()
    {
        var h = Request.Headers.Authorization.ToString();
        return h.StartsWith("Bearer ") ? _auth.ValidarToken(h["Bearer ".Length..]) : null;
    }
}
