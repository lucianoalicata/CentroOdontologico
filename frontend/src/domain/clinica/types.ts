/** Datos institucionales de la clínica (GET /api/clinica). */
export interface DatosClinicaDto {
  nombre: string
  telefono: string | null
  direccion: string | null
  email: string | null
  cuit: string | null
}

/** Mientras se cargan (o si fallan), los documentos usan el nombre genérico. */
export const DATOS_CLINICA_PREDETERMINADOS: DatosClinicaDto = {
  nombre: 'Centro Odontológico',
  telefono: null,
  direccion: null,
  email: null,
  cuit: null,
}

/** Línea de contacto para el encabezado de documentos: dirección, teléfono, email y CUIT. */
export function lineaContacto(datos: DatosClinicaDto): string {
  return [
    datos.direccion,
    datos.telefono ? `Tel. ${datos.telefono}` : null,
    datos.email,
    datos.cuit ? `CUIT ${datos.cuit}` : null,
  ]
    .filter(Boolean)
    .join(' · ')
}
