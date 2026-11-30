// Tipos puros de dominio para la historia clínica del paciente.
// Reflejan los DTOs de la API (HistoriaClinicaDtos.cs). Las fechas llegan en UTC.

export interface PrestacionRealizadaDto {
  id: number
  codigo: string
  titulo: string
  precioUnitario: number
  cantidad: number
  subtotal: number
  piezaDental: number | null
  mesesGarantia: number | null
}

export interface EntradaHistoriaClinicaDto {
  id: number
  historiaClinicaId: number
  odontologoId: number
  comentario: string | null
  corrigeEntradaId: number | null
  /** Otra entrada posterior la corrige. */
  fueCorregida: boolean
  fechaCreacion: string // ISO UTC
  prestaciones: PrestacionRealizadaDto[]
  /** Turno en el que se registró la atención, si se cargó desde un turno. */
  turnoId: number | null
  /** Nombre del profesional ("Apellido, Nombre"). */
  odontologo: string | null
  /** Entrada que corrige a esta, si fue corregida. */
  corregidaPorEntradaId: number | null
  /** Lo decide la API: el autor puede corregir la última versión de su entrada. */
  puedeCorregir: boolean
}

export interface HistoriaClinicaDto {
  id: number
  pacienteId: number
  alertasMedicas: string | null
}

export interface RegistrarPrestacionDto {
  prestacionId: number
  cantidad: number
  piezaDental: number | null
  mesesGarantia: number | null
}

/** El paciente viaja en la ruta; la API ignora el pacienteId del cuerpo. */
export interface RegistrarEntradaDto {
  comentario: string | null
  corrigeEntradaId: number | null
  prestaciones: RegistrarPrestacionDto[]
  turnoId?: number | null
}

export interface ActualizarAlertasDto {
  alertasMedicas: string | null
}

// Deben coincidir con las reglas del dominio
export const LONGITUD_MAXIMA_COMENTARIO = 2000
export const LONGITUD_MAXIMA_ALERTAS = 1000

/** Pieza dental en notación FDI: 11-48 permanentes y 51-85 temporales. */
export function esPiezaFdiValida(pieza: number): boolean {
  if (!Number.isInteger(pieza)) return false
  const cuadrante = Math.floor(pieza / 10)
  const diente = pieza % 10
  if (cuadrante >= 1 && cuadrante <= 4) return diente >= 1 && diente <= 8
  if (cuadrante >= 5 && cuadrante <= 8) return diente >= 1 && diente <= 5
  return false
}
