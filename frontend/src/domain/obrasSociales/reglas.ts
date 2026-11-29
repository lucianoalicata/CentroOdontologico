// Reglas puras de presentación del módulo de obras sociales.
import type {
  EstadoItemPresentacion,
  EstadoPresentacion,
  EstadoVerificacion,
  ModalidadPresentacion,
} from './types'

export const ETIQUETA_MODALIDAD: Record<ModalidadPresentacion, string> = {
  PlanillaCirculo: 'Planilla (Círculo Odontológico)',
  PortalWeb: 'Carga en portal',
}

export const ETIQUETA_VERIFICACION: Record<
  EstadoVerificacion,
  { etiqueta: string; color: string }
> = {
  SinVerificar: { etiqueta: 'Sin verificar', color: 'gray' },
  Activa: { etiqueta: 'Activa', color: 'teal' },
  Suspendida: { etiqueta: 'Suspendida', color: 'orange' },
  Inexistente: { etiqueta: 'Inexistente', color: 'red' },
}

export const ETIQUETA_ESTADO_PRESENTACION: Record<
  EstadoPresentacion,
  { etiqueta: string; color: string }
> = {
  Abierta: { etiqueta: 'Abierta', color: 'blue' },
  Presentada: { etiqueta: 'Presentada', color: 'orange' },
  Cerrada: { etiqueta: 'Cerrada', color: 'teal' },
}

export const ETIQUETA_ESTADO_ITEM: Record<
  EstadoItemPresentacion,
  { etiqueta: string; color: string }
> = {
  Pendiente: { etiqueta: 'Pendiente', color: 'gray' },
  CargadoEnPortal: { etiqueta: 'Cargado en portal', color: 'blue' },
  Aceptado: { etiqueta: 'Aceptado', color: 'teal' },
  Rechazado: { etiqueta: 'Rechazado', color: 'red' },
}

const MESES = [
  'enero',
  'febrero',
  'marzo',
  'abril',
  'mayo',
  'junio',
  'julio',
  'agosto',
  'septiembre',
  'octubre',
  'noviembre',
  'diciembre',
]

/** Período de una presentación, por ejemplo "noviembre de 2026". */
export function nombrePeriodo(anio: number, mes: number): string {
  return `${MESES[mes - 1] ?? mes} de ${anio}`
}

/** Últimos meses (incluido el actual) para elegir el período de una presentación. */
export function periodosRecientes(hoy: Date, cantidad = 6): { anio: number; mes: number }[] {
  return Array.from({ length: cantidad }, (_, i) => {
    const fecha = new Date(hoy.getFullYear(), hoy.getMonth() - i, 1)
    return { anio: fecha.getFullYear(), mes: fecha.getMonth() + 1 }
  })
}
