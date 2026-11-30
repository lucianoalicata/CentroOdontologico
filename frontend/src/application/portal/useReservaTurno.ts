import { useState } from 'react'
import { useConsulta } from '../comun/useConsulta'
import { portalRepository } from '../../infrastructure/portal/portalRepository'
import { parsearError } from '../../infrastructure/http/errorParser'
import { especialidades, profesionalesDe } from '../../domain/portal/reglas'
import { fechaLocalIso } from '../../shared/utils/fechas'

/** Días que se ofrecen para reservar (el máximo que admite la API). */
export const DIAS_RESERVA = 14

/**
 * Caso de uso: reservar un turno en línea. Flujo: especialidad, profesional, día, franja y
 * confirmación. La disponibilidad ya viene filtrada por la API (anticipación mínima y franjas
 * ocupadas) y la reserva aplica los topes del paciente.
 */
export function useReservaTurno() {
  const profesionales = useConsulta(() => portalRepository.listarProfesionales(), [])
  const [especialidad, setEspecialidad] = useState<string | null>(null)
  const [profesionalId, setProfesionalId] = useState<number | null>(null)
  const [fecha, setFecha] = useState<string | null>(null)
  const [horaInicio, setHoraInicio] = useState<string | null>(null)
  const [reservando, setReservando] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const disponibilidad = useConsulta(
    () =>
      profesionalId
        ? portalRepository.consultarDisponibilidad(profesionalId, fechaLocalIso(), DIAS_RESERVA)
        : Promise.resolve([]),
    [profesionalId],
  )

  const lista = profesionales.datos ?? []
  const dias = disponibilidad.datos ?? []
  const diaElegido = dias.find((d) => d.fecha === fecha) ?? null

  function elegirEspecialidad(valor: string | null) {
    setEspecialidad(valor)
    setProfesionalId(null)
    setFecha(null)
    setHoraInicio(null)
  }

  function elegirProfesional(id: number) {
    setProfesionalId(id)
    setFecha(null)
    setHoraInicio(null)
    setError(null)
  }

  function elegirFecha(valor: string) {
    setFecha(valor)
    setHoraInicio(null)
    setError(null)
  }

  async function reservar(motivo: string): Promise<boolean> {
    if (!profesionalId || !fecha || !horaInicio) return false
    setReservando(true)
    setError(null)
    try {
      await portalRepository.reservar({
        odontologoId: profesionalId,
        fecha,
        horaInicio,
        motivo: motivo.trim() || null,
      })
      return true
    } catch (err) {
      setError(parsearError(err))
      // La franja pudo ocuparse mientras el paciente elegía: se refresca la disponibilidad.
      disponibilidad.recargar()
      setHoraInicio(null)
      return false
    } finally {
      setReservando(false)
    }
  }

  return {
    profesionales,
    especialidades: especialidades(lista),
    especialidad,
    elegirEspecialidad,
    profesionalesFiltrados: profesionalesDe(lista, especialidad),
    profesional: lista.find((p) => p.id === profesionalId) ?? null,
    elegirProfesional,
    disponibilidad,
    dias,
    fecha,
    elegirFecha,
    franjas: diaElegido?.franjas ?? [],
    horaInicio,
    setHoraInicio,
    reservar,
    reservando,
    error,
  }
}
