import { apiClient } from '../http/apiClient'
import { parsearError } from '../http/errorParser'
import {
  codigoCondicionDesdeApi,
  type CondicionCatalogo,
} from '../../domain/odontograma/condiciones'
import {
  type CaraDental,
  type HistorialPiezaItem,
  type MarcaOdontograma,
  type OdontogramaEstadoApi,
  type RegistrarEstadoPiezaPayload,
  type TipoOdontogramaApi,
} from '../../domain/odontograma/types'

export interface OdontogramaCargado {
  id: number
  pacienteId: number
  tipo: TipoOdontogramaApi
  estaCerrado: boolean
  marcas: MarcaOdontograma[]
}

export interface IOdontogramaRepository {
  obtenerOdontograma(pacienteId: number, tipo: TipoOdontogramaApi): Promise<OdontogramaCargado>
  registrarEstadoPieza(
    pacienteId: number,
    payload: RegistrarEstadoPiezaPayload,
  ): Promise<OdontogramaCargado>
  obtenerHistorialPieza(pacienteId: number, codigoFdi: number): Promise<HistorialPiezaItem[]>
  /** Catálogo de condiciones del backend (se consulta una vez por sesión). */
  listarCondiciones(): Promise<CondicionCatalogo[]>
}

let catalogoCondiciones: Promise<CondicionCatalogo[]> | null = null

function mapearRespuestaAEstado(data: OdontogramaEstadoApi): OdontogramaCargado {
  const marcas: MarcaOdontograma[] = []

  for (const pieza of data.piezas ?? []) {
    for (const estado of pieza.estados ?? []) {
      marcas.push({
        id: String(estado.id),
        pieza: pieza.codigoFdi,
        cara: (estado.superficie as CaraDental | null) ?? null,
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
    marcas,
  }
}

export const odontogramaRepository: IOdontogramaRepository = {
  async obtenerOdontograma(
    pacienteId: number,
    tipo: TipoOdontogramaApi,
  ): Promise<OdontogramaCargado> {
    try {
      const { data } = await apiClient.get<OdontogramaEstadoApi>(
        `/api/odontograma/pacientes/${pacienteId}`,
        { params: { tipo } },
      )
      return mapearRespuestaAEstado(data)
    } catch (error) {
      throw new Error(parsearError(error), { cause: error })
    }
  },

  async registrarEstadoPieza(
    pacienteId: number,
    payload: RegistrarEstadoPiezaPayload,
  ): Promise<OdontogramaCargado> {
    try {
      const { data } = await apiClient.post<OdontogramaEstadoApi>(
        `/api/odontograma/pacientes/${pacienteId}/piezas/estados`,
        payload,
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
      const { data } = await apiClient.get<HistorialPiezaItem[]>(
        `/api/odontograma/pacientes/${pacienteId}/piezas/${codigoFdi}/historial`,
      )
      return data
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
