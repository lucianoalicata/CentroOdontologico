import { apiClient } from '../http/apiClient'
import { parsearError } from '../http/errorParser'
import {
  codigoCondicionDesdeApi,
  type CondicionCatalogo,
} from '../../domain/odontograma/condiciones'
import { caraDesdeApi, superficieParaApi } from '../../domain/odontograma/superficies'
import type {
  HistorialPiezaApi,
  HistorialPiezaItem,
  MarcaOdontograma,
  NuevoEstadoPieza,
  OdontogramaEstadoApi,
  RegistrarEstadoPiezaPayload,
  TipoOdontogramaApi,
} from '../../domain/odontograma/types'

export interface OdontogramaCargado {
  id: number
  pacienteId: number
  tipo: TipoOdontogramaApi
  estaCerrado: boolean
  admiteRegistros: boolean
  motivoSoloLectura: string | null
  marcas: MarcaOdontograma[]
}

export interface IOdontogramaRepository {
  /** Con `hasta` (YYYY-MM-DD), el estado al final de ese día, en modo lectura. */
  obtenerOdontograma(
    pacienteId: number,
    tipo: TipoOdontogramaApi,
    hasta?: string,
  ): Promise<OdontogramaCargado>
  registrarEstadoPieza(pacienteId: number, estado: NuevoEstadoPieza): Promise<OdontogramaCargado>
  /** Quita un registro cargado por error (solo en el inicial abierto). */
  quitarEstadoPieza(
    pacienteId: number,
    codigoFdi: number,
    estadoId: number,
  ): Promise<OdontogramaCargado>
  cerrarInicial(pacienteId: number): Promise<OdontogramaCargado>
  obtenerHistorialPieza(pacienteId: number, codigoFdi: number): Promise<HistorialPiezaItem[]>
  /** Catálogo de condiciones del backend (se consulta una vez por sesión). */
  listarCondiciones(): Promise<CondicionCatalogo[]>
}

let catalogoCondiciones: Promise<CondicionCatalogo[]> | null = null

/** Cuerpo que espera la API: la cara del dibujo se traduce a la superficie anatómica de la pieza. */
export function aPayloadRegistrarEstado(estado: NuevoEstadoPieza): RegistrarEstadoPiezaPayload {
  return {
    tipoOdontograma: estado.tipoOdontograma,
    codigoFdi: estado.codigoFdi,
    condicionDentalId: estado.condicionDentalId,
    etapa: estado.etapa,
    superficie: estado.cara ? superficieParaApi(estado.codigoFdi, estado.cara) : null,
    observaciones: estado.observaciones ?? null,
    entradaHistoriaClinicaId: estado.entradaHistoriaClinicaId ?? null,
  }
}

export function aHistorialPieza(item: HistorialPiezaApi): HistorialPiezaItem {
  const { superficie, ...resto } = item
  return { ...resto, cara: caraDesdeApi(superficie) }
}

export function mapearRespuestaAEstado(data: OdontogramaEstadoApi): OdontogramaCargado {
  const marcas: MarcaOdontograma[] = []

  for (const pieza of data.piezas ?? []) {
    for (const estado of pieza.estados ?? []) {
      marcas.push({
        id: String(estado.id),
        pieza: pieza.codigoFdi,
        cara: caraDesdeApi(estado.superficie),
        condicion: codigoCondicionDesdeApi(estado.condicionCodigo, estado.condicionNombre),
        etapa: estado.etapa,
        observaciones: estado.observaciones ?? undefined,
      })
    }
  }

  return {
    id: data.id,
    pacienteId: data.pacienteId,
    tipo: data.tipo,
    estaCerrado: data.estaCerrado,
    admiteRegistros: data.admiteRegistros,
    motivoSoloLectura: data.motivoSoloLectura,
    marcas,
  }
}

export const odontogramaRepository: IOdontogramaRepository = {
  async obtenerOdontograma(
    pacienteId: number,
    tipo: TipoOdontogramaApi,
    hasta?: string,
  ): Promise<OdontogramaCargado> {
    try {
      const { data } = await apiClient.get<OdontogramaEstadoApi>(
        `/api/odontograma/pacientes/${pacienteId}`,
        { params: { tipo, hasta } },
      )
      return mapearRespuestaAEstado(data)
    } catch (error) {
      throw new Error(parsearError(error), { cause: error })
    }
  },

  async registrarEstadoPieza(
    pacienteId: number,
    estado: NuevoEstadoPieza,
  ): Promise<OdontogramaCargado> {
    try {
      const { data } = await apiClient.post<OdontogramaEstadoApi>(
        `/api/odontograma/pacientes/${pacienteId}/piezas/estados`,
        aPayloadRegistrarEstado(estado),
      )
      return mapearRespuestaAEstado(data)
    } catch (error) {
      throw new Error(parsearError(error), { cause: error })
    }
  },

  async quitarEstadoPieza(
    pacienteId: number,
    codigoFdi: number,
    estadoId: number,
  ): Promise<OdontogramaCargado> {
    try {
      const { data } = await apiClient.delete<OdontogramaEstadoApi>(
        `/api/odontograma/pacientes/${pacienteId}/inicial/piezas/${codigoFdi}/estados/${estadoId}`,
      )
      return mapearRespuestaAEstado(data)
    } catch (error) {
      throw new Error(parsearError(error), { cause: error })
    }
  },

  async cerrarInicial(pacienteId: number): Promise<OdontogramaCargado> {
    try {
      const { data } = await apiClient.post<OdontogramaEstadoApi>(
        `/api/odontograma/pacientes/${pacienteId}/inicial/cerrar`,
      )
      return mapearRespuestaAEstado(data)
    } catch (error) {
      throw new Error(parsearError(error), { cause: error })
    }
  },

  async obtenerHistorialPieza(
    pacienteId: number,
    codigoFdi: number,
  ): Promise<HistorialPiezaItem[]> {
    try {
      const { data } = await apiClient.get<HistorialPiezaApi[]>(
        `/api/odontograma/pacientes/${pacienteId}/piezas/${codigoFdi}/historial`,
      )
      return data.map(aHistorialPieza)
    } catch (error) {
      throw new Error(parsearError(error), { cause: error })
    }
  },

  listarCondiciones(): Promise<CondicionCatalogo[]> {
    catalogoCondiciones ??= apiClient
      .get<CondicionCatalogo[]>('/api/odontograma/condiciones')
      .then(({ data }) => data)
      .catch((error: unknown) => {
        catalogoCondiciones = null
        throw new Error(parsearError(error), { cause: error })
      })
    return catalogoCondiciones
  },
}
