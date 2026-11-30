// Tipos puros de dominio para el módulo de Pacientes.

export interface PacienteDto {
  id: number
  nombre: string
  apellido: string
  dni: string
  telefono: string
  fechaNacimiento: string // YYYY-MM-DD (DateOnly)
  domicilio: string | null
  tieneCuentaWeb: boolean
  activo: boolean
  /** Momento de la baja (UTC), si el paciente está dado de baja. */
  fechaBaja: string | null
}

/** Qué parte del padrón se lista: los pacientes activos o los dados de baja. */
export type VistaPadron = 'activos' | 'inactivos'

export interface RegistrarPacienteDto {
  nombre: string
  apellido: string
  dni: string
  telefono: string
  fechaNacimiento: string
  domicilio: string | null
}

export interface ActualizarPacienteDto {
  nombre: string
  apellido: string
  telefono: string
  fechaNacimiento: string
  domicilio: string | null
}

/** Valores para precargar el alta de un paciente (por ejemplo, desde un entre-turno). */
export interface ValoresInicialesPaciente {
  nombre?: string
  apellido?: string
  dni?: string
  telefono?: string
  fechaNacimiento?: string
  domicilio?: string
}

// Deben coincidir con las constantes de PacientePerfil en el dominio del backend.
export const LONGITUD_MAXIMA_PACIENTE = {
  nombre: 100,
  apellido: 100,
  dni: 8,
  telefono: 30,
  domicilio: 200,
} as const
