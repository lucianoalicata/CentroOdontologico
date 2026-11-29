import { describe, expect, it } from 'vitest'
import type { AfiliacionDto } from '../obrasSociales/types'
import { accionesCargo, estadoCargo, montoPaciente, opcionesCobertura } from './reglas'
import type { CargoDto } from './types'

function cargo(parcial: Partial<CargoDto> = {}): CargoDto {
  return {
    id: 1,
    pacienteId: 10,
    fecha: '2026-11-30',
    concepto: 'Atención',
    origen: 'Atencion',
    turnoId: null,
    entradaHistoriaClinicaId: 5,
    presupuestoId: null,
    obraSocialId: null,
    obraSocialNombre: null,
    numeroAfiliado: null,
    porcentajeCobertura: 0,
    total: 1000,
    montoObraSocial: 0,
    montoPaciente: 1000,
    pagado: 0,
    saldo: 1000,
    estaSaldado: false,
    anulado: false,
    motivoAnulacion: null,
    items: [],
    cuotas: [],
    pagos: [],
    ...parcial,
  }
}

describe('estadoCargo', () => {
  it('estadoCargo_CuandoEstaAnuladoOSaldado_EntoncesLoInforma', () => {
    expect(estadoCargo(cargo({ anulado: true }))).toBe('Anulado')
    expect(estadoCargo(cargo({ estaSaldado: true, saldo: 0 }))).toBe('Saldado')
    expect(estadoCargo(cargo())).toBe('ConDeuda')
  })
})

describe('accionesCargo', () => {
  it('accionesCargo_CuandoTienePagos_EntoncesNoSePuedeFinanciarNiAnular', () => {
    const pagado = cargo({
      pagado: 100,
      saldo: 900,
      pagos: [
        {
          id: 1,
          monto: 100,
          medio: 'Efectivo',
          fecha: '2026-11-30T13:00:00Z',
          registradoPor: 1,
          numeroCuota: null,
        },
      ],
    })

    expect(accionesCargo(pagado)).toEqual({
      puedePagar: true,
      puedeFinanciar: false,
      puedeAnular: false,
    })
  })

  it('accionesCargo_CuandoEstaAnulado_EntoncesNoHayAcciones', () => {
    expect(accionesCargo(cargo({ anulado: true }))).toEqual({
      puedePagar: false,
      puedeFinanciar: false,
      puedeAnular: false,
    })
  })
})

describe('opcionesCobertura', () => {
  it('opcionesCobertura_CuandoHayAfiliacionSinVerificar_EntoncesLaMuestraDeshabilitada', () => {
    const afiliacion = {
      id: 7,
      obraSocialNombre: 'OSDE',
      porcentajeCobertura: 80,
      numeroAfiliado: '612345',
      puedeFacturarse: false,
    } as AfiliacionDto

    const opciones = opcionesCobertura([afiliacion])

    expect(opciones[0]).toMatchObject({ value: '', disabled: false })
    expect(opciones[1]).toMatchObject({ value: '7', disabled: true })
    expect(opciones[1].label).toContain('sin verificar')
  })
})

describe('montoPaciente', () => {
  it('montoPaciente_CuandoHayCobertura_EntoncesCoincideConElRedondeoDelBackend', () => {
    expect(montoPaciente(10001, 70)).toBe(3000.3)
    expect(montoPaciente(56000, 80)).toBe(11200)
  })
})
