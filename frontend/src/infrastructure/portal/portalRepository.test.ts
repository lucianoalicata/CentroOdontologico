import { describe, expect, it } from 'vitest'
import { aCambiosAtencion } from './portalRepository'

describe('aCambiosAtencion', () => {
  it('aCambiosAtencion_CuandoLlegaLaSuperficie_EntoncesDevuelveLaPiezaYLaCara', () => {
    const grupo = aCambiosAtencion({
      entradaHistoriaClinicaId: 7,
      cambios: [
        {
          estadoPiezaId: 3,
          tipoOdontograma: 'Evolutivo',
          codigoFdi: 11,
          condicionCodigo: 'CAR',
          condicionNombre: 'Caries',
          superficie: 'Incisal',
          etapa: 'Planificado',
          observaciones: 'Profunda',
          fechaRegistro: '2026-11-10T15:00:00Z',
        },
      ],
    })

    expect(grupo.entradaId).toBe(7)
    expect(grupo.cambios[0]).toMatchObject({ pieza: 11, cara: 'O', observaciones: 'Profunda' })
    expect(grupo.cambios[0]).not.toHaveProperty('superficie')
  })
})
