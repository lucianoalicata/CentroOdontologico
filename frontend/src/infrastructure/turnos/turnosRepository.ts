import { apiClient } from '../http/apiClient'
import type {
  AgendaDiaDto,
  CrearEntreTurnoDto,
  CrearTurnoProgramadoDto,
  FranjaLibreDto,
  ReprogramarTurnoDto,
  TurnoAgendaItemDto,
  TurnoItemDto,
} from '../../domain/turnos/types'

/**
 * Repositorio de Turnos.
 * Encapsula todas las llamadas HTTP del módulo de turnos.
 */
export const turnosRepository = {
  async obtenerFranjasLibres(odontologoId: number, fecha: string): Promise<FranjaLibreDto[]> {
    const { data } = await apiClient.get<FranjaLibreDto[]>('/api/turnos/franjas-libres', {
      params: { odontologoId, fecha },
    })
    return data
  },

  async crearProgramado(dto: CrearTurnoProgramadoDto): Promise<void> {
    await apiClient.post('/api/turnos/programados', dto)
  },

  async crearEntreTurno(dto: CrearEntreTurnoDto): Promise<void> {
    await apiClient.post('/api/turnos/entre-turnos', dto)
  },

  async obtenerAgenda(
    odontologoId: number,
    fecha: string,
    incluirCancelados = false,
  ): Promise<AgendaDiaDto> {
    const { data } = await apiClient.get<AgendaDiaDto>('/api/turnos/agenda', {
      params: { odontologoId, fecha, incluirCancelados },
    })
    return data
  },

  async cancelarTurno(turnoId: number, motivo: string): Promise<TurnoItemDto> {
    const { data } = await apiClient.post<TurnoItemDto>(`/api/turnos/${turnoId}/cancelar`, {
      motivo,
    })
    return data
  },

  async registrarLlegada(turnoId: number): Promise<TurnoItemDto> {
    const { data } = await apiClient.post<TurnoItemDto>(`/api/turnos/${turnoId}/llegada`)
    return data
  },

  /** Devuelve el turno nuevo; el original queda cancelado como reprogramado. */
  async reprogramar(turnoId: number, dto: ReprogramarTurnoDto): Promise<TurnoItemDto> {
    const { data } = await apiClient.post<TurnoItemDto>(`/api/turnos/${turnoId}/reprogramar`, dto)
    return data
  },

  async marcarAusente(turnoId: number): Promise<TurnoItemDto> {
    const { data } = await apiClient.post<TurnoItemDto>(`/api/turnos/${turnoId}/ausente`)
    return data
  },

  /** Detalle de un turno con el nombre del paciente a mostrar. */
  async obtener(turnoId: number): Promise<TurnoAgendaItemDto> {
    const { data } = await apiClient.get<TurnoAgendaItemDto>(`/api/turnos/${turnoId}`)
    return data
  },

  async iniciar(turnoId: number): Promise<TurnoItemDto> {
    const { data } = await apiClient.post<TurnoItemDto>(`/api/turnos/${turnoId}/iniciar`)
    return data
  },

  async finalizar(turnoId: number): Promise<TurnoItemDto> {
    const { data } = await apiClient.post<TurnoItemDto>(`/api/turnos/${turnoId}/finalizar`)
    return data
  },

  async vincularPaciente(turnoId: number, pacienteId: number): Promise<TurnoItemDto> {
    const { data } = await apiClient.post<TurnoItemDto>(
      `/api/turnos/${turnoId}/vincular-paciente`,
      {
        pacienteId,
      },
    )
    return data
  },
}
