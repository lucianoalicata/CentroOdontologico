import { apiClient } from '../http/apiClient'
import type { CajaDiaDto, SaldoPacienteDto } from '../../domain/caja/types'

/** Repositorio de la caja y los saldos (información de cobros). */
export const cajaRepository = {
  async obtenerCaja(fecha: string): Promise<CajaDiaDto> {
    const { data } = await apiClient.get<CajaDiaDto>('/api/caja', { params: { fecha } })
    return data
  },

  async listarSaldos(soloVencidas: boolean): Promise<SaldoPacienteDto[]> {
    const { data } = await apiClient.get<SaldoPacienteDto[]>('/api/cuentas/saldos', {
      params: { soloVencidas },
    })
    return data
  },
}
