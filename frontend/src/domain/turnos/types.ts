// Tipos puros de dominio para el módulo de Turnos.

export type TipoTurno = 'Programado' | 'EntreTurno'

// Mismos valores que el enum EstadoTurno del backend (se serializa como texto).
export type EstadoTurno = 'Pendiente' | 'EnCurso' | 'Finalizado' | 'Ausente' | 'Cancelado'

export interface FranjaLibreDto {
  horaInicio: string // "HH:mm"
  horaFin: string // "HH:mm"
}

export interface CrearTurnoProgramadoDto {
  odontologoId: number
  pacienteId: number
  fecha: string // "YYYY-MM-DD"
  horaInicio: string // "HH:mm"
  motivo?: string | null
}

export interface CrearEntreTurnoDto {
  odontologoId: number
  fecha: string // "YYYY-MM-DD"
  horaInicio?: string | null // "HH:mm" (opcional)
  nombre?: string | null
  telefono?: string | null
  dni?: string | null
  motivo?: string | null
  pacienteId?: number | null
}

export interface TurnoItemDto {
  id: number
  tipo: TipoTurno
  estado: EstadoTurno
  odontologoId: number
  pacienteId: number | null
  fecha: string // "YYYY-MM-DD"
  horaInicio: string | null // "HH:mm"
  horaFin: string | null // "HH:mm"
  ordenEntreTurno: number | null
  pacienteWalkInNombre: string | null
  pacienteWalkInTelefono: string | null
  pacienteWalkInDni: string | null
  motivo: string | null
  origen?: string | null
  motivoCancelacion: string | null
  /** Hora (en la clínica) en que la recepción registró la llegada. */
  horaLlegada?: string | null
  /** Turno del que proviene, si se creó al reprogramar otro. */
  turnoOriginalId?: number | null
  /** Turno que reemplaza a este, si se reprogramó. */
  reprogramadoATurnoId?: number | null
}

/** Cuerpo de POST /api/turnos/{id}/reprogramar. */
export interface ReprogramarTurnoDto {
  fecha: string
  horaInicio: string
  motivo?: string | null
}

export interface TurnoAgendaItemDto {
  turno: TurnoItemDto
  nombrePaciente: string
  tieneFicha: boolean
}

export interface AgendaDiaDto {
  odontologoId: number
  fecha: string // "YYYY-MM-DD"
  turnos: TurnoAgendaItemDto[]
}
