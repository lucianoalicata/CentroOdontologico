export type RolPersonal = 'Administrador' | 'Secretaria' | 'Odontologo'

/** Integrante del personal (GET /api/personal). */
export interface PersonalDto {
  usuarioId: number
  nombre: string
  apellido: string
  email: string
  roles: RolPersonal[]
  odontologoId: number | null
  matricula: string | null
  especialidad: string | null
  secretariaId: number | null
  legajo: string | null
  activo: boolean
  fechaBaja: string | null
}

export interface AltaOdontologoDto {
  nombre: string
  apellido: string
  email: string
  password: string
  matricula: string
  especialidad: string
}

export interface AltaSecretariaDto {
  nombre: string
  apellido: string
  email: string
  password: string
  legajo: string
}

export type TipoAlta = 'odontologo' | 'secretaria'

const ETIQUETA_ROL: Record<RolPersonal, string> = {
  Administrador: 'Administración',
  Secretaria: 'Secretaría',
  Odontologo: 'Odontología',
}

export function etiquetasRoles(roles: RolPersonal[]): string[] {
  return roles.map((r) => ETIQUETA_ROL[r])
}

/** Dato del perfil para la tabla: matrícula y especialidad, o legajo. */
export function describirPerfil(p: PersonalDto): string {
  const partes = [
    p.matricula ? `Matrícula ${p.matricula}` : null,
    p.especialidad,
    p.legajo ? `Legajo ${p.legajo}` : null,
  ].filter(Boolean)
  return partes.length > 0 ? partes.join(' · ') : '—'
}

/** El administrador no se da de baja ni restablece su contraseña desde la gestión del personal. */
export function esUsuarioActual(p: PersonalDto, usuarioId: number | undefined): boolean {
  return usuarioId !== undefined && p.usuarioId === usuarioId
}
