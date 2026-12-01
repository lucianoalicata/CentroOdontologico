import { describe, expect, it } from 'vitest'
import { totalesSaldos, type SaldoPacienteDto } from './types'

describe('totalesSaldos', () => {
  it('totalesSaldos_CuandoHayVariosPacientes_EntoncesSumaSaldoYVencido', () => {
    const fila = (saldo: number, montoVencido: number) =>
      ({ saldo, montoVencido }) as SaldoPacienteDto
    expect(totalesSaldos([fila(2000, 1000), fila(500, 0)])).toEqual({ saldo: 2500, vencido: 1000 })
  })
})
