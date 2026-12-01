import type { MedioPago } from '../pagos/types'

/** Pago registrado en la caja del día (GET /api/caja). */
export interface MovimientoCajaDto {
  pagoId: number
  fechaUtc: string
  medio: MedioPago
  monto: number
  numeroCuota: number | null
  cargoId: number
  concepto: string
  pacienteId: number
  paciente: string
  registradoPor: string
}

export interface CajaDiaDto {
  fecha: string
  movimientos: MovimientoCajaDto[]
  cantidad: number
  total: number
  porMedio: { medio: MedioPago; cantidad: number; total: number }[]
}

/** Paciente con saldo pendiente (GET /api/cuentas/saldos). */
export interface SaldoPacienteDto {
  pacienteId: number
  paciente: string
  dni: string
  telefono: string
  saldo: number
  cargosConSaldo: number
  cuotasVencidas: number
  montoVencido: number
  vencimientoMasAntiguo: string | null
}

/** Total de la deuda listada y la parte vencida. */
export function totalesSaldos(saldos: SaldoPacienteDto[]): { saldo: number; vencido: number } {
  return saldos.reduce(
    (acc, s) => ({ saldo: acc.saldo + s.saldo, vencido: acc.vencido + s.montoVencido }),
    { saldo: 0, vencido: 0 },
  )
}
