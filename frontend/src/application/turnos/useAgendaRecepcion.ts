import { useCallback, useEffect, useMemo, useState } from 'react'
import { turnosRepository } from '../../infrastructure/turnos/turnosRepository'
import { avisarError, avisarExito } from '../../shared/utils/avisos'
import type {
  AgendaDiaDto,
  ReprogramarTurnoDto,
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

  const recargar = useCallback(async () => {
    if (!odontologoId || !fecha) {
      setAgenda(null)
      setError(null)
      return
    }

    setCargando(true)
    setError(null)
    try {
      const data = await turnosRepository.obtenerAgenda(odontologoId, fecha, incluirCancelados)
      setAgenda(data)
    } catch (err) {
      avisarError(err)
      const mensaje = err instanceof Error ? err.message : 'No se pudo cargar la agenda del día.'
      setError(mensaje)
    } finally {
      setCargando(false)
    }
  }, [odontologoId, fecha, incluirCancelados])

  useEffect(() => {
    let activo = true

    if (!odontologoId || !fecha) {
      Promise.resolve().then(() => {
        if (!activo) return
        setAgenda(null)
        setError(null)
      })
      return () => {
        activo = false
      }
    }

    Promise.resolve().then(() => {
      if (!activo) return
      setCargando(true)
      setError(null)
    })

    turnosRepository
      .obtenerAgenda(odontologoId, fecha, incluirCancelados)
      .then((data) => {
        if (!activo) return
        setAgenda(data)
      })
      .catch((err) => {
        if (!activo) return
        avisarError(err)
        const mensaje = err instanceof Error ? err.message : 'No se pudo cargar la agenda del día.'
        setError(mensaje)
      })
      .finally(() => {
        if (activo) setCargando(false)
      })

    return () => {
      activo = false
    }
  }, [odontologoId, fecha, incluirCancelados])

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
        await recargar()
      } catch (err) {
        avisarError(err)
        throw err
      } finally {
        setAccionandoTurnoId(null)
      }
    },
    [recargar],
  )

  const marcarAusente = useCallback(
    async (turnoId: number) => {
      setAccionandoTurnoId(turnoId)
      try {
        await turnosRepository.marcarAusente(turnoId)
        await recargar()
      } catch (err) {
        avisarError(err)
        throw err
      } finally {
        setAccionandoTurnoId(null)
      }
    },
    [recargar],
  )

  const registrarLlegada = useCallback(
    async (turnoId: number) => {
      setAccionandoTurnoId(turnoId)
      try {
        await turnosRepository.registrarLlegada(turnoId)
        await recargar()
      } catch (err) {
        avisarError(err)
      } finally {
        setAccionandoTurnoId(null)
      }
    },
    [recargar],
  )

  /** Devuelve true si se reprogramó; el error lo informa la API (franja ocupada, etc.). */
  const reprogramar = useCallback(
    async (turnoId: number, dto: ReprogramarTurnoDto): Promise<boolean> => {
      setAccionandoTurnoId(turnoId)
      try {
        await turnosRepository.reprogramar(turnoId, dto)
        avisarExito('El turno quedó reprogramado.')
        await recargar()
        return true
      } catch (err) {
        avisarError(err, 'No se pudo reprogramar')
        return false
      } finally {
        setAccionandoTurnoId(null)
      }
    },
    [recargar],
  )

  return {
    agenda,
    registrarLlegada,
    reprogramar,
    turnos: agenda?.turnos ?? [],
    turnosProgramados,
    entreTurnos,
    cargando,
    error,
    accionandoTurnoId,
    recargar,
    cancelarTurno,
    marcarAusente,
  }
}
