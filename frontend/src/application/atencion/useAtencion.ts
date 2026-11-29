import { useCallback, useEffect, useState } from 'react'
import type { TurnoAgendaItemDto } from '../../domain/turnos/types'
import { parsearError } from '../../infrastructure/http/errorParser'
import { turnosRepository } from '../../infrastructure/turnos/turnosRepository'
import { avisarError, avisarExito } from '../../shared/utils/avisos'

/**
 * Caso de uso: atención de un turno. Carga el turno (con su paciente vinculado)
 * y permite finalizarlo. La historia clínica y el odontograma se cargan con sus
 * propios casos de uso a partir del paciente del turno.
 */
export function useAtencion(turnoId: number) {
  const idValido = Number.isInteger(turnoId) && turnoId > 0
  const [item, setItem] = useState<TurnoAgendaItemDto | null>(null)
  const [cargando, setCargando] = useState(idValido)
  const [error, setError] = useState<string | null>(null)
  const [finalizando, setFinalizando] = useState(false)

  useEffect(() => {
    if (!idValido) return
    let activo = true

    async function cargar() {
      setCargando(true)
      setError(null)
      try {
        const datos = await turnosRepository.obtener(turnoId)
        if (activo) setItem(datos)
      } catch (err) {
        if (activo) setError(parsearError(err))
      } finally {
        if (activo) setCargando(false)
      }
    }

    void cargar()
    return () => {
      activo = false
    }
  }, [turnoId, idValido])

  /** Finaliza el turno en curso; devuelve true si se pudo. */
  const finalizar = useCallback(async (): Promise<boolean> => {
    setFinalizando(true)
    try {
      const turno = await turnosRepository.finalizar(turnoId)
      setItem((actual) => (actual ? { ...actual, turno } : actual))
      avisarExito('La atención quedó finalizada.')
      return true
    } catch (err) {
      avisarError(err)
      return false
    } finally {
      setFinalizando(false)
    }
  }, [turnoId])

  return {
    item,
    cargando,
    error: idValido ? error : 'El turno indicado no es válido.',
    finalizando,
    finalizar,
  }
}
