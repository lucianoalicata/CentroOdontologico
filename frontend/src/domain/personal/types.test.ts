import { describe, expect, it } from 'vitest'
import { describirPerfil, esUsuarioActual, etiquetasRoles, type PersonalDto } from './types'

const base: PersonalDto = {
  usuarioId: 5,
  nombre: 'Laura',
  apellido: 'Gómez',
  email: 'laura@clinica.test',
  roles: ['Odontologo'],
  odontologoId: 2,
  matricula: 'MP-1',
  especialidad: 'Ortodoncia',
  secretariaId: null,
  legajo: null,
  activo: true,
  fechaBaja: null,
}

describe('personal', () => {
  it('describirPerfil_CuandoEsOdontologo_EntoncesMuestraMatriculaYEspecialidad', () => {
    expect(describirPerfil(base)).toBe('Matrícula MP-1 · Ortodoncia')
    expect(describirPerfil({ ...base, matricula: null, especialidad: null, legajo: 'L-7' })).toBe(
      'Legajo L-7',
    )
    expect(describirPerfil({ ...base, matricula: null, especialidad: null })).toBe('—')
  })

  it('etiquetasRoles_CuandoTieneVariosRoles_EntoncesLosTraduce', () => {
    expect(etiquetasRoles(['Administrador', 'Odontologo'])).toEqual([
      'Administración',
      'Odontología',
    ])
  })

  it('esUsuarioActual_CuandoCoincideElId_EntoncesDevuelveTrue', () => {
    expect(esUsuarioActual(base, 5)).toBe(true)
    expect(esUsuarioActual(base, 6)).toBe(false)
  })
})
