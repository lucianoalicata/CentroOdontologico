// Textos de presentación del padrón de pacientes (sin reglas de negocio: esas están en la API).
import type { PacienteDto, VistaPadron } from './types'

export function nombreCompleto(paciente: Pick<PacienteDto, 'apellido' | 'nombre'>): string {
  return `${paciente.apellido}, ${paciente.nombre}`
}

/** Mensaje para una lista sin resultados, según la vista y si hay un texto de búsqueda. */
export function mensajeListaVacia(vista: VistaPadron, filtro: string): string {
  const hayFiltro = filtro.trim().length > 0
  if (vista === 'inactivos') {
    return hayFiltro
      ? 'Ningún paciente dado de baja coincide con la búsqueda.'
      : 'No hay pacientes dados de baja.'
  }
  return hayFiltro
    ? 'No se encontraron pacientes que coincidan con la búsqueda.'
    : 'Todavía no hay pacientes registrados. Usá "Nuevo paciente" para dar el primero de alta.'
}
