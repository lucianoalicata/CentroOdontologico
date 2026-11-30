// Historial de turnos para el personal (GET /api/turnos/historial). Sin datos clínicos.
import type { MedioPago } from '../pagos/types'
import type { EstadoTurno, TipoTurno } from './types'

export type FiltroCobertura = 'Particular' | 'ObraSocial' | 'SinFacturar'

export interface FiltroHistorial {
  desde: string // YYYY-MM-DD
  hasta: string
  odontologoId: number | null
  paciente: string
  estado: EstadoTurno | null
  cobertura: FiltroCobertura | null
  obraSocialId: number | null
  pageIndex: number
}

export interface TurnoHistorialDto {
  turnoId: number
  fecha: string
  horaInicio: string | null
  horaFin: string | null
  tipo: TipoTurno
  estado: EstadoTurno
  pacienteId: number | null
  paciente: string
  dni: string | null
  odontologoId: number
  odontologo: string
  motivo: string | null
  tieneAtencion: boolean
  facturado: boolean
  /** "Particular", el nombre de la obra social o null si no se facturó. */
  cobertura: string | null
  montoPaciente: number
  saldo: number
}

export interface CargoTurnoDto {
  cargoId: number
  concepto: string
  cobertura: string
  total: number
  montoObraSocial: number
  montoPaciente: number
  pagado: number
  saldo: number
  anulado: boolean
  pagos: { fecha: string; medio: MedioPago; monto: number }[]
}

export interface TurnoDetalleAdministrativoDto {
  turno: TurnoHistorialDto
  prestaciones: { codigo: string; titulo: string; cantidad: number; piezaDental: number | null }[]
  cargos: CargoTurnoDto[]
}

/** Tope del rango que acepta la API. */
export const MAXIMO_DIAS_HISTORIAL = 92

/** Filtro inicial: turnos finalizados de los últimos 30 días. */
export function filtroInicial(hoy: string, desde: string): FiltroHistorial {
  return {
    desde,
    hasta: hoy,
    odontologoId: null,
    paciente: '',
    estado: 'Finalizado',
    cobertura: null,
    obraSocialId: null,
    pageIndex: 1,
  }
}

/** Estado de facturación del turno para mostrar en la tabla. */
export function facturacionTurno(
  t: Pick<TurnoHistorialDto, 'facturado' | 'tieneAtencion' | 'cobertura' | 'saldo'>,
): {
  etiqueta: string
  color: string
} {
  if (!t.facturado) {
    return t.tieneAtencion
      ? { etiqueta: 'Sin facturar', color: 'orange' }
      : { etiqueta: 'Sin atención registrada', color: 'gray' }
  }
  if (t.saldo > 0) return { etiqueta: `${t.cobertura} · con saldo`, color: 'yellow' }
  return { etiqueta: `${t.cobertura} · saldado`, color: 'clinica' }
}

export interface AccionesTurnoHistorial {
  /** El odontólogo abre su atención en modo consulta. */
  verAtencion: boolean
  /** Detalle administrativo (prestaciones, cargos y pagos). */
  verDetalle: boolean
  /** Ir a la cuenta del paciente para facturar o cobrar. */
  irACuenta: boolean
}

/**
 * Acciones de cada fila según el rol. El odontólogo revisa la atención; la secretaría y el
 * administrador ven el detalle administrativo y van a la cuenta para facturar o cobrar.
 */
export function accionesTurnoHistorial(
  t: Pick<TurnoHistorialDto, 'pacienteId' | 'tieneAtencion' | 'estado'>,
  roles: { esOdontologo: boolean; gestionaCobros: boolean },
): AccionesTurnoHistorial {
  const conFicha = t.pacienteId !== null
  return {
    verAtencion:
      roles.esOdontologo && conFicha && t.estado !== 'Pendiente' && t.estado !== 'Cancelado',
    verDetalle: true,
    irACuenta: roles.gestionaCobros && conFicha,
  }
}
