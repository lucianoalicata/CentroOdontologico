import { createContext } from 'react'
import type { Credenciales, RegistroPaciente, Rol, UsuarioSesion } from '../domain/auth/types'

export interface AuthContextValor {
  usuario: UsuarioSesion | null
  /** true mientras se restaura la sesión al abrir la aplicación */
  cargando: boolean
  login: (credenciales: Credenciales) => Promise<UsuarioSesion>
  /** Crea la cuenta web de un paciente e inicia la sesión */
  registrarPaciente: (registro: RegistroPaciente) => Promise<UsuarioSesion>
  /** Vuelve a leer los datos de la sesión desde la API */
  refrescarSesion: () => Promise<void>
  logout: () => void
  /** true si el usuario tiene al menos uno de los roles indicados */
  tieneRol: (...roles: Rol[]) => boolean
}

export const AuthContext = createContext<AuthContextValor | null>(null)
