import { describe, expect, it } from 'vitest'
import {
  cambiosPorEntrada,
  describirUbicacion,
  fechasDeAtenciones,
  historialHasta,
} from './detallePieza'
import type { HistorialPiezaItem } from './types'

function registro(id: number, fechaRegistro: string): HistorialPiezaItem {
  return {
    estadoPiezaId: id,
    tipoOdontograma: 'Evolutivo',
    condicionDentalId: 1,
    condicionCodigo: 'CAR',
    condicionNombre: 'Caries',
    cara: 'O',
    etapa: 'Planificado',
    observaciones: null,
    entradaHistoriaClinicaId: null,
    fechaRegistro,
  }
}

describe('describirUbicacion', () => {
  it('describirUbicacion_CuandoHayCara_EntoncesUsaElNombreAnatomico', () => {
    expect(describirUbicacion(26, 'O')).toBe('Pieza 26 · Oclusal')
    expect(describirUbicacion(11, 'O')).toBe('Pieza 11 · Incisal')
  })

  it('describirUbicacion_CuandoEsLaPiezaCompleta_EntoncesLoIndica', () => {
    expect(describirUbicacion(11, null)).toBe('Pieza 11 · pieza completa')
  })
})

describe('fechasDeAtenciones', () => {
  it('fechasDeAtenciones_CuandoHayVariasElMismoDia_EntoncesLasCuentaYOrdenaDeLaMasReciente', () => {
    expect(fechasDeAtenciones(['2026-11-10', '2026-11-20', '2026-11-10', null])).toEqual([
      { fecha: '2026-11-20', cantidad: 1 },
      { fecha: '2026-11-10', cantidad: 2 },
    ])
  })
})

describe('historialHasta', () => {
  const historial = [registro(2, '2026-11-20'), registro(1, '2026-11-10')]
  const dia = (f: string) => f

  it('historialHasta_CuandoHayFecha_EntoncesIncluyeHastaEseDia', () => {
    expect(historialHasta(historial, '2026-11-10', dia).map((h) => h.estadoPiezaId)).toEqual([1])
  })

  it('historialHasta_CuandoNoHayFecha_EntoncesDevuelveTodo', () => {
    expect(historialHasta(historial, null, dia)).toHaveLength(2)
  })
})

describe('cambiosPorEntrada', () => {
  it('cambiosPorEntrada_CuandoHayGrupos_EntoncesLosIndexaPorEntrada', () => {
    const indice = cambiosPorEntrada([{ entradaId: 7, cambios: [] }])
    expect(indice.get(7)).toEqual([])
    expect(indice.has(8)).toBe(false)
  })
})
