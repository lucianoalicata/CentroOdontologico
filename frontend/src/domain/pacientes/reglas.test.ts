import { describe, expect, it } from 'vitest'
import { mensajeListaVacia, nombreCompleto } from './reglas'

describe('nombreCompleto', () => {
  it('nombreCompleto_CuandoTieneApellidoYNombre_EntoncesLosMuestraComoEnElPadron', () => {
    expect(nombreCompleto({ apellido: 'Pérez', nombre: 'Juan' })).toBe('Pérez, Juan')
  })
})

describe('mensajeListaVacia', () => {
  it('mensajeListaVacia_CuandoHayFiltro_EntoncesHablaDeLaBusqueda', () => {
    expect(mensajeListaVacia('activos', 'Quiroga')).toMatch(/coincidan con la búsqueda/)
    expect(mensajeListaVacia('inactivos', '3011')).toMatch(/dado de baja coincide/)
  })

  it('mensajeListaVacia_CuandoNoHayFiltro_EntoncesDescribeElPadronVacio', () => {
    expect(mensajeListaVacia('activos', '  ')).toMatch(/Todavía no hay pacientes/)
    expect(mensajeListaVacia('inactivos', '')).toBe('No hay pacientes dados de baja.')
  })
})
