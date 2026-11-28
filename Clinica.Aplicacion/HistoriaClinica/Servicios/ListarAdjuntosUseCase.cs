using System;
using System.Collections.Generic;
using System.Text;
using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.HistoriaClinica.Dtos;
using Clinica.Aplicacion.Identidad;
using Clinica.Dominio.Comun;
using Clinica.Dominio.HistoriaClinica;

namespace Clinica.Aplicacion.HistoriaClinica.Servicios;

/// <summary>
/// Lista los adjuntos de una entrada, del más antiguo al más reciente.
/// Pueden usarlo el odontólogo y el administrador.
/// </summary>
public class ListarAdjuntosUseCase
{
    private readonly IHistoriaClinicaRepository _historias;
    private readonly IArchivoAdjuntoRepository _adjuntos;
    private readonly IUsuarioActual _usuario;

    public ListarAdjuntosUseCase(
        IHistoriaClinicaRepository historias,
        IArchivoAdjuntoRepository adjuntos,
        IUsuarioActual usuario)
    {
        _historias = historias;
        _adjuntos = adjuntos;
        _usuario = usuario;
    }

    public async Task<IReadOnlyList<AdjuntoDto>> EjecutarAsync(int entradaId, CancellationToken ct = default)
    {
        PermisosHistoriaClinica.ExigirConsulta(_usuario);
        Guard.IdValido(entradaId, "Entrada de historia clínica");

        if (await _historias.ObtenerEntradaPorIdAsync(entradaId, ct) is null)
            throw new NoEncontradoException("la entrada de la historia clínica");

        var lista = await _adjuntos.ListarPorEntradaAsync(entradaId, ct);
        return lista.Select(AdjuntoMapeo.ADto).ToList();
    }
}