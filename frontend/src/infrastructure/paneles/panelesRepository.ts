import { apiClient } from '../http/apiClient'
import type {
  IndicadoresMesDto,
  PanelOdontologoDto,
  PanelRecepcionDto,
} from '../../domain/paneles/types'

/** Repositorio de los paneles de inicio (/api/paneles). */
export const panelesRepository = {
  async obtenerRecepcion(): Promise<PanelRecepcionDto> {
    const { data } = await apiClient.get<PanelRecepcionDto>('/api/paneles/recepcion')
    return data
  },

  async obtenerOdontologo(): Promise<PanelOdontologoDto> {
    const { data } = await apiClient.get<PanelOdontologoDto>('/api/paneles/odontologo')
    return data
  },

  async obtenerIndicadores(anio: number, mes: number): Promise<IndicadoresMesDto> {
    const { data } = await apiClient.get<IndicadoresMesDto>('/api/paneles/indicadores', {
      params: { anio, mes },
    })
    return data
  },
}
