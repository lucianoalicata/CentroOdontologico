import { apiClient } from '../http/apiClient'
import type {
  AtencionPendienteDto,
  CargoDto,
  CuentaCorrienteDto,
  ItemPresupuestoPedidoDto,
  MedioPago,
  PresupuestoDto,
} from '../../domain/pagos/types'

/** Repositorio de la cuenta corriente del paciente (cargos, cuotas y pagos). */
export const cuentaCorrienteRepository = {
  async obtener(pacienteId: number): Promise<CuentaCorrienteDto> {
    const { data } = await apiClient.get<CuentaCorrienteDto>(`/api/pacientes/${pacienteId}/cuenta-corriente`)
    return data
  },

  async atencionesPendientes(pacienteId: number): Promise<AtencionPendienteDto[]> {
    const { data } = await apiClient.get<AtencionPendienteDto[]>(`/api/pacientes/${pacienteId}/atenciones-pendientes`)
    return data
  },

  async facturarAtencion(entradaId: number, afiliacionId: number | null): Promise<CargoDto> {
    const { data } = await apiClient.post<CargoDto>('/api/cargos/atencion', { entradaId, afiliacionId })
    return data
  },

  async crearManual(pacienteId: number, concepto: string, importe: number): Promise<CargoDto> {
    const { data } = await apiClient.post<CargoDto>(`/api/pacientes/${pacienteId}/cargos`, { concepto, importe })
    return data
  },

  async financiar(cargoId: number, cantidad: number, primerVencimiento: string): Promise<CargoDto> {
    const { data } = await apiClient.post<CargoDto>(`/api/cargos/${cargoId}/cuotas`, { cantidad, primerVencimiento })
    return data
  },

  async registrarPago(cargoId: number, monto: number, medio: MedioPago): Promise<CargoDto> {
    const { data } = await apiClient.post<CargoDto>(`/api/cargos/${cargoId}/pagos`, { monto, medio })
    return data
  },

  async anular(cargoId: number, motivo: string): Promise<CargoDto> {
    const { data } = await apiClient.post<CargoDto>(`/api/cargos/${cargoId}/anular`, { motivo })
    return data
  },
}

/** Repositorio de presupuestos. */
export const presupuestosRepository = {
  async listar(pacienteId: number): Promise<PresupuestoDto[]> {
    const { data } = await apiClient.get<PresupuestoDto[]>(`/api/pacientes/${pacienteId}/presupuestos`)
    return data
  },

  async crear(pacienteId: number, items: ItemPresupuestoPedidoDto[], observaciones: string | null): Promise<PresupuestoDto> {
    const { data } = await apiClient.post<PresupuestoDto>(`/api/pacientes/${pacienteId}/presupuestos`, {
      items,
      observaciones,
    })
    return data
  },

  async aceptar(
    presupuestoId: number,
    afiliacionId: number | null,
    cuotas: number | null,
    primerVencimiento: string | null,
  ): Promise<CargoDto> {
    const { data } = await apiClient.post<CargoDto>(`/api/presupuestos/${presupuestoId}/aceptar`, {
      afiliacionId,
      cuotas,
      primerVencimiento,
    })
    return data
  },

  async rechazar(presupuestoId: number): Promise<PresupuestoDto> {
    const { data } = await apiClient.post<PresupuestoDto>(`/api/presupuestos/${presupuestoId}/rechazar`)
    return data
  },
}
