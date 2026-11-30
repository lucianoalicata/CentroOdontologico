import { apiClient } from '../http/apiClient'

export interface ResultadoRecordatorios {
  fecha: string
  turnos: number
  enviados: number
  sinContacto: number
  fallidos: number
}

export const notificacionesRepository = {
  /** Envía los recordatorios de los turnos de mañana (hoy quedan en el registro del servidor). */
  async enviarRecordatorios(): Promise<ResultadoRecordatorios> {
    const { data } = await apiClient.post<ResultadoRecordatorios>(
      '/api/notificaciones/recordatorios',
    )
    return data
  },
}
