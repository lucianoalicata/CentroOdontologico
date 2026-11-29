using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Dominio.Odontograma;

namespace Clinica.Aplicacion.Odontograma.Servicios;

/// <summary>
/// Catálogo de condiciones dentales activas, para que el frontend resuelva el id de cada
/// condición por su código. Lo consultan quienes pueden ver el odontograma.
/// </summary>
public class ListarCondicionesDentalesUseCase
{
    private readonly IOdontogramaRepository _odontogramas;
    private readonly IUsuarioActual _usuario;

    public ListarCondicionesDentalesUseCase(IOdontogramaRepository odontogramas, IUsuarioActual usuario)
    {
        _odontogramas = odontogramas;
        _usuario = usuario;
    }

    public async Task<IReadOnlyList<CondicionDentalDto>> EjecutarAsync(CancellationToken ct = default)
    {
        PermisosOdontograma.ExigirConsulta(_usuario);

        var condiciones = await _odontogramas.ListarCondicionesActivasAsync(ct);
        return condiciones
            .OrderBy(c => c.Nombre)
            .Select(c => new CondicionDentalDto(c.Id, c.Codigo, c.Nombre, c.AplicaPorSuperficie))
            .ToList();
    }
}
