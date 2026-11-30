import type { SuperficieApi } from './superficies'

export type CaraDental = 'V' | 'P' | 'L' | 'M' | 'D' | 'O'
export type TipoPieza = 'incisivo' | 'canino' | 'premolar' | 'molar'
export type Denticion = 'permanente' | 'temporal'
export type EtapaPieza = 'Existente' | 'Planificado' | 'Realizado'

export type CodigoCondicion =
  | 'caries'
  | 'obturacion'
  | 'endodoncia'
  | 'corona'
  | 'extraccion'
  | 'ausente'
  | 'protesis_fija'
  | 'protesis_removible'
  | 'sellante'

export interface DefinicionCondicion {
  id: CodigoCondicion
  /** Código de la condición en el catálogo del backend (CondicionesDentalesSeeder). */
  codigoApi: string
  nombre: string
  signo: string
  porCara: boolean
  color: string
}

export interface MarcaOdontograma {
  id?: string
  pieza: number
  cara: CaraDental | null
  condicion: CodigoCondicion
  etapa: EtapaPieza
  observaciones?: string
}

export const CUADRANTES_PERMANENTE = {
  superiorDerecho: [18, 17, 16, 15, 14, 13, 12, 11],
  superiorIzquierdo: [21, 22, 23, 24, 25, 26, 27, 28],
  inferiorDerecho: [48, 47, 46, 45, 44, 43, 42, 41],
  inferiorIzquierdo: [31, 32, 33, 34, 35, 36, 37, 38],
} as const

export const CUADRANTES_TEMPORAL = {
  superiorDerecho: [55, 54, 53, 52, 51],
  superiorIzquierdo: [61, 62, 63, 64, 65],
  inferiorDerecho: [85, 84, 83, 82, 81],
  inferiorIzquierdo: [71, 72, 73, 74, 75],
} as const

/** Debe coincidir con EstadoPieza.LongitudMaximaObservaciones en el dominio del backend. */
export const LONGITUD_MAXIMA_OBSERVACIONES = 500

export type SugerenciaDenticion = 'permanente' | 'temporal' | 'mixta'

export function denticionSugerida(edadPaciente: number | null | undefined): SugerenciaDenticion {
  if (edadPaciente === null || edadPaciente === undefined || Number.isNaN(edadPaciente)) {
    return 'permanente'
  }
  if (edadPaciente <= 6) return 'temporal'
  if (edadPaciente <= 12) return 'mixta'
  return 'permanente'
}

export const CONDICIONES_DENTALES: DefinicionCondicion[] = [
  { id: 'caries', codigoApi: 'CAR', nombre: 'Caries', signo: 'C', porCara: true, color: '#e03131' },
  {
    id: 'obturacion',
    codigoApi: 'OBT',
    nombre: 'Obturación / Restauración',
    signo: 'OB',
    porCara: true,
    color: '#1971c2',
  },
  {
    id: 'sellante',
    codigoApi: 'SEL',
    nombre: 'Sellante',
    signo: 'SE',
    porCara: true,
    color: '#0ca678',
  },
  {
    id: 'endodoncia',
    codigoApi: 'END',
    nombre: 'Endodoncia',
    signo: 'TC',
    porCara: false,
    color: '#7950f2',
  },
  {
    id: 'corona',
    codigoApi: 'COR',
    nombre: 'Corona',
    signo: 'O',
    porCara: false,
    color: '#f08c00',
  },
  {
    id: 'extraccion',
    codigoApi: 'EXT',
    nombre: 'Extracción indicada',
    signo: '=',
    porCara: false,
    color: '#c92a2a',
  },
  {
    id: 'ausente',
    codigoApi: 'AUS',
    nombre: 'Pieza ausente',
    signo: 'X',
    porCara: false,
    color: '#495057',
  },
  {
    id: 'protesis_fija',
    codigoApi: 'PFI',
    nombre: 'Prótesis fija',
    signo: '▭',
    porCara: false,
    color: '#0b7285',
  },
  {
    id: 'protesis_removible',
    codigoApi: 'PRE',
    nombre: 'Prótesis removible',
    signo: '⊓',
    porCara: false,
    color: '#5f3dc4',
  },
]

export const COLOR_ETAPA: Record<EtapaPieza, string> = {
  Existente: '#e03131',
  Planificado: '#1971c2',
  Realizado: '#2b8a3e',
}

export function condicionPorId(id: CodigoCondicion): DefinicionCondicion {
  return CONDICIONES_DENTALES.find((c) => c.id === id) ?? CONDICIONES_DENTALES[0]
}

export function esSuperior(pieza: number): boolean {
  const c = Math.floor(pieza / 10)
  return c === 1 || c === 2 || c === 5 || c === 6
}

export function esLadoDerecho(pieza: number): boolean {
  const c = Math.floor(pieza / 10)
  return c === 1 || c === 4 || c === 5 || c === 8
}

export function tipoPieza(pieza: number): TipoPieza {
  const c = Math.floor(pieza / 10)
  const d = pieza % 10
  const temporal = c >= 5
  if (d === 1 || d === 2) return 'incisivo'
  if (d === 3) return 'canino'
  if (!temporal && (d === 4 || d === 5)) return 'premolar'
  return 'molar'
}

export type TipoOdontogramaApi = 'Inicial' | 'Evolutivo'

/** Registro del historial de una pieza, con la cara ya traducida al dibujo del odontograma. */
export interface HistorialPiezaItem {
  estadoPiezaId: number
  tipoOdontograma: TipoOdontogramaApi
  condicionDentalId: number
  condicionCodigo: string
  condicionNombre: string
  cara: CaraDental | null
  etapa: EtapaPieza
  observaciones: string | null
  entradaHistoriaClinicaId: number | null
  fechaRegistro: string
}

/** Estado a registrar en una pieza, expresado con la cara del dibujo del odontograma. */
export interface NuevoEstadoPieza {
  tipoOdontograma: TipoOdontogramaApi
  codigoFdi: number
  condicionDentalId: number
  etapa: EtapaPieza
  cara: CaraDental | null
  observaciones?: string | null
  entradaHistoriaClinicaId?: number | null
}

/** Cuerpo de POST /api/odontograma/pacientes/{id}/piezas/estados. */
export interface RegistrarEstadoPiezaPayload {
  tipoOdontograma: TipoOdontogramaApi
  codigoFdi: number
  condicionDentalId: number
  etapa: EtapaPieza
  /** Nombre de la superficie tal como lo espera la API (enum SuperficieDental). */
  superficie?: SuperficieApi | null
  observaciones?: string | null
  entradaHistoriaClinicaId?: number | null
}

export interface OdontogramaEstadoApi {
  id: number
  pacienteId: number
  tipo: TipoOdontogramaApi
  estaCerrado: boolean
  fechaCierre: string | null
  cerradoPor: number | null
  /** Lo decide el dominio: el inicial hasta que se cierra, el evolutivo después de cerrar el inicial. */
  admiteRegistros: boolean
  motivoSoloLectura: string | null
  piezas: {
    codigoFdi: number
    estados: {
      id: number
      condicionDentalId: number
      condicionCodigo: string
      condicionNombre: string
      superficie: SuperficieApi | null
      etapa: EtapaPieza
      observaciones: string | null
      entradaHistoriaClinicaId: number | null
      fechaCreacion: string
    }[]
  }[]
}

/** Registro del historial de una pieza tal como lo devuelve la API. */
export interface HistorialPiezaApi extends Omit<HistorialPiezaItem, 'cara'> {
  superficie: SuperficieApi | null
}
