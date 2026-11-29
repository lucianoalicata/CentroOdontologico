import { describe, expect, it } from 'vitest'
import { codigoCondicionDesdeApi, idCondicionEnCatalogo } from './condiciones'

const CATALOGO = [
  { id: 7, codigo: 'CAR' },
  { id: 3, codigo: 'SEL' },
]

describe('idCondicionEnCatalogo', () => {
  it('idCondicionEnCatalogo_CuandoElCodigoExiste_EntoncesDevuelveElIdDelBackend', () => {
    expect(idCondicionEnCatalogo('caries', CATALOGO)).toBe(7)
    expect(idCondicionEnCatalogo('sellante', CATALOGO)).toBe(3)
  })

  it('idCondicionEnCatalogo_CuandoLaCondicionNoEstaEnElCatalogo_EntoncesLanzaUnErrorLegible', () => {
    expect(() => idCondicionEnCatalogo('corona', CATALOGO)).toThrow(/Corona/)
  })
})

describe('codigoCondicionDesdeApi', () => {
  it('codigoCondicionDesdeApi_CuandoElCodigoCoincide_EntoncesDevuelveLaCondicionDelFrontend', () => {
    expect(codigoCondicionDesdeApi('PFI', 'Prótesis fija')).toBe('protesis_fija')
    expect(codigoCondicionDesdeApi('car', 'Caries')).toBe('caries')
  })

  it('codigoCondicionDesdeApi_CuandoElCodigoEsDesconocido_EntoncesSeGuiaPorElNombre', () => {
    expect(codigoCondicionDesdeApi('X1', 'Endodoncia previa')).toBe('endodoncia')
  })
})
