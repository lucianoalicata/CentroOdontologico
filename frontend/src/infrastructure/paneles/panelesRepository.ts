import { apiClient } from '../http/apiClient'
import type { PanelOdontologoDto, PanelRecepcionDto } from '../../domain/paneles/types'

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
}
