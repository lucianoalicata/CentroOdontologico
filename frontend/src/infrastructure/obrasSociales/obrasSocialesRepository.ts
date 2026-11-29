import { apiClient } from '../http/apiClient'
import type {
  AfiliacionDto,
  GuardarAfiliacionDto,
  GuardarObraSocialDto,
  ObraSocialDto,
  PresentacionDto,
} from '../../domain/obrasSociales/types'

/** Repositorio de obras sociales y afiliaciones. */
export const obrasSocialesRepository = {
  async listarActivas(): Promise<ObraSocialDto[]> {
    const { data } = await apiClient.get<ObraSocialDto[]>('/api/obras-sociales')
    return data
  },

  /** Incluye las dadas de baja (solo administrador). */
  async listarTodas(): Promise<ObraSocialDto[]> {
    const { data } = await apiClient.get<ObraSocialDto[]>('/api/obras-sociales/todas')
    return data
  },

  async crear(dto: GuardarObraSocialDto): Promise<ObraSocialDto> {
    const { data } = await apiClient.post<ObraSocialDto>('/api/obras-sociales', dto)
    return data
  },

  async actualizar(id: number, dto: GuardarObraSocialDto): Promise<ObraSocialDto> {
    const { data } = await apiClient.put<ObraSocialDto>(`/api/obras-sociales/${id}`, dto)
    return data
  },

  async darDeBaja(id: number): Promise<void> {
    await apiClient.delete(`/api/obras-sociales/${id}`)
  },

  async reactivar(id: number): Promise<ObraSocialDto> {
    const { data } = await apiClient.patch<ObraSocialDto>(`/api/obras-sociales/${id}/reactivar`)
    return data
  },

  async listarAfiliaciones(pacienteId: number): Promise<AfiliacionDto[]> {
    const { data } = await apiClient.get<AfiliacionDto[]>(`/api/pacientes/${pacienteId}/afiliaciones`)
    return data
  },

  async registrarAfiliacion(pacienteId: number, dto: GuardarAfiliacionDto): Promise<AfiliacionDto> {
    const { data } = await apiClient.post<AfiliacionDto>(`/api/pacientes/${pacienteId}/afiliaciones`, dto)
    return data
  },

  async actualizarAfiliacion(afiliacionId: number, dto: GuardarAfiliacionDto): Promise<AfiliacionDto> {
    const { data } = await apiClient.put<AfiliacionDto>(`/api/afiliaciones/${afiliacionId}`, dto)
    return data
  },

  async darDeBajaAfiliacion(afiliacionId: number): Promise<void> {
    await apiClient.delete(`/api/afiliaciones/${afiliacionId}`)
  },

  async verificarAfiliacion(afiliacionId: number): Promise<AfiliacionDto> {
    const { data } = await apiClient.post<AfiliacionDto>(`/api/afiliaciones/${afiliacionId}/verificar`)
    return data
  },
}

/** Repositorio de presentaciones mensuales a obras sociales. */
export const presentacionesRepository = {
  async listar(obraSocialId?: number | null): Promise<PresentacionDto[]> {
    const { data } = await apiClient.get<PresentacionDto[]>('/api/presentaciones', {
      params: { obraSocialId: obraSocialId ?? undefined },
    })
    return data
  },

  async obtener(id: number): Promise<PresentacionDto> {
    const { data } = await apiClient.get<PresentacionDto>(`/api/presentaciones/${id}`)
    return data
  },

  async armar(obraSocialId: number, anio: number, mes: number): Promise<PresentacionDto> {
    const { data } = await apiClient.post<PresentacionDto>('/api/presentaciones/armar', { obraSocialId, anio, mes })
    return data
  },

  async marcarCargado(id: number, itemCargoId: number, codigoAutorizacion: string): Promise<PresentacionDto> {
    const { data } = await apiClient.post<PresentacionDto>(
      `/api/presentaciones/${id}/items/${itemCargoId}/cargado-en-portal`,
      { codigoAutorizacion },
    )
    return data
  },

  async presentar(id: number): Promise<PresentacionDto> {
    const { data } = await apiClient.post<PresentacionDto>(`/api/presentaciones/${id}/presentar`)
    return data
  },

  async registrarResultado(id: number, itemCargoId: number, aceptado: boolean, motivo: string | null): Promise<PresentacionDto> {
    const { data } = await apiClient.post<PresentacionDto>(`/api/presentaciones/${id}/items/${itemCargoId}/resultado`, {
      aceptado,
      motivo,
    })
    return data
  },
}
