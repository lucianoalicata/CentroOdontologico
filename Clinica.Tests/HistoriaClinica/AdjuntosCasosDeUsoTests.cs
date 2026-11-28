using System;
using System.Collections.Generic;
using System.Text;
using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.HistoriaClinica.Dtos;
using Clinica.Aplicacion.HistoriaClinica.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.HistoriaClinica;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.HistoriaClinica;

public class AdjuntosCasosDeUsoTests
{
    private const int Paciente = 10;
    private const int Odontologo = 7;
    private const int UsuarioOdontologo = 70;

    private readonly FakeHistorias _historias = new();
    private readonly FakeAdjuntos _adjuntos = new();
    private readonly FakeAlmacenamiento _almacenamiento = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly int _entradaId;

    public AdjuntosCasosDeUsoTests()
    {
        var historia = _historias.Sembrar(Paciente);
        _entradaId = _historias.SembrarEntrada(historia, Odontologo).Id;
    }

    private AdjuntarArchivoUseCase Adjuntar(FakeUsuarioActual usuario, IUnitOfWork? uow = null) =>
        new(_historias, _adjuntos, _almacenamiento, usuario, uow ?? _uow);

    private ListarAdjuntosUseCase Listar(FakeUsuarioActual usuario) =>
        new(_historias, _adjuntos, usuario);

    private DescargarAdjuntoUseCase Descargar(FakeUsuarioActual usuario) =>
        new(_adjuntos, _almacenamiento, usuario);

    private static FakeUsuarioActual Odonto() => FakeUsuarioActual.Odontologo(Odontologo, UsuarioOdontologo);

    private AdjuntarArchivoDto Pdf() => new(_entradaId, "radiografia.pdf", "application/pdf", 3);

    private static MemoryStream Contenido() => new(new byte[] { 1, 2, 3 });

    private ArchivoAdjunto SembrarAdjunto(string clave = "clave-x.pdf", int? entradaId = null) =>
        _adjuntos.Sembrar(new ArchivoAdjunto(
            entradaId ?? _entradaId, "estudio.pdf", "application/pdf", 3, clave, UsuarioOdontologo));

    // ---------- Adjuntar: caso feliz ----------

    [Fact]
    public async Task Adjuntar_CuandoElOdontologoSubeUnPdf_EntoncesGuardaElArchivoYRegistraLosMetadatos()
    {
        var resultado = await Adjuntar(Odonto()).EjecutarAsync(Pdf(), Contenido());

        Assert.Equal("radiografia.pdf", resultado.NombreOriginal);
        Assert.Equal("application/pdf", resultado.TipoContenido);
        Assert.Equal(TipoAdjunto.Documento, resultado.Tipo);
        Assert.Equal(3, resultado.TamanoBytes);
        Assert.Equal(_entradaId, resultado.EntradaHistoriaClinicaId);
        Assert.Equal(UsuarioOdontologo, resultado.SubidoPorUsuarioId);

        var guardado = Assert.Single(_adjuntos.Lista);
        Assert.Contains(guardado.ClaveAlmacenamiento, _almacenamiento.Archivos.Keys);
        Assert.Equal(new byte[] { 1, 2, 3 }, _almacenamiento.Archivos[guardado.ClaveAlmacenamiento]);
        Assert.Equal(1, _uow.Guardados);
    }

    [Theory]
    [InlineData("rx.png", "image/png")]
    [InlineData("rx.jpg", "image/jpeg")]
    [InlineData("rx.jpeg", "image/jpeg")]
    public async Task Adjuntar_CuandoEsUnaImagen_EntoncesLoClasificaComoImagen(string nombre, string tipoContenido)
    {
        var dto = new AdjuntarArchivoDto(_entradaId, nombre, tipoContenido, 3);

        var resultado = await Adjuntar(Odonto()).EjecutarAsync(dto, Contenido());

        Assert.Equal(TipoAdjunto.Imagen, resultado.Tipo);
    }

    [Fact]
    public async Task Adjuntar_CuandoElNombreTraeUnaRuta_EntoncesGuardaSoloElNombreDelArchivo()
    {
        var dto = new AdjuntarArchivoDto(_entradaId, @"C:\fotos\rx.pdf", "application/pdf", 3);

        var resultado = await Adjuntar(Odonto()).EjecutarAsync(dto, Contenido());

        Assert.Equal("rx.pdf", resultado.NombreOriginal);
    }

    // ---------- Adjuntar: validaciones (no se escribe nada) ----------

    [Fact]
    public async Task Adjuntar_CuandoElFormatoNoEstaPermitido_EntoncesLanzaDomainExceptionYNoEscribe()
    {
        var dto = new AdjuntarArchivoDto(_entradaId, "programa.exe", "application/octet-stream", 3);

        await Assert.ThrowsAsync<DomainException>(() => Adjuntar(Odonto()).EjecutarAsync(dto, Contenido()));
        Assert.Empty(_almacenamiento.Archivos);
        Assert.Empty(_adjuntos.Lista);
    }

    [Fact]
    public async Task Adjuntar_CuandoSuperaElTamanoMaximo_EntoncesLanzaDomainExceptionYNoEscribe()
    {
        var dto = new AdjuntarArchivoDto(
            _entradaId, "grande.pdf", "application/pdf", ArchivoAdjunto.TamanoMaximoBytes + 1);

        await Assert.ThrowsAsync<DomainException>(() => Adjuntar(Odonto()).EjecutarAsync(dto, Contenido()));
        Assert.Empty(_almacenamiento.Archivos);
    }

    [Fact]
    public async Task Adjuntar_CuandoElTipoDeContenidoNoCoincideConLaExtension_EntoncesLanzaDomainException()
    {
        var dto = new AdjuntarArchivoDto(_entradaId, "rx.pdf", "image/png", 3);

        await Assert.ThrowsAsync<DomainException>(() => Adjuntar(Odonto()).EjecutarAsync(dto, Contenido()));
        Assert.Empty(_almacenamiento.Archivos);
    }

    [Fact]
    public async Task Adjuntar_CuandoLaEntradaNoExiste_EntoncesLanzaNoEncontradoYNoEscribe()
    {
        var dto = new AdjuntarArchivoDto(999, "rx.pdf", "application/pdf", 3);

        await Assert.ThrowsAsync<NoEncontradoException>(() => Adjuntar(Odonto()).EjecutarAsync(dto, Contenido()));
        Assert.Empty(_almacenamiento.Archivos);
    }

    // ---------- Adjuntar: permisos y fallas ----------

    [Fact]
    public async Task Adjuntar_CuandoEsSecretaria_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Adjuntar(FakeUsuarioActual.Secretaria()).EjecutarAsync(Pdf(), Contenido()));
        Assert.Empty(_almacenamiento.Archivos);
    }

    [Fact]
    public async Task Adjuntar_CuandoEsAdministrador_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Adjuntar(FakeUsuarioActual.Administrador()).EjecutarAsync(Pdf(), Contenido()));
    }

    [Fact]
    public async Task Adjuntar_CuandoFallaElGuardadoEnLaBase_EntoncesBorraElArchivoYRelanzaElError()
    {
        var caso = Adjuntar(Odonto(), new FakeUnitOfWorkQueFalla());

        await Assert.ThrowsAsync<InvalidOperationException>(() => caso.EjecutarAsync(Pdf(), Contenido()));

        Assert.Empty(_almacenamiento.Archivos);
        Assert.Single(_almacenamiento.Eliminados);
    }

    // ---------- Listar ----------

    [Fact]
    public async Task Listar_CuandoLaEntradaTieneAdjuntos_EntoncesDevuelveSoloLosDeEsaEntradaEnOrden()
    {
        var primero = SembrarAdjunto("clave-1.pdf");
        var segundo = SembrarAdjunto("clave-2.pdf");
        SembrarAdjunto("clave-3.pdf", entradaId: 999);

        var lista = await Listar(Odonto()).EjecutarAsync(_entradaId);

        Assert.Equal(new[] { primero.Id, segundo.Id }, lista.Select(a => a.Id).ToArray());
    }

    [Fact]
    public async Task Listar_CuandoEsAdministrador_EntoncesPuedeConsultar()
    {
        SembrarAdjunto();

        var lista = await Listar(FakeUsuarioActual.Administrador()).EjecutarAsync(_entradaId);

        Assert.Single(lista);
    }

    [Fact]
    public async Task Listar_CuandoLaEntradaNoExiste_EntoncesLanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => Listar(Odonto()).EjecutarAsync(999));
    }

    [Fact]
    public async Task Listar_CuandoEsSecretaria_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Listar(FakeUsuarioActual.Secretaria()).EjecutarAsync(_entradaId));
    }

    // ---------- Descargar ----------

    [Fact]
    public async Task Descargar_CuandoElAdjuntoExiste_EntoncesDevuelveElContenidoYLosMetadatos()
    {
        var clave = await _almacenamiento.GuardarAsync(new MemoryStream(new byte[] { 9, 8, 7 }), "estudio.pdf");
        var adjunto = SembrarAdjunto(clave);

        var resultado = await Descargar(Odonto()).EjecutarAsync(adjunto.Id);

        await using var contenido = resultado.Contenido;
        using var copia = new MemoryStream();
        await contenido.CopyToAsync(copia);

        Assert.Equal(new byte[] { 9, 8, 7 }, copia.ToArray());
        Assert.Equal("estudio.pdf", resultado.NombreOriginal);
        Assert.Equal("application/pdf", resultado.TipoContenido);
    }

    [Fact]
    public async Task Descargar_CuandoElAdjuntoNoExiste_EntoncesLanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => Descargar(Odonto()).EjecutarAsync(999));
    }

    [Fact]
    public async Task Descargar_CuandoElArchivoNoEstaEnElAlmacenamiento_EntoncesLanzaNoEncontrado()
    {
        var adjunto = SembrarAdjunto("clave-que-no-existe.pdf");

        await Assert.ThrowsAsync<NoEncontradoException>(() => Descargar(Odonto()).EjecutarAsync(adjunto.Id));
    }

    [Fact]
    public async Task Descargar_CuandoEsSecretaria_EntoncesLanzaAccesoDenegado()
    {
        var adjunto = SembrarAdjunto();

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Descargar(FakeUsuarioActual.Secretaria()).EjecutarAsync(adjunto.Id));
    }
}