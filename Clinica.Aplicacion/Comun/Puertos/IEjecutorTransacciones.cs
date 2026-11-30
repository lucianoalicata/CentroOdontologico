namespace Clinica.Aplicacion.Comun.Puertos;

/// <summary>
/// Ejecuta varias operaciones que guardan por separado como una sola unidad: si alguna falla,
/// se deshacen todas. Se usa cuando una entidad necesita el Id que la base asigna a otra.
/// </summary>
public interface IEjecutorTransacciones
{
    Task<T> EjecutarAsync<T>(Func<Task<T>> operacion, CancellationToken ct = default);
}
