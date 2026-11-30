using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Infraestructura.Persistencia;

namespace Clinica.Infraestructura.Comun;

public class EjecutorTransacciones : IEjecutorTransacciones
{
    private readonly ClinicaDbContext _db;

    public EjecutorTransacciones(ClinicaDbContext db) => _db = db;

    public async Task<T> EjecutarAsync<T>(Func<Task<T>> operacion, CancellationToken ct = default)
    {
        // Si ya hay una transacción abierta, la operación forma parte de ella.
        if (_db.Database.CurrentTransaction is not null)
            return await operacion();

        await using var transaccion = await _db.Database.BeginTransactionAsync(ct);
        var resultado = await operacion();
        await transaccion.CommitAsync(ct);
        return resultado;
    }
}
