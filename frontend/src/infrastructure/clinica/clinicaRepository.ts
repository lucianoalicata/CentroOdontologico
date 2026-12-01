import { apiClient } from '../http/apiClient'
import type { DatosClinicaDto } from '../../domain/clinica/types'

/** Repositorio de los datos institucionales de la clínica. */
export const clinicaRepository = {
  async obtener(): Promise<DatosClinicaDto> {
    const { data } = await apiClient.get<DatosClinicaDto>('/api/clinica')
    return data
  },

  async actualizar(datos: DatosClinicaDto): Promise<DatosClinicaDto> {
    const { data } = await apiClient.put<DatosClinicaDto>('/api/clinica', datos)
    return data
  },
}
