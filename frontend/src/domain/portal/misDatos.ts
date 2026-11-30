/** Datos de la cuenta del paciente (GET /api/portal/mis-datos). */
export interface MisDatosDto {
  nombre: string
  apellido: string
  dni: string
  fechaNacimiento: string
  domicilio: string | null
  telefono: string
  email: string
}

export interface ActualizarContactoDto {
  telefono: string
  email: string
  /** Obligatoria solo si cambia el email. */
  passwordActual?: string | null
}

export interface CambiarContrasenaDto {
  passwordActual: string
  passwordNueva: string
}

/**
 * True si el email escrito es otro que el actual: en ese caso la API pide la contraseña.
 * Compara como lo guarda el dominio (sin espacios y en minúsculas).
 */
export function cambiaElEmail(actual: string, escrito: string): boolean {
  return actual.trim().toLowerCase() !== escrito.trim().toLowerCase()
}

/** Mensaje si la confirmación no coincide con la contraseña nueva (comprobación de formulario). */
export function errorConfirmacion(nueva: string, confirmacion: string): string | null {
  return confirmacion.length > 0 && nueva !== confirmacion
    ? 'La confirmación no coincide con la contraseña nueva.'
    : null
}
