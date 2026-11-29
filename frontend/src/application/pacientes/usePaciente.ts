import { useEffect, useState } from 'react'
import type { PacienteDto } from '../../domain/pacientes/types'
import { pacientesRepository } from '../../infrastructure/pacientes/pacientesRepository'

/**
 * Caso de uso: obtener los datos básicos de un paciente por su id de perfil.
 * Se usa en las pantallas clínicas para mostrar a quién pertenecen los datos.
 */
export function usePaciente(pacienteId: number) {
  const [paciente, setPaciente] = useState<PacienteDto | null>(null)

  useEffect(() => {
    if (!Number.isInteger(pacienteId) || pacienteId <= 0) return
    let cancelado = false
    pacientesRepository
      .obtenerPorId(pacienteId)
      .then((datos) => {
        if (!cancelado) setPaciente(datos)
      })
      .catch(() => {
        // El encabezado vuelve al id; el error principal lo informa la pantalla que lo usa.
      })
    return () => {
      cancelado = true
    }
  }, [pacienteId])

  return { paciente }
}
