using YoPagoBackEnd.Data;
using YoPagoBackEnd.Models;

namespace YoPagoBackEnd.Services;

public class SrvProcesarPago
{
    private readonly ReposTransacciones _repo;

    public SrvProcesarPago(ReposTransacciones repo) => _repo = repo;

    /// <summary>SSO envía las compras pendientes (puede ser un lote). Idempotente por número de compra.</summary>
    public void RegistrarSolicitudes(IEnumerable<SolicitudPago> solicitudes)
    {
        foreach (var s in solicitudes) _repo.GuardarSolicitud(s);
    }

    /// <summary>
    /// El cliente paga una compra suya. Aquí iría la pasarela real; en el laboratorio el pago se da por aprobado
    /// por el valor completo de la solicitud. Repetir la petición no cobra dos veces.
    /// </summary>
    public EstadoPago? Pagar(string cedula, string numeroCompra)
    {
        var t = _repo.Obtener(numeroCompra);
        if (t is null || t.Cedula != cedula) return null;
        if (t.Estado == "PENDIENTE") _repo.MarcarPagada(numeroCompra, cedula, t.Valor);
        var actual = _repo.Obtener(numeroCompra)!;
        return new EstadoPago(actual.NumeroCompra, actual.Cedula, actual.Estado, actual.ValorPagado);
    }
}
