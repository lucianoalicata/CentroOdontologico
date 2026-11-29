import { describe, expect, it } from 'vitest'
import { nombrePeriodo, periodosRecientes } from './reglas'

describe('nombrePeriodo', () => {
  it('nombrePeriodo_CuandoRecibeAnioYMes_EntoncesLoEscribeEnEspanol', () => {
    expect(nombrePeriodo(2026, 11)).toBe('noviembre de 2026')
  })
})

describe('periodosRecientes', () => {
  it('periodosRecientes_CuandoCruzaElAnio_EntoncesRetrocedeAlAnioAnterior', () => {
    const periodos = periodosRecientes(new Date(2026, 1, 15), 3)

    expect(periodos).toEqual([
      { anio: 2026, mes: 2 },
      { anio: 2026, mes: 1 },
      { anio: 2025, mes: 12 },
    ])
  })
})
