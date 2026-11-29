import type { MarcaOdontograma } from './types';

export const MARCAS_ODONTOGRAMA_PRUEBA: MarcaOdontograma[] = [
  { id: 'm-1', pieza: 16, cara: 'O', condicion: 'caries', etapa: 'Existente', observaciones: 'Caries oclusal media' },
  { id: 'm-2', pieza: 16, cara: 'M', condicion: 'obturacion', etapa: 'Realizado', observaciones: 'Resina compuesta' },
  { id: 'm-3', pieza: 21, cara: 'V', condicion: 'obturacion', etapa: 'Existente' },
  { id: 'm-4', pieza: 24, cara: 'O', condicion: 'sellante', etapa: 'Realizado' },
  { id: 'm-5', pieza: 26, cara: null, condicion: 'corona', etapa: 'Planificado' },
  { id: 'm-6', pieza: 36, cara: null, condicion: 'endodoncia', etapa: 'Realizado' },
  { id: 'm-7', pieza: 36, cara: 'O', condicion: 'obturacion', etapa: 'Realizado' },
  { id: 'm-8', pieza: 46, cara: 'D', condicion: 'caries', etapa: 'Planificado' },
  { id: 'm-9', pieza: 18, cara: null, condicion: 'ausente', etapa: 'Existente' },
  { id: 'm-10', pieza: 48, cara: null, condicion: 'extraccion', etapa: 'Planificado' },
];