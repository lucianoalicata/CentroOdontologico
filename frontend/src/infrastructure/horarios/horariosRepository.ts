import {
  diaSemanaDesdeApi,
  type FranjaHorariaDto,
  type GuardarFranjaHorariaDto,
} from '../../domain/horarios/types'
import { apiClient } from '../http/apiClient'

type FranjaApi = Omit<FranjaHorariaDto, 'diaSemana'> & { diaSemana: string | number }

const aFranja = (api: FranjaApi): FranjaHorariaDto => ({
  ...api,
  diaSemana: diaSemanaDesdeApi(api.diaSemana),
})

/** Disponibilidad semanal de los odontólogos (/api/odontologos/{id}/horarios). */
export const horariosRepository = {
  async listarPorOdontologo(odontologoId: number): Promise<FranjaHorariaDto[]> {
    const { data } = await apiClient.get<FranjaApi[]>(`/api/odontologos/${odontologoId}/horarios`)
    return data.map(aFranja)
  },

  async agregar(odontologoId: number, dto: GuardarFranjaHorariaDto): Promise<FranjaHorariaDto> {
    const { data } = await apiClient.post<FranjaApi>(
      `/api/odontologos/${odontologoId}/horarios`,
      dto,
    )
    return aFranja(data)
  },

  async actualizar(
    odontologoId: number,
    franjaId: number,
    dto: GuardarFranjaHorariaDto,
  ): Promise<FranjaHorariaDto> {
    const { data } = await apiClient.put<FranjaApi>(
      `/api/odontologos/${odontologoId}/horarios/${franjaId}`,
      dto,
    )
    return aFranja(data)
  },

  async eliminar(odontologoId: number, franjaId: number): Promise<void> {
    await apiClient.delete(`/api/odontologos/${odontologoId}/horarios/${franjaId}`)
  },
}
