// Reglas puras de presentación y de flujo de los turnos.
// Reflejan las transiciones que valida la entidad Turno del backend.
import type { ValoresInicialesPaciente } from '../pacientes/types'
import type { EstadoTurno, TurnoAgendaItemDto, TurnoItemDto } from './types'

/** Etiqueta y color de cada estado. El color es el mismo en todas las pantallas (personal y portal). */
export const ETIQUETA_ESTADO: Record<EstadoTurno, { etiqueta: string; color: string }> = {
  Pendiente: { etiqueta: 'Pendiente', color: 'clinica' },
  EnCurso: { etiqueta: 'En atención', color: 'orange' },
  Finalizado: { etiqueta: 'Finalizado', color: 'green' },
  Ausente: { etiqueta: 'Ausente', color: 'gray' },
  Cancelado: { etiqueta: 'Cancelado', color: 'red' },
}

/** Solo se inicia un turno pendiente del día (el backend exige además paciente vinculado). */
export function puedeIniciarAtencion(item: TurnoAgendaItemDto, hoyIso: string): boolean {
  return item.turno.estado === 'Pendiente' && item.turno.fecha === hoyIso
}

/** Un turno en curso se puede retomar desde la agenda. */
export function puedeContinuarAtencion(item: TurnoAgendaItemDto): boolean {
  return item.turno.estado === 'EnCurso'
}

/** Un turno finalizado con ficha vinculada se puede revisar (la atención queda en modo lectura). */
export function puedeVerAtencion(item: TurnoAgendaItemDto): boolean {
  return item.turno.estado === 'Finalizado' && item.tieneFicha
}

/** Cancelar y marcar ausente solo se permiten sobre turnos pendientes. */
export function puedeGestionarEnRecepcion(estado: EstadoTurno): boolean {
  return estado === 'Pendiente'
}

/** La llegada se registra una vez, en un turno pendiente del día. */
export function puedeRegistrarLlegada(turno: TurnoItemDto, hoyIso: string): boolean {
  return turno.estado === 'Pendiente' && turno.fecha === hoyIso && !turno.horaLlegada
}

/** Se reprograma un turno programado pendiente con paciente (la API valida la franja nueva). */
export function puedeReprogramar(turno: TurnoItemDto): boolean {
  return turno.tipo === 'Programado' && turno.estado === 'Pendiente' && turno.pacienteId !== null
}

export function horarioTexto(turno: TurnoItemDto): string {
  if (turno.tipo === 'EntreTurno') {
    return `Entre-turno${turno.ordenEntreTurno ? ` #${turno.ordenEntreTurno}` : ''}`
  }
  return `${turno.horaInicio ?? '--:--'}${turno.horaFin ? ` - ${turno.horaFin}` : ''}`
}

/**
 * Datos provisorios del entre-turno para precargar "Crear ficha".
 * La última palabra del nombre se toma como apellido; el resto, como nombre.
 */
export function valoresInicialesDesdeTurno(turno: TurnoItemDto): ValoresInicialesPaciente {
  const partes = (turno.pacienteWalkInNombre ?? '').trim().split(/\s+/).filter(Boolean)
  const apellido = partes.length > 1 ? partes[partes.length - 1] : ''
  const nombre = (partes.length > 1 ? partes.slice(0, -1) : partes).join(' ')

  return {
    nombre,
    apellido,
    telefono: turno.pacienteWalkInTelefono ?? '',
    dni: turno.pacienteWalkInDni ?? '',
  }
}
