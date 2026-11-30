import type { EntradaHistoriaClinicaDto } from '../historiaClinica/types'
import type { CargoDto, CuentaCorrienteDto, PagoDto } from '../pagos/types'

/** Encabezado de los documentos que emite la clínica. */
export const DATOS_CLINICA = {
  nombre: 'Centro Odontológico',
  sistema: 'SIGO - Sistema Integral de Gestión Odontológica',
} as const

/** Número visible de un comprobante a partir del Id del pago ("R-000123"). */
export function numeroComprobante(pagoId: number): string {
  return `R-${String(pagoId).padStart(6, '0')}`
}

/** Número visible de un presupuesto ("P-000045"). */
export function numeroPresupuesto(presupuestoId: number): string {
  return `P-${String(presupuestoId).padStart(6, '0')}`
}

/** Pago de la cuenta con el cargo al que pertenece, o null si no es de este paciente. */
export function buscarPago(
  cuenta: CuentaCorrienteDto,
  pagoId: number,
): { cargo: CargoDto; pago: PagoDto } | null {
  for (const cargo of cuenta.cargos) {
    const pago = cargo.pagos.find((p) => p.id === pagoId)
    if (pago) return { cargo, pago }
  }
  return null
}

/**
 * Saldo del cargo inmediatamente después del pago: lo que quedaba menos los pagos hasta ese
 * (inclusive), en el orden en que se registraron.
 */
export function saldoLuegoDelPago(cargo: CargoDto, pagoId: number): number {
  const ordenados = [...cargo.pagos].sort((a, b) => a.fecha.localeCompare(b.fecha) || a.id - b.id)
  let pagado = 0
  for (const pago of ordenados) {
    pagado += pago.monto
    if (pago.id === pagoId) break
  }
  return Math.max(cargo.montoPaciente - pagado, 0)
}

/** Atenciones para la copia de la historia clínica: de la más antigua a la más reciente. */
export function entradasEnOrdenCronologico(
  entradas: EntradaHistoriaClinicaDto[],
): EntradaHistoriaClinicaDto[] {
  return [...entradas].sort((a, b) => a.fechaCreacion.localeCompare(b.fechaCreacion) || a.id - b.id)
}
