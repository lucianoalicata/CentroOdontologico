using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Dominio.Identidad;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Persistencia;

/// <summary>
/// Crea el primer administrador de una instalación nueva (cualquier entorno), a partir de la
/// configuración <c>AdministradorInicial</c> (Nombre, Apellido, Email y Password). Solo actúa si
/// no existe ningún administrador; después, el resto del personal se da de alta desde Administración.
/// La contraseña cumple la política y conviene cambiarla después del primer ingreso.
/// </summary>
public static class AdministradorInicialSeeder
{
    public sealed record Datos(string? Nombre, string? Apellido, string? Email, string? Password);

    /// <returns>True si creó el administrador.</returns>
    public static async Task<bool> SeedAsync(
        ClinicaDbContext db, IPasswordHasher hasher, Datos datos, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(datos.Email) || string.IsNullOrWhiteSpace(datos.Password))
            return false;

        var hayAdministrador = await db.Usuarios.IgnoreQueryFilters()
            .AnyAsync(u => u.Roles.Any(r => r.Rol == RolUsuario.Administrador), ct);
        if (hayAdministrador)
            return false;

        var password = PoliticaContrasena.Validar(datos.Password);
        var admin = new Usuario(
            string.IsNullOrWhiteSpace(datos.Nombre) ? "Administrador" : datos.Nombre,
            string.IsNullOrWhiteSpace(datos.Apellido) ? "SIGO" : datos.Apellido,
            datos.Email,
            hasher.Hashear(password),
            RolUsuario.Administrador);
        if (await db.Usuarios.IgnoreQueryFilters().AnyAsync(u => u.Email == admin.Email, ct))
            return false; // El email ya es de otra cuenta: no se toma ni se modifica.

        db.Usuarios.Add(admin);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
