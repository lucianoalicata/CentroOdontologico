import { useConsulta } from '../comun/useConsulta'
import { pacientesRepository } from '../../infrastructure/pacientes/pacientesRepository'

/** Caso de uso: datos de la ficha del paciente, recargables después de editarlos. */
export function useFichaPaciente(pacienteId: number) {
  const consulta = useConsulta(() => pacientesRepository.obtenerPorId(pacienteId), [pacienteId])
  return { ...consulta, paciente: consulta.datos }
}

/** Caso de uso: turnos del paciente (próximos y anteriores) para la ficha. */
export function useTurnosPaciente(pacienteId: number) {
  const consulta = useConsulta(() => pacientesRepository.listarTurnos(pacienteId), [pacienteId])
  return { ...consulta, turnos: consulta.datos ?? [] }
}
