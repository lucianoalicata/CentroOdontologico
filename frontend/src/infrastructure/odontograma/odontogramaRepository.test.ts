import { describe, expect, it } from 'vitest'
import type { OdontogramaEstadoApi } from '../../domain/odontograma/types'
import {
  aHistorialPieza,
  aPayloadRegistrarEstado,
  mapearRespuestaAEstado,
} from './odontogramaRepository'

describe('aPayloadRegistrarEstado', () => {
  it('aPayloadRegistrarEstado_CuandoLaMarcaTieneCara_EntoncesEnviaElNombreDeLaSuperficie', () => {
    // Antes se enviaba "O" y la API respondía 400 al no poder convertir $.superficie.
    const payload = aPayloadRegistrarEstado({
      tipoOdontograma: 'Inicial',
      codigoFdi: 16,
      condicionDentalId: 7,
      etapa: 'Existente',
      cara: 'O',
    })

    expect(payload).toEqual({
      tipoOdontograma: 'Inicial',
      codigoFdi: 16,
      condicionDentalId: 7,
      etapa: 'Existente',
      superficie: 'Oclusal',
      observaciones: null,
      entradaHistoriaClinicaId: null,
    })
  })

  it('aPayloadRegistrarEstado_CuandoEsLaCaraCentralDeUnIncisivo_EntoncesEnviaIncisal', () => {
    const payload = aPayloadRegistrarEstado({
      tipoOdontograma: 'Evolutivo',
      codigoFdi: 11,
      condicionDentalId: 7,
      etapa: 'Realizado',
      cara: 'O',
      entradaHistoriaClinicaId: 5,
    })

    expect(payload.superficie).toBe('Incisal')
    expect(payload.entradaHistoriaClinicaId).toBe(5)
  })

  it('aPayloadRegistrarEstado_CuandoEsLaPiezaCompleta_EntoncesLaSuperficieEsNula', () => {
    const payload = aPayloadRegistrarEstado({
      tipoOdontograma: 'Inicial',
      codigoFdi: 46,
      condicionDentalId: 4,
      etapa: 'Realizado',
      cara: null,
      observaciones: 'Tratamiento de conducto',
    })

    expect(payload.superficie).toBeNull()
    expect(payload.observaciones).toBe('Tratamiento de conducto')
  })
})

describe('mapearRespuestaAEstado', () => {
  it('mapearRespuestaAEstado_CuandoLlegaUnaSuperficie_EntoncesLaTraduceALaCaraDelDibujo', () => {
    const api: OdontogramaEstadoApi = {
      id: 1,
      pacienteId: 3,
      tipo: 'Inicial',
      estaCerrado: false,
      fechaCierre: null,
      cerradoPor: null,
      admiteRegistros: true,
      motivoSoloLectura: null,
      piezas: [
        {
          codigoFdi: 21,
          estados: [
            {
              id: 100,
              condicionDentalId: 7,
              condicionCodigo: 'CAR',
              condicionNombre: 'Caries',
              superficie: 'Incisal',
              etapa: 'Existente',
              observaciones: null,
              entradaHistoriaClinicaId: null,
              fechaCreacion: '2026-11-30T12:00:00Z',
            },
          ],
        },
      ],
    }

    const resultado = mapearRespuestaAEstado(api)

    expect(resultado.admiteRegistros).toBe(true)
    expect(resultado.marcas).toEqual([
      {
        id: '100',
        pieza: 21,
        cara: 'O',
        condicion: 'caries',
        etapa: 'Existente',
        observaciones: undefined,
      },
    ])
  })
})

describe('aHistorialPieza', () => {
  it('aHistorialPieza_CuandoLlegaLaSuperficie_EntoncesDevuelveLaCara', () => {
    const item = aHistorialPieza({
      estadoPiezaId: 1,
      tipoOdontograma: 'Evolutivo',
      condicionDentalId: 7,
      condicionCodigo: 'CAR',
      condicionNombre: 'Caries',
      superficie: 'Lingual',
      etapa: 'Planificado',
      observaciones: null,
      entradaHistoriaClinicaId: null,
      fechaRegistro: '2026-11-30T12:00:00Z',
    })

    expect(item.cara).toBe('L')
    expect('superficie' in item).toBe(false)
  })
})
