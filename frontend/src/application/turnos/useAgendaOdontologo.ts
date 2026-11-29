import { useCallback, useEffect, useState } from 'react'
import { useAuth } from '../../auth/useAuth'
import type { TurnoAgendaItemDto } from '../../domain/turnos/types'
import { parsearError } from '../../infrastructure/http/errorParser'
import { turnosRepository } from '../../infrastructure/turnos/turnosRepository'

export function obtenerFechaHoyIso(): string {
  const ahora = new Date()
  const offsetMs = ahora.getTimezoneOffset() * 60_000
  return new Date(ahora.getTime() - offsetMs).toISOString().slice(0, 10)
}

/**
 * Caso de uso: agenda del día del odontólogo logueado e inicio de la atención.
 * Si el turno no tiene ficha vinculada, queda pendiente para vincular o crear una
 * (el backend rechaza iniciar sin paciente).
 */
export function useAgendaOdontologo() {
  const { usuario } = useAuth()
  const odontologoId = usuario?.odontologoId ?? null

  const [fechaIso, setFechaIso] = useState<string>(() => obtenerFechaHoyIso())
  const [turnos, setTurnos] = useState<TurnoAgendaItemDto[]>([])
  const [cargando, setCargando] = useState(odontologoId !== null)
  const [error, setError] = useState<string | null>(null)
  const [procesandoTurnoId, setProcesandoTurnoId] = useState<number | null>(null)
  const [turnoPendienteFicha, setTurnoPendienteFicha] = useState<TurnoAgendaItemDto | null>(null)
  const [recarga, setRecarga] = useState(0)

  useEffect(() => {
    if (odontologoId === null) return
    let activo = true

    async function cargar(id: number) {
      setCargando(true)
      setError(null)
      try {
        const agenda = await turnosRepository.obtenerAgenda(id, fechaIso)
        if (activo) setTurnos(agenda.turnos)
      } catch (err) {
        if (activo) setError(parsearError(err))
      } finally {
        if (activo) setCargando(false)
      }
    }

    void cargar(odontologoId)
    return () => {
      activo = false
    }
  }, [odontologoId, fechaIso, recarga])

  const recargar = useCallback(() => setRecarga((n) => n + 1), [])

  /** Inicia el turno; devuelve su id si quedó en curso, o null si falta la ficha o hubo un error. */
  const iniciarAtencion = useCallback(async (item: TurnoAgendaItemDto): Promise<number | null> => {
    if (!item.tieneFicha) {
      setTurnoPendienteFicha(item)
      return null
    }
    setProcesandoTurnoId(item.turno.id)
    setError(null)
    try {
      await turnosRepository.iniciar(item.turno.id)
      return item.turno.id
    } catch (err) {
      setError(parsearError(err))
      return null
    } finally {
      setProcesandoTurnoId(null)
    }
  }, [])

  /** Vincula la ficha elegida (o recién creada) al turno pendiente e inicia la atención. */
  const vincularEIniciar = useCallback(
    async (turnoId: number, pacienteId: number): Promise<number | null> => {
      setProcesandoTurnoId(turnoId)
      setError(null)
      try {
        await turnosRepository.vincularPaciente(turnoId, pacienteId)
        await turnosRepository.iniciar(turnoId)
        setTurnoPendienteFicha(null)
        return turnoId
      } catch (err) {
        setError(parsearError(err))
        setTurnoPendienteFicha(null)
        setRecarga((n) => n + 1)
        return null
      } finally {
        setProcesandoTurnoId(null)
      }
    },
    [],
  )

  return {
    odontologoId,
    fechaIso,
    setFechaIso,
    turnos,
    cargando,
    error,
    procesandoTurnoId,
    turnoPendienteFicha,
    cerrarModalFicha: () => setTurnoPendienteFicha(null),
    recargar,
    iniciarAtencion,
    vincularEIniciar,
  }
}
