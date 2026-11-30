import { apiClient } from '../http/apiClient'
import type { EntradaHistoriaClinicaDto } from '../../domain/historiaClinica/types'
import type {
  ActualizarContactoDto,
  CambiarContrasenaDto,
  MisDatosDto,
} from '../../domain/portal/misDatos'
import type { AfiliacionDto } from '../../domain/obrasSociales/types'
import type { CambiosAtencion } from '../../domain/odontograma/detallePieza'
import { caraDesdeApi, type SuperficieApi } from '../../domain/odontograma/superficies'
import type {
  EtapaPieza,
  HistorialPiezaApi,
  HistorialPiezaItem,
  OdontogramaEstadoApi,
  TipoOdontogramaApi,
} from '../../domain/odontograma/types'
import type {
  CuentaPacienteDto,
  DiaDisponibleDto,
  ProfesionalDto,
  ReservarTurnoDto,
  TurnoPacienteDto,
} from '../../domain/portal/types'
import type { TurnoItemDto } from '../../domain/turnos/types'
import {
  aHistorialPieza,
  mapearRespuestaAEstado,
  type OdontogramaCargado,
} from '../odontograma/odontogramaRepository'

/** Registros de odontograma de una atención tal como los devuelve la API. */
export interface CambiosAtencionApi {
  entradaHistoriaClinicaId: number
  cambios: {
    estadoPiezaId: number
    tipoOdontograma: TipoOdontogramaApi
    codigoFdi: number
    condicionCodigo: string
    condicionNombre: string
    superficie: SuperficieApi | null
    etapa: EtapaPieza
    observaciones: string | null
    fechaRegistro: string
  }[]
}

export function aCambiosAtencion(grupo: CambiosAtencionApi): CambiosAtencion {
  return {
    entradaId: grupo.entradaHistoriaClinicaId,
    cambios: grupo.cambios.map(({ codigoFdi, superficie, ...resto }) => ({
      ...resto,
      pieza: codigoFdi,
      cara: caraDesdeApi(superficie),
    })),
  }
}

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

  /**
   * null si la clínica todavía no cargó ese odontograma (la API responde 204). Con `hasta`
   * (YYYY-MM-DD), el estado al final de ese día.
   */
  async obtenerOdontograma(
    tipo: TipoOdontogramaApi,
    hasta?: string | null,
  ): Promise<OdontogramaCargado | null> {
    const { data, status } = await apiClient.get<OdontogramaEstadoApi | ''>(
      '/api/portal/odontograma',
      { params: hasta ? { tipo, hasta } : { tipo } },
    )
    return status === 204 || !data ? null : mapearRespuestaAEstado(data)
  },

  async obtenerHistorialPieza(codigoFdi: number): Promise<HistorialPiezaItem[]> {
    const { data } = await apiClient.get<HistorialPiezaApi[]>(
      `/api/portal/odontograma/piezas/${codigoFdi}/historial`,
    )
    return data.map(aHistorialPieza)
  },

  async listarCambiosPorAtencion(): Promise<CambiosAtencion[]> {
    const { data } = await apiClient.get<CambiosAtencionApi[]>(
      '/api/portal/odontograma/cambios-por-atencion',
    )
    return data.map(aCambiosAtencion)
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

  async obtenerMisDatos(): Promise<MisDatosDto> {
    const { data } = await apiClient.get<MisDatosDto>('/api/portal/mis-datos')
    return data
  },

  async actualizarContacto(dto: ActualizarContactoDto): Promise<MisDatosDto> {
    const { data } = await apiClient.put<MisDatosDto>('/api/portal/mis-datos/contacto', dto)
    return data
  },

  async cambiarContrasena(dto: CambiarContrasenaDto): Promise<void> {
    await apiClient.post('/api/portal/mis-datos/contrasena', dto)
  },
}
