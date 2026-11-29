import type { MarcaOdontograma } from './types';

export const MARCAS_ODONTOGRAMA_PRUEBA: MarcaOdontograma[] = [
  {
    id: 'p-1',
    pieza: 16,
    cara: 'O',
    condicion: 'caries',
    etapa: 'Existente',
    observaciones: 'Lesión oclusal en 16',
  },
  {
    id: 'p-2',
    pieza: 24,
    cara: 'M',
    condicion: 'obturacion',
    etapa: 'Realizado',
  },
  {
    id: 'p-3',
    pieza: 36,
    cara: 'O',
    condicion: 'sellante',
    etapa: 'Planificado',
  },
  {
    id: 'p-4',
    pieza: 46,
    cara: null,
    condicion: 'endodoncia',
    etapa: 'Realizado',
  },
];

export const MARCAS_ODONTOGRAMA_TEMPORAL_PRUEBA: MarcaOdontograma[] = [
  {
    id: 't-1',
    pieza: 55,
    cara: 'O',
    condicion: 'caries',
    etapa: 'Existente',
    observaciones: 'Caries oclusal en 55',
  },
  {
    id: 't-2',
    pieza: 64,
    cara: 'M',
    condicion: 'obturacion',
    etapa: 'Realizado',
  },
  {
    id: 't-3',
    pieza: 74,
    cara: 'O',
    condicion: 'sellante',
    etapa: 'Planificado',
  },
  {
    id: 't-4',
    pieza: 85,
    cara: null,
    condicion: 'extraccion',
    etapa: 'Planificado',
    observaciones: 'Reabsorción radicular avanzada',
  },
];