import type { MedioPago } from '../pagos/types'
import type { EstadoTurno, TipoTurno } from '../turnos/types'

/** Turno del día en un panel, sin datos clínicos. */
export interface TurnoPanelDto {
  turnoId: number
  horaInicio: string | null
  estado: EstadoTurno
  tipo: TipoTurno
  pacienteId: number | null
  paciente: string
  odontologoId: number
  odontologo: string
  motivo: string | null
  /** Hora en que se registró la llegada del paciente, si ya llegó. */
  horaLlegada?: string | null
}

export interface ResumenProfesionalDto {
  odontologoId: number
  odontologo: string
  total: number
  pendientes: number
  enCurso: number
  finalizados: number
  ausentes: number
  cancelados: number
}

export interface CobrosDelDiaDto {
  cantidad: number
  total: number
  porMedio: { medio: MedioPago; cantidad: number; total: number }[]
}

export interface PanelRecepcionDto {
  fecha: string
  profesionales: ResumenProfesionalDto[]
  proximasLlegadas: TurnoPanelDto[]
  pendientesFacturar: number
  diasPendientesFacturar: number
  cobros: CobrosDelDiaDto
  /** Pacientes que ya llegaron y esperan ser atendidos. */
  enEspera: number
}

export interface PanelOdontologoDto {
  fecha: string
  agenda: TurnoPanelDto[]
  pacientesRecientes: { pacienteId: number; paciente: string; ultimaAtencion: string }[]
  alertas: { pacienteId: number; paciente: string; horaInicio: string | null; alertas: string }[]
}

/** Totales del día sumando todos los profesionales. */
export function totalesDelDia(profesionales: ResumenProfesionalDto[]): {
  total: number
  activos: number
  atendidos: number
} {
  return profesionales.reduce(
    (acc, p) => ({
      total: acc.total + p.total - p.cancelados,
      activos: acc.activos + p.pendientes + p.enCurso,
      atendidos: acc.atendidos + p.finalizados,
    }),
    { total: 0, activos: 0, atendidos: 0 },
  )
}

/** Turnos de la agenda que todavía se esperan o están en atención. */
export function pendientesDeAtender(agenda: TurnoPanelDto[]): number {
  return agenda.filter((t) => t.estado === 'Pendiente' || t.estado === 'EnCurso').length
}

/** Indicadores de un mes (GET /api/paneles/indicadores). */
export interface IndicadoresMesDto {
  anio: number
  mes: number
  atendidos: number
  ausentes: number
  cancelados: number
  porcentajeAusentismo: number
  facturado: { total: number; obrasSociales: number; pacientes: number }
  cobrado: number
  cobradoPorMedio: { medio: MedioPago; cantidad: number; total: number }[]
  porProfesional: {
    odontologoId: number
    odontologo: string
    atendidos: number
    ausentes: number
    cancelados: number
    porcentajeAusentismo: number
  }[]
}

/** Período "YYYY-MM" de una fecha (por defecto, hoy). */
export function periodoDe(fecha: Date = new Date()): string {
  return `${fecha.getFullYear()}-${String(fecha.getMonth() + 1).padStart(2, '0')}`
}

/** Año y mes de un período "YYYY-MM". */
export function leerPeriodo(periodo: string): { anio: number; mes: number } | null {
  const m = periodo.match(/^(\d{4})-(\d{2})$/)
  return m ? { anio: Number(m[1]), mes: Number(m[2]) } : null
}
