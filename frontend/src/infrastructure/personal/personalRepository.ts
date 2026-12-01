import { apiClient } from '../http/apiClient'
import type { AltaOdontologoDto, AltaSecretariaDto, PersonalDto } from '../../domain/personal/types'

/** Repositorio de la gestión del personal (solo administrador). */
export const personalRepository = {
  async listar(inactivos: boolean): Promise<PersonalDto[]> {
    const { data } = await apiClient.get<PersonalDto[]>('/api/personal', { params: { inactivos } })
    return data
  },

  async altaOdontologo(dto: AltaOdontologoDto): Promise<PersonalDto> {
    const { data } = await apiClient.post<PersonalDto>('/api/personal/odontologos', dto)
    return data
  },

  async altaSecretaria(dto: AltaSecretariaDto): Promise<PersonalDto> {
    const { data } = await apiClient.post<PersonalDto>('/api/personal/secretarias', dto)
    return data
  },

  async darDeBaja(usuarioId: number): Promise<PersonalDto> {
    const { data } = await apiClient.post<PersonalDto>(`/api/personal/${usuarioId}/baja`)
    return data
  },

  async reactivar(usuarioId: number): Promise<PersonalDto> {
    const { data } = await apiClient.post<PersonalDto>(`/api/personal/${usuarioId}/reactivar`)
    return data
  },

  async restablecerContrasena(usuarioId: number, passwordNueva: string): Promise<void> {
    await apiClient.post(`/api/personal/${usuarioId}/restablecer-contrasena`, { passwordNueva })
  },
}
