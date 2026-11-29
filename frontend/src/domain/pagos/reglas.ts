// Reglas puras de presentación de la cuenta corriente.
import type { AfiliacionDto } from '../obrasSociales/types'
import type { CargoDto, MedioPago, OrigenCargo } from './types'

export const ETIQUETA_MEDIO_PAGO: Record<MedioPago, string> = {
  Efectivo: 'Efectivo',
  Transferencia: 'Transferencia',
  Debito: 'Tarjeta de débito',
  Credito: 'Tarjeta de crédito',
}

export const ETIQUETA_ORIGEN: Record<OrigenCargo, string> = {
  Atencion: 'Atención',
  Presupuesto: 'Presupuesto',
  Manual: 'Manual',
}

export type EstadoCargo = 'Anulado' | 'Saldado' | 'ConDeuda'

export function estadoCargo(cargo: CargoDto): EstadoCargo {
  if (cargo.anulado) return 'Anulado'
  return cargo.estaSaldado ? 'Saldado' : 'ConDeuda'
}

/** Acciones de cobro disponibles sobre un cargo, según su estado. */
export function accionesCargo(cargo: CargoDto) {
  const vigente = !cargo.anulado
  return {
    puedePagar: vigente && cargo.saldo > 0,
    puedeFinanciar:
      vigente && cargo.cuotas.length === 0 && cargo.pagos.length === 0 && cargo.montoPaciente > 0,
    puedeAnular: vigente && cargo.pagos.length === 0,
  }
}

/**
 * Opciones de cobertura para facturar: siempre "Particular" y las afiliaciones verificadas.
 * Las no verificadas se muestran deshabilitadas para que la secretaría sepa por qué no aparecen.
 */
export function opcionesCobertura(afiliaciones: AfiliacionDto[]) {
  return [
    { value: '', label: 'Particular (sin cobertura)', disabled: false },
    ...afiliaciones.map((a) => ({
      value: String(a.id),
      label: `${a.obraSocialNombre} ${a.porcentajeCobertura} % · ${a.numeroAfiliado}${a.puedeFacturarse ? '' : ' (sin verificar)'}`,
      disabled: !a.puedeFacturarse,
    })),
  ]
}

/** Parte que paga el paciente, con el mismo redondeo que el backend (a centavos). */
export function montoPaciente(total: number, porcentajeCobertura: number): number {
  const cubierto = Math.round(((total * porcentajeCobertura) / 100) * 100) / 100
  return Math.round((total - cubierto) * 100) / 100
}
