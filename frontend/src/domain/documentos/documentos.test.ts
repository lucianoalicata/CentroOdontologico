import { describe, expect, it } from 'vitest'
import type { CargoDto, CuentaCorrienteDto } from '../pagos/types'
import type { EntradaHistoriaClinicaDto } from '../historiaClinica/types'
import {
  buscarPago,
  entradasEnOrdenCronologico,
  numeroComprobante,
  numeroPresupuesto,
  saldoLuegoDelPago,
} from './documentos'

const cargo = {
  id: 7,
  montoPaciente: 3000,
  pagos: [
    {
      id: 12,
      monto: 1000,
      medio: 'Efectivo',
      fecha: '2026-11-20T15:00:00Z',
      registradoPor: 1,
      numeroCuota: null,
    },
    {
      id: 15,
      monto: 500,
      medio: 'Debito',
      fecha: '2026-11-25T15:00:00Z',
      registradoPor: 1,
      numeroCuota: null,
    },
  ],
} as unknown as CargoDto

describe('numeros de documento', () => {
  it('numeroComprobante_CuandoRecibeElId_EntoncesCompletaConCeros', () => {
    expect(numeroComprobante(123)).toBe('R-000123')
    expect(numeroPresupuesto(45)).toBe('P-000045')
  })
})

describe('buscarPago', () => {
  it('buscarPago_CuandoElPagoEsDelPaciente_EntoncesDevuelveSuCargo', () => {
    const cuenta = { cargos: [cargo] } as unknown as CuentaCorrienteDto
    expect(buscarPago(cuenta, 15)?.cargo.id).toBe(7)
    expect(buscarPago(cuenta, 99)).toBeNull()
  })
})

describe('saldoLuegoDelPago', () => {
  it('saldoLuegoDelPago_CuandoHayPagosPosteriores_EntoncesNoLosDescuenta', () => {
    expect(saldoLuegoDelPago(cargo, 12)).toBe(2000)
    expect(saldoLuegoDelPago(cargo, 15)).toBe(1500)
  })
})

describe('entradasEnOrdenCronologico', () => {
  it('entradasEnOrdenCronologico_CuandoLleganDesordenadas_EntoncesOrdenaDeLaMasAntigua', () => {
    const entrada = (id: number, fechaCreacion: string) =>
      ({ id, fechaCreacion }) as EntradaHistoriaClinicaDto
    const ordenadas = entradasEnOrdenCronologico([
      entrada(3, '2026-11-20'),
      entrada(1, '2026-10-01'),
    ])
    expect(ordenadas.map((e) => e.id)).toEqual([1, 3])
  })
})
