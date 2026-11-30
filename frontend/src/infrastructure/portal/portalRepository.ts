import { apiClient } from '../http/apiClient'
import type { EntradaHistoriaClinicaDto } from '../../domain/historiaClinica/types'
import type { AfiliacionDto } from '../../domain/obrasSociales/types'
import type { OdontogramaEstadoApi, TipoOdontogramaApi } from '../../domain/odontograma/types'
import type {
  CuentaPacienteDto,
  DiaDisponibleDto,
  ProfesionalDto,
  ReservarTurnoDto,
  TurnoPacienteDto,
} from '../../domain/portal/types'
import type { TurnoItemDto } from '../../domain/turnos/types'
import {
  mapearRespuestaAEstado,
  type OdontogramaCargado,
} from '../odontograma/odontogramaRepository'

/**
 * Repositorio del portal del paciente (/api/portal). La API resuelve el paciente desde la
 * sesión: ninguna llamada envía el id del paciente.
 */
export const portalRepository = {
  async listarProfesionales(): Promise<ProfesionalDto[]> {
    const { data } = await apiClient.get<ProfesionalDto[]>('/api/portal/odontologos')
    return data
  },

  async consultarDisponibilidad(
    odontologoId: number,
    desde: string,
    dias = 14,
  ): Promise<DiaDisponibleDto[]> {
    const { data } = await apiClient.get<DiaDisponibleDto[]>(
      `/api/portal/odontologos/${odontologoId}/disponibilidad`,
      { params: { desde, dias } },
    )
    return data
  },

  async listarTurnos(): Promise<TurnoPacienteDto[]> {
    const { data } = await apiClient.get<TurnoPacienteDto[]>('/api/portal/turnos')
    return data
  },

  async reservar(reserva: ReservarTurnoDto): Promise<TurnoItemDto> {
    const { data } = await apiClient.post<TurnoItemDto>('/api/portal/turnos', reserva)
    return data
  },

  async cancelar(turnoId: number, motivo: string | null): Promise<void> {
    await apiClient.post(`/api/portal/turnos/${turnoId}/cancelar`, { motivo })
  },

  async listarAtenciones(): Promise<EntradaHistoriaClinicaDto[]> {
    const { data } = await apiClient.get<EntradaHistoriaClinicaDto[]>('/api/portal/atenciones')
    return data
  },

  /** null si la clínica todavía no cargó ese odontograma (la API responde 204). */
  async obtenerOdontograma(tipo: TipoOdontogramaApi): Promise<OdontogramaCargado | null> {
    const { data, status } = await apiClient.get<OdontogramaEstadoApi | ''>(
      '/api/portal/odontograma',
      {
        params: { tipo },
      },
    )
    return status === 204 || !data ? null : mapearRespuestaAEstado(data)
  },

  async obtenerCuenta(): Promise<CuentaPacienteDto> {
    const { data } = await apiClient.get<CuentaPacienteDto>('/api/portal/cuenta')
    return data
  },

  async iniciarPagoEnLinea(cargoId: number): Promise<{ urlPago: string; referencia: string }> {
    const { data } = await apiClient.post<{ urlPago: string; referencia: string }>(
      `/api/portal/cargos/${cargoId}/pago-en-linea`,
    )
    return data
  },

  async listarCobertura(): Promise<AfiliacionDto[]> {
    const { data } = await apiClient.get<AfiliacionDto[]>('/api/portal/cobertura')
    return data
  },
}
