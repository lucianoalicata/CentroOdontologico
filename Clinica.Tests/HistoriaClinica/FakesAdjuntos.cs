using System;
using System.Collections.Generic;
using System.Text;
using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.HistoriaClinica.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.HistoriaClinica;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.HistoriaClinica;

// Implementaciones falsas para las pruebas de los casos de uso de adjuntos.

internal class FakeAdjuntos : IArchivoAdjuntoRepository
{
    private int _siguienteId = 1;

    public List<ArchivoAdjunto> Lista { get; } = new();

    /// <summary>Agrega un adjunto ya existente (como si estuviera guardado), asignándole Id.</summary>
    public ArchivoAdjunto Sembrar(ArchivoAdjunto adjunto)
    {
        Lista.Add(AsignadorId.ConId(adjunto, _siguienteId++));
        return adjunto;
    }

    public Task AgregarAsync(ArchivoAdjunto adjunto, CancellationToken ct = default)
    {
        Sembrar(adjunto);
        return Task.CompletedTask;
    }

    public Task<ArchivoAdjunto?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(a => a.Id == id));

    public Task<IReadOnlyList<ArchivoAdjunto>> ListarPorEntradaAsync(int entradaId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ArchivoAdjunto>>(
            Lista.Where(a => a.EntradaHistoriaClinicaId == entradaId).OrderBy(a => a.Id).ToList());
}

internal class FakeAlmacenamiento : IAlmacenamientoArchivos
{
    private int _contador;

    public Dictionary<string, byte[]> Archivos { get; } = new();
    public List<string> Eliminados { get; } = new();

    public Task<string> GuardarAsync(Stream contenido, string nombreOriginal, CancellationToken ct = default)
    {
        using var copia = new MemoryStream();
        contenido.CopyTo(copia);

        var clave = $"clave-{++_contador}{Path.GetExtension(nombreOriginal)}";
        Archivos[clave] = copia.ToArray();
        return Task.FromResult(clave);
    }

    public Task<Stream> AbrirLecturaAsync(string clave, CancellationToken ct = default)
    {
        if (!Archivos.TryGetValue(clave, out var bytes))
            throw new NoEncontradoException("el archivo adjunto");

        return Task.FromResult<Stream>(new MemoryStream(bytes));
    }

    public Task EliminarAsync(string clave, CancellationToken ct = default)
    {
        Eliminados.Add(clave);
        Archivos.Remove(clave);
        return Task.CompletedTask;
    }
}

internal class FakeUnitOfWorkQueFalla : IUnitOfWork
{
    public Task<int> GuardarCambiosAsync(CancellationToken ct = default) =>
        throw new InvalidOperationException("Falla simulada al guardar.");
}