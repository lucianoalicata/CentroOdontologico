import { useConsulta } from '../comun/useConsulta'
import { odontogramaRepository } from '../../infrastructure/odontograma/odontogramaRepository'
import type { TipoOdontogramaApi } from '../../domain/odontograma/types'

/**
 * Caso de uso: ver el odontograma de un paciente tal como quedó al final de un día pasado
 * (por ejemplo, el de una atención anterior). Es de solo lectura.
 */
export function useOdontogramaEnFecha(
  pacienteId: number,
  tipo: TipoOdontogramaApi,
  fecha: string | null,
) {
  const consulta = useConsulta(
    () =>
      fecha
        ? odontogramaRepository.obtenerOdontograma(pacienteId, tipo, fecha)
        : Promise.resolve(null),
    [pacienteId, tipo, fecha],
  )
  return { ...consulta, odontograma: consulta.datos }
}

/** Historial de una pieza del paciente (vista del profesional); sin pieza seleccionada no consulta. */
export function useHistorialPieza(pacienteId: number, pieza: number | null) {
  const consulta = useConsulta(
    () =>
      pieza === null
        ? Promise.resolve([])
        : odontogramaRepository.obtenerHistorialPieza(pacienteId, pieza),
    [pacienteId, pieza],
  )
  return { ...consulta, historial: consulta.datos ?? [] }
}
