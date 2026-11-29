// Correspondencia entre las condiciones que dibuja el odontograma y el catálogo del backend.
import { CONDICIONES_DENTALES, type CodigoCondicion } from './types'

export interface CondicionCatalogo {
  id: number
  codigo: string
}

/** Id de la condición en el catálogo del backend, buscada por su código (no por posición). */
export function idCondicionEnCatalogo(
  condicion: CodigoCondicion,
  catalogo: CondicionCatalogo[],
): number {
  const definicion = CONDICIONES_DENTALES.find((c) => c.id === condicion)
  const codigo = definicion?.codigoApi.toUpperCase()
  const encontrada = catalogo.find((c) => c.codigo.toUpperCase() === codigo)
  if (!encontrada) {
    throw new Error(
      `La condición "${definicion?.nombre ?? condicion}" no está en el catálogo de la clínica.`,
    )
  }
  return encontrada.id
}

/**
 * Condición del frontend para un estado que llega de la API. Usa el código del catálogo;
 * si no lo reconoce (datos cargados a mano), se guía por el nombre.
 */
export function codigoCondicionDesdeApi(codigoApi: string, nombreApi: string): CodigoCondicion {
  const porCodigo = CONDICIONES_DENTALES.find(
    (c) => c.codigoApi.toUpperCase() === codigoApi.toUpperCase(),
  )
  if (porCodigo) return porCodigo.id

  const nombre = nombreApi.toLowerCase()
  if (nombre.includes('car')) return 'caries'
  if (nombre.includes('obt') || nombre.includes('rest')) return 'obturacion'
  if (nombre.includes('sel')) return 'sellante'
  if (nombre.includes('end')) return 'endodoncia'
  if (nombre.includes('cor')) return 'corona'
  if (nombre.includes('ext')) return 'extraccion'
  if (nombre.includes('aus')) return 'ausente'
  if (nombre.includes('fija')) return 'protesis_fija'
  if (nombre.includes('rem')) return 'protesis_removible'
  return CONDICIONES_DENTALES[0].id
}
