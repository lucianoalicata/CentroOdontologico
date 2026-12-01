import { useConsulta } from '../comun/useConsulta'
import { panelesRepository } from '../../infrastructure/paneles/panelesRepository'

/** Caso de uso: panel de inicio de la recepción (operación del día). */
export function usePanelRecepcion() {
  const consulta = useConsulta(() => panelesRepository.obtenerRecepcion(), [])
  return { ...consulta, panel: consulta.datos }
}

/** Caso de uso: panel de inicio del odontólogo de la sesión. */
export function usePanelOdontologo() {
  const consulta = useConsulta(() => panelesRepository.obtenerOdontologo(), [])
  return { ...consulta, panel: consulta.datos }
}

/** Caso de uso: indicadores de un mes (administrador). */
export function useIndicadores(anio: number, mes: number) {
  const consulta = useConsulta(() => panelesRepository.obtenerIndicadores(anio, mes), [anio, mes])
  return { ...consulta, indicadores: consulta.datos }
}
