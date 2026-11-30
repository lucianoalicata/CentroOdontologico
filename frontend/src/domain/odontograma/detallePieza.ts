import { nombreCara } from './superficies'
import type { CaraDental, EtapaPieza, HistorialPiezaItem, TipoOdontogramaApi } from './types'

/** Un registro del odontograma hecho en una atención, con la cara ya traducida al dibujo. */
export interface CambioOdontograma {
  estadoPiezaId: number
  tipoOdontograma: TipoOdontogramaApi
  pieza: number
  cara: CaraDental | null
  condicionCodigo: string
  condicionNombre: string
  etapa: EtapaPieza
  observaciones: string | null
  fechaRegistro: string
}

/** Registros del odontograma asociados a una atención (entrada de historia clínica). */
export interface CambiosAtencion {
  entradaId: number
  cambios: CambioOdontograma[]
}

/** Fecha de una atención, para elegir cómo estaba el odontograma ese día. */
export interface FechaAtencion {
  /** Día local YYYY-MM-DD. */
  fecha: string
  cantidad: number
}

/** "Pieza 26 · Oclusal" o "Pieza 11 · pieza completa". */
export function describirUbicacion(pieza: number, cara: CaraDental | null): string {
  return `Pieza ${pieza} · ${cara ? nombreCara(pieza, cara) : 'pieza completa'}`
}

/**
 * Días con atenciones, del más reciente al más antiguo y sin repetir. Recibe el día local de cada
 * atención (ya convertido desde UTC) para no depender de la zona horaria del navegador.
 */
export function fechasDeAtenciones(dias: (string | null)[]): FechaAtencion[] {
  const conteo = new Map<string, number>()
  for (const dia of dias) {
    if (dia) conteo.set(dia, (conteo.get(dia) ?? 0) + 1)
  }
  return [...conteo.entries()]
    .map(([fecha, cantidad]) => ({ fecha, cantidad }))
    .sort((a, b) => b.fecha.localeCompare(a.fecha))
}

/**
 * Historial de la pieza hasta un día (inclusive), para que coincida con el odontograma a esa
 * fecha. `diaDe` devuelve el día local de cada registro. Sin fecha, el historial completo.
 */
export function historialHasta(
  historial: HistorialPiezaItem[],
  fecha: string | null,
  diaDe: (fechaUtc: string) => string | null,
): HistorialPiezaItem[] {
  if (!fecha) return historial
  return historial.filter((item) => (diaDe(item.fechaRegistro) ?? '') <= fecha)
}

/** Índice de cambios por atención para mostrarlos junto a cada entrada. */
export function cambiosPorEntrada(grupos: CambiosAtencion[]): Map<number, CambioOdontograma[]> {
  return new Map(grupos.map((g) => [g.entradaId, g.cambios]))
}
