// Correspondencia entre las caras que dibuja el odontograma y las superficies del dominio.
// El SVG trabaja con cinco caras por pieza (V, P/L, M, D, O); la API usa el nombre anatómico
// de la superficie (enum SuperficieDental), que depende de la pieza: la cara interna es palatina
// en el maxilar superior y lingual en el inferior, y la cara central es incisal en las piezas
// anteriores y oclusal en las posteriores.
import { esSuperior, tipoPieza, type CaraDental } from './types'

export type SuperficieApi =
  | 'Vestibular'
  | 'Lingual'
  | 'Palatina'
  | 'Mesial'
  | 'Distal'
  | 'Oclusal'
  | 'Incisal'

const CARA_DE_SUPERFICIE: Record<SuperficieApi, CaraDental> = {
  Vestibular: 'V',
  Lingual: 'L',
  Palatina: 'P',
  Mesial: 'M',
  Distal: 'D',
  Oclusal: 'O',
  Incisal: 'O',
}

/** True para incisivos y caninos (cara central incisal); false para premolares y molares. */
export function esPiezaAnterior(pieza: number): boolean {
  const tipo = tipoPieza(pieza)
  return tipo === 'incisivo' || tipo === 'canino'
}

/** Caras que tiene la pieza en el odontograma, en el orden en que se ofrecen al usuario. */
export function carasDePieza(pieza: number): CaraDental[] {
  return ['V', esSuperior(pieza) ? 'P' : 'L', 'M', 'D', 'O']
}

/** Superficie que la API espera para una cara de la pieza. */
export function superficieParaApi(pieza: number, cara: CaraDental): SuperficieApi {
  switch (cara) {
    case 'V':
      return 'Vestibular'
    case 'P':
      return 'Palatina'
    case 'L':
      return 'Lingual'
    case 'M':
      return 'Mesial'
    case 'D':
      return 'Distal'
    case 'O':
      return esPiezaAnterior(pieza) ? 'Incisal' : 'Oclusal'
  }
}

/** Cara del odontograma para una superficie que llega de la API (null: pieza completa). */
export function caraDesdeApi(superficie: string | null | undefined): CaraDental | null {
  if (!superficie) return null
  return CARA_DE_SUPERFICIE[superficie as SuperficieApi] ?? null
}

/** Nombre de la cara para la pieza indicada ("Oclusal" en un molar, "Incisal" en un incisivo). */
export function nombreCara(pieza: number, cara: CaraDental): string {
  return superficieParaApi(pieza, cara)
}
