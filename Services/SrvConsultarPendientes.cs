using YoPagoBackEnd.Data;
using YoPagoBackEnd.Models;

namespace YoPagoBackEnd.Services;

/// <summary>Consultas: compras SSO pendientes de un cliente y estado de pago de una compra (lo que reconsulta TimerConfirmacionPago de SSO).</summary>
public class SrvConsultarPendientes
{
    private readonly ReposTransacciones _repo;

    public SrvConsultarPendientes(ReposTransacciones repo) => _repo = repo;

    public List<Transaccion> PendientesDe(string cedula) => _repo.ListarPendientes(cedula);

    public EstadoPago? EstadoDe(string numeroCompra)
    {
        var t = _repo.Obtener(numeroCompra);
        return t is null ? null : new EstadoPago(t.NumeroCompra, t.Cedula, t.Estado, t.ValorPagado);
    }
}
