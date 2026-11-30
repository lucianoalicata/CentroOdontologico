import { describe, expect, it } from 'vitest'
import { pestanaInicial, pestanasFicha, separarTurnos, type TurnoFichaDto } from './ficha'

describe('pestanasFicha', () => {
  it('pestanasFicha_CuandoEsSecretaria_EntoncesNoIncluyeLasClinicas', () => {
    expect(pestanasFicha(['Secretaria'])).toEqual(['datos', 'turnos', 'cuenta', 'presupuestos'])
  })

  it('pestanasFicha_CuandoEsOdontologoOAdministrador_EntoncesIncluyeHistoriaYOdontograma', () => {
    expect(pestanasFicha(['Odontologo'])).toContain('historia')
    expect(pestanasFicha(['Administrador'])).toContain('odontograma')
  })
})

describe('pestanaInicial', () => {
  it('pestanaInicial_CuandoLaPedidaNoEstaPermitida_EntoncesVuelveADatos', () => {
    expect(pestanaInicial('historia', pestanasFicha(['Secretaria']))).toBe('datos')
    expect(pestanaInicial('cuenta', pestanasFicha(['Secretaria']))).toBe('cuenta')
    expect(pestanaInicial(null, pestanasFicha(['Secretaria']))).toBe('datos')
  })
})

describe('separarTurnos', () => {
  it('separarTurnos_CuandoHayAmbos_EntoncesLosSeparaConservandoElOrden', () => {
    const turno = (id: number, esProximo: boolean): TurnoFichaDto => ({
      id,
      tipo: 'Programado',
      estado: 'Pendiente',
      fecha: '2026-12-01',
      horaInicio: '09:00',
      horaFin: '09:30',
      odontologoId: 1,
      odontologo: 'Díaz, Carolina',
      motivo: null,
      esProximo,
    })
    const { proximos, anteriores } = separarTurnos([
      turno(2, true),
      turno(3, true),
      turno(1, false),
    ])
    expect(proximos.map((t) => t.id)).toEqual([2, 3])
    expect(anteriores.map((t) => t.id)).toEqual([1])
  })
})
