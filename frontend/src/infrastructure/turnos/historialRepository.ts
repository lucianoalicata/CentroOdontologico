import { apiClient } from '../http/apiClient'
import type { ResultadoPaginado } from '../../domain/shared/types'
import type {
  FiltroHistorial,
  TurnoDetalleAdministrativoDto,
  TurnoHistorialDto,
} from '../../domain/turnos/historial'

const TAMANIO_PAGINA = 20

/** Historial de turnos del personal y su detalle administrativo (sin datos clínicos). */
export const historialRepository = {
  async buscar(filtro: FiltroHistorial): Promise<ResultadoPaginado<TurnoHistorialDto>> {
    const { data } = await apiClient.get<ResultadoPaginado<TurnoHistorialDto>>(
      '/api/turnos/historial',
      {
        params: {
          desde: filtro.desde,
          hasta: filtro.hasta,
          odontologoId: filtro.odontologoId ?? undefined,
          paciente: filtro.paciente.trim() || undefined,
          estado: filtro.estado ?? undefined,
          cobertura: filtro.cobertura ?? undefined,
          obraSocialId:
            filtro.cobertura === 'ObraSocial' ? (filtro.obraSocialId ?? undefined) : undefined,
          pageIndex: filtro.pageIndex,
          pageSize: TAMANIO_PAGINA,
        },
      },
    )
    return data
  },

  async obtenerDetalle(turnoId: number): Promise<TurnoDetalleAdministrativoDto> {
    const { data } = await apiClient.get<TurnoDetalleAdministrativoDto>(
      `/api/turnos/${turnoId}/detalle-administrativo`,
    )
    return data
  },
}
