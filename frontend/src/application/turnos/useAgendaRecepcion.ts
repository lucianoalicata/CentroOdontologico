import { useCallback, useEffect, useMemo, useState } from 'react'
import { turnosRepository } from '../../infrastructure/turnos/turnosRepository'
import { avisarError } from '../../shared/utils/avisos'
import type {
  AgendaDiaDto,
  TurnoAgendaItemDto,
} from '../../domain/turnos/types'

export interface UseAgendaRecepcionParams {
  odontologoId: number | null
  fecha: string // "YYYY-MM-DD"
  incluirCancelados?: boolean
}

export function useAgendaRecepcion({
  odontologoId,
  fecha,
  incluirCancelados = false,
}: UseAgendaRecepcionParams) {
  const [agenda, setAgenda] = useState<AgendaDiaDto | null>(null)
  const [cargando, setCargando] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [accionandoTurnoId, setAccionandoTurnoId] = useState<number | null>(null)

  const cargarAgenda = useCallback(async () => {
    if (!odontologoId || !fecha) {
      setAgenda(null)
      setError(null)
      return
    }

    setCargando(true)
    setError(null)
    try {
      const data = await turnosRepository.obtenerAgenda(
        odontologoId,
        fecha,
        incluirCancelados,
      )
      setAgenda(data)
    } catch (err) {
      avisarError(err)
      const mensaje =
        err instanceof Error ? err.message : 'No se pudo cargar la agenda del día.'
      setError(mensaje)
    } finally {
      setCargando(false)
    }
  }, [odontologoId, fecha, incluirCancelados])

  useEffect(() => {
    void cargarAgenda()
  }, [cargarAgenda])

  const turnosProgramados = useMemo<TurnoAgendaItemDto[]>(
    () => (agenda?.turnos ?? []).filter((item) => item.turno.tipo === 'Programado'),
    [agenda],
  )

  const entreTurnos = useMemo<TurnoAgendaItemDto[]>(
    () => (agenda?.turnos ?? []).filter((item) => item.turno.tipo === 'EntreTurno'),
    [agenda],
  )

  const cancelarTurno = useCallback(
    async (turnoId: number, motivo: string) => {
      const motivoLimpio = motivo.trim()
      if (!motivoLimpio) {
        const msg = 'Debés indicar un motivo para cancelar el turno.'
        avisarError(msg)
        throw new Error(msg)
      }

      setAccionandoTurnoId(turnoId)
      try {
        await turnosRepository.cancelarTurno(turnoId, motivoLimpio)
        await cargarAgenda()
      } catch (err) {
        avisarError(err)
        throw err
      } finally {
        setAccionandoTurnoId(null)
      }
    },
    [cargarAgenda],
  )

  const marcarAusente = useCallback(
    async (turnoId: number) => {
      setAccionandoTurnoId(turnoId)
      try {
        await turnosRepository.marcarAusente(turnoId)
        await cargarAgenda()
      } catch (err) {
        avisarError(err)
        throw err
      } finally {
        setAccionandoTurnoId(null)
      }
    },
    [cargarAgenda],
  )

  return {
    agenda,
    turnos: agenda?.turnos ?? [],
    turnosProgramados,
    entreTurnos,
    cargando,
    error,
    accionandoTurnoId,
    recargar: cargarAgenda,
    cancelarTurno,
    marcarAusente,
  }
}