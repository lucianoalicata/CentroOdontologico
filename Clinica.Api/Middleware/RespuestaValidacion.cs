using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Clinica.Api.Middleware;

/// <summary>
/// Respuesta 400 cuando el cuerpo o los parámetros no se pueden leer (JSON mal formado,
/// un enum con un nombre inexistente, un campo obligatorio ausente). Reemplaza los mensajes
/// técnicos de ASP.NET Core, que nombran tipos internos, por mensajes en español que indican
/// el campo con problemas. Las reglas de negocio siguen en el dominio (DomainException).
/// </summary>
public static class RespuestaValidacion
{
    private const string SufijoObligatorio = "field is required.";

    public static IActionResult Crear(ActionContext contexto)
    {
        var parametrosDelCuerpo = contexto.ActionDescriptor.Parameters
            .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var hayErroresDeJson = contexto.ModelState.Keys.Any(k => k.StartsWith('$'));
        var errores = new Dictionary<string, string[]>();

        foreach (var (clave, entrada) in contexto.ModelState)
        {
            if (entrada.Errors.Count == 0)
                continue;

            // Si el JSON no se pudo leer, ASP.NET agrega además "el parámetro es obligatorio":
            // es una consecuencia del primer error y solo confunde.
            if (parametrosDelCuerpo.Contains(clave) && hayErroresDeJson)
                continue;

            var (campo, mensaje) = Traducir(clave, entrada, parametrosDelCuerpo.Contains(clave));
            errores[campo] = [mensaje];
        }

        var problema = new ValidationProblemDetails(errores)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Solicitud inválida",
            Detail = string.Join(" ", errores.Values.SelectMany(m => m))
        };

        return new BadRequestObjectResult(problema)
        {
            ContentTypes = { "application/problem+json" }
        };
    }

    private static (string Campo, string Mensaje) Traducir(string clave, ModelStateEntry entrada, bool esCuerpo)
    {
        if (esCuerpo)
            return ("cuerpo", "Falta el cuerpo de la solicitud o no tiene un formato JSON válido.");

        if (clave.StartsWith('$'))
        {
            var ruta = clave.TrimStart('$', '.');
            return ruta.Length == 0
                ? ("cuerpo", "El cuerpo de la solicitud no tiene un formato JSON válido.")
                : (ruta, $"El valor de '{ruta}' no es válido.");
        }

        var campo = clave.Length > 0 ? char.ToLowerInvariant(clave[0]) + clave[1..] : clave;
        var esObligatorio = entrada.Errors.Any(e => e.ErrorMessage.EndsWith(SufijoObligatorio, StringComparison.Ordinal));
        return esObligatorio
            ? (campo, $"El campo '{campo}' es obligatorio.")
            : (campo, $"El valor de '{campo}' no es válido.");
    }
}
