// Tipos del portal del paciente. Reflejan los DTOs de /api/portal (PortalTurnosDtos.cs y PagosDtos.cs).
import type { CuentaCorrienteDto } from '../pagos/types'
import type { EstadoTurno, FranjaLibreDto, TipoTurno } from '../turnos/types'

export interface ProfesionalDto {
  id: number
  nombre: string
  apellido: string
  matricula: string
  especialidad: string
}

export interface DiaDisponibleDto {
  fecha: string // YYYY-MM-DD
  franjas: FranjaLibreDto[]
}

export interface TurnoPacienteDto {
  id: number
  tipo: TipoTurno
  estado: EstadoTurno
  fecha: string // YYYY-MM-DD
  horaInicio: string | null
  horaFin: string | null
  odontologoId: number
  odontologo: string
  especialidad: string
  motivo: string | null
  esProximo: boolean
  /** Lo decide la API: pendiente y con al menos 24 horas de anticipación. */
  puedeCancelar: boolean
}

export interface ReservarTurnoDto {
  odontologoId: number
  fecha: string
  horaInicio: string
  motivo: string | null
}

export interface CuentaPacienteDto {
  cuenta: CuentaCorrienteDto
  pagoEnLineaDisponible: boolean
}
