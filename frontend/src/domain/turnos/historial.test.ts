import { describe, expect, it } from 'vitest'
import { accionesTurnoHistorial, facturacionTurno, filtroInicial } from './historial'

describe('facturacionTurno', () => {
  it('facturacionTurno_SegunSiTieneAtencionYCargo_EntoncesNombraElEstado', () => {
    expect(
      facturacionTurno({ facturado: false, tieneAtencion: true, cobertura: null, saldo: 0 })
        .etiqueta,
    ).toBe('Sin facturar')
    expect(
      facturacionTurno({ facturado: false, tieneAtencion: false, cobertura: null, saldo: 0 })
        .etiqueta,
    ).toBe('Sin atención registrada')
    expect(
      facturacionTurno({ facturado: true, tieneAtencion: true, cobertura: 'OSDE', saldo: 100 })
        .etiqueta,
    ).toBe('OSDE · con saldo')
    expect(
      facturacionTurno({ facturado: true, tieneAtencion: true, cobertura: 'Particular', saldo: 0 })
        .etiqueta,
    ).toBe('Particular · saldado')
  })
})

describe('accionesTurnoHistorial', () => {
  it('accionesTurnoHistorial_CuandoEsOdontologo_EntoncesVeLaAtencionPeroNoVaALaCuenta', () => {
    const a = accionesTurnoHistorial(
      { pacienteId: 1, tieneAtencion: true, estado: 'Finalizado' },
      { esOdontologo: true, gestionaCobros: false },
    )
    expect(a).toEqual({ verAtencion: true, verDetalle: true, irACuenta: false })
  })

  it('accionesTurnoHistorial_CuandoEsSecretaria_EntoncesVaALaCuentaPeroNoALaAtencion', () => {
    const a = accionesTurnoHistorial(
      { pacienteId: 1, tieneAtencion: true, estado: 'Finalizado' },
      { esOdontologo: false, gestionaCobros: true },
    )
    expect(a).toEqual({ verAtencion: false, verDetalle: true, irACuenta: true })
  })

  it('accionesTurnoHistorial_CuandoElTurnoNoTieneFicha_EntoncesNoOfreceAtencionNiCuenta', () => {
    const a = accionesTurnoHistorial(
      { pacienteId: null, tieneAtencion: false, estado: 'Ausente' },
      { esOdontologo: true, gestionaCobros: true },
    )
    expect(a.verAtencion).toBe(false)
    expect(a.irACuenta).toBe(false)
  })
})

describe('filtroInicial', () => {
  it('filtroInicial_EntoncesBuscaFinalizadosEnElRango', () => {
    expect(filtroInicial('2026-11-30', '2026-10-31')).toMatchObject({
      desde: '2026-10-31',
      hasta: '2026-11-30',
      estado: 'Finalizado',
      pageIndex: 1,
    })
  })
})
