// Tipos del módulo de pagos (presupuestos y cuenta corriente). Coinciden con los DTOs del backend.

export type OrigenCargo = 'Atencion' | 'Presupuesto' | 'Manual'
export type MedioPago = 'Efectivo' | 'Transferencia' | 'Debito' | 'Credito'
export type EstadoPresupuesto = 'Pendiente' | 'Aceptado' | 'Rechazado'

export interface LineaPrestacionDto {
  codigo: string
  titulo: string
  precioUnitario: number
  cantidad: number
  piezaDental: number | null
}

export interface CuotaDto {
  numero: number
  monto: number
  vencimiento: string // YYYY-MM-DD
  pagado: number
  saldo: number
  vencida: boolean
}

export interface PagoDto {
  id: number
  monto: number
  medio: MedioPago
  fecha: string // ISO UTC
  registradoPor: number
  numeroCuota: number | null
}

export interface CargoDto {
  id: number
  pacienteId: number
  fecha: string // YYYY-MM-DD
  concepto: string
  origen: OrigenCargo
  turnoId: number | null
  entradaHistoriaClinicaId: number | null
  presupuestoId: number | null
  obraSocialId: number | null
  obraSocialNombre: string | null
  numeroAfiliado: string | null
  porcentajeCobertura: number
  total: number
  montoObraSocial: number
  montoPaciente: number
  pagado: number
  saldo: number
  estaSaldado: boolean
  anulado: boolean
  motivoAnulacion: string | null
  items: LineaPrestacionDto[]
  cuotas: CuotaDto[]
  pagos: PagoDto[]
}

export interface CuentaCorrienteDto {
  pacienteId: number
  totalFacturado: number
  totalPagado: number
  saldo: number
  cuotasVencidas: number
  cargos: CargoDto[]
}

export interface AtencionPendienteDto {
  entradaId: number
  fecha: string // YYYY-MM-DD
  turnoId: number | null
  prestaciones: LineaPrestacionDto[]
  total: number
}

export interface PresupuestoDto {
  id: number
  pacienteId: number
  odontologoId: number
  fecha: string
  vencimiento: string
  estado: EstadoPresupuesto
  vencido: boolean
  observaciones: string | null
  total: number
  items: LineaPrestacionDto[]
}

export interface ItemPresupuestoPedidoDto {
  prestacionId: number
  cantidad: number
  piezaDental: number | null
}
