import { describe, expect, it } from 'vitest'
import { diaSemanaDesdeApi } from './types'

describe('diaSemanaDesdeApi', () => {
  it('diaSemanaDesdeApi_CuandoLlegaElNombreDelEnum_EntoncesDevuelveElNumero', () => {
    expect(diaSemanaDesdeApi('Lunes')).toBe(1)
    expect(diaSemanaDesdeApi('Miercoles')).toBe(3)
    expect(diaSemanaDesdeApi('Domingo')).toBe(7)
  })

  it('diaSemanaDesdeApi_CuandoLlegaUnNumero_EntoncesLoConserva', () => {
    expect(diaSemanaDesdeApi(5)).toBe(5)
  })

  it('diaSemanaDesdeApi_CuandoElValorEsDesconocido_EntoncesLanzaError', () => {
    expect(() => diaSemanaDesdeApi('Feriado')).toThrow(/desconocido/)
  })
})
