import { apiClient } from '../http/apiClient';
import { parsearError } from '../http/errorParser';
import {
  CONDICIONES_DENTALES,
  type CaraDental,
  type CodigoCondicion,
  type HistorialPiezaItem,
  type MarcaOdontograma,
  type OdontogramaEstadoApi,
  type RegistrarEstadoPiezaPayload,
  type TipoOdontogramaApi,
} from '../../domain/odontograma/types';

export interface OdontogramaCargado {
  id: number;
  pacienteId: number;
  tipo: TipoOdontogramaApi;
  estaCerrado: boolean;
  marcas: MarcaOdontograma[];
}

export interface IOdontogramaRepository {
  obtenerOdontograma(
    pacienteId: number,
    tipo: TipoOdontogramaApi,
  ): Promise<OdontogramaCargado>;
  registrarEstadoPieza(
    pacienteId: number,
    payload: RegistrarEstadoPiezaPayload,
  ): Promise<OdontogramaCargado>;
  obtenerHistorialPieza(
    pacienteId: number,
    codigoFdi: number,
  ): Promise<HistorialPiezaItem[]>;
}

function resolverCodigoCondicion(
  codigoApi: string,
  nombreApi: string,
): CodigoCondicion {
  const normalizado = `${codigoApi} ${nombreApi}`.toLowerCase();
  if (normalizado.includes('car')) return 'caries';
  if (normalizado.includes('obt') || normalizado.includes('rest')) return 'obturacion';
  if (normalizado.includes('sel')) return 'sellante';
  if (normalizado.includes('end')) return 'endodoncia';
  if (normalizado.includes('cor')) return 'corona';
  if (normalizado.includes('ext')) return 'extraccion';
  if (normalizado.includes('aus')) return 'ausente';
  if (normalizado.includes('fija')) return 'protesis_fija';
  if (normalizado.includes('rem')) return 'protesis_removible';
  return CONDICIONES_DENTALES[0].id;
}

export function resolverCondicionDentalId(condicion: CodigoCondicion): number {
  const indice = CONDICIONES_DENTALES.findIndex((c) => c.id === condicion);
  return indice >= 0 ? indice + 1 : 1;
}

function mapearRespuestaAEstado(data: OdontogramaEstadoApi): OdontogramaCargado {
  const marcas: MarcaOdontograma[] = [];

  for (const pieza of data.piezas ?? []) {
    for (const estado of pieza.estados ?? []) {
      marcas.push({
        id: String(estado.id),
        pieza: pieza.codigoFdi,
        cara: (estado.superficie as CaraDental | null) ?? null,
        condicion: resolverCodigoCondicion(
          estado.condicionCodigo,
          estado.condicionNombre,
        ),
        etapa: estado.etapa,
        observaciones: estado.observaciones ?? undefined,
      });
    }
  }

  return {
    id: data.id,
    pacienteId: data.pacienteId,
    tipo: data.tipo,
    estaCerrado: data.estaCerrado,
    marcas,
  };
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
      );
      return mapearRespuestaAEstado(data);
    } catch (error) {
      throw new Error(parsearError(error), { cause: error });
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
      );
      return mapearRespuestaAEstado(data);
    } catch (error) {
      throw new Error(parsearError(error), { cause: error });
    }
  },

  async obtenerHistorialPieza(
    pacienteId: number,
    codigoFdi: number,
  ): Promise<HistorialPiezaItem[]> {
    try {
      const { data } = await apiClient.get<HistorialPiezaItem[]>(
        `/api/odontograma/pacientes/${pacienteId}/piezas/${codigoFdi}/historial`,
      );
      return data;
    } catch (error) {
      throw new Error(parsearError(error), { cause: error });
    }
  },
};