import { describe, expect, it } from 'vitest'
import { carasDePieza, caraDesdeApi, nombreCara, superficieParaApi } from './superficies'

describe('superficieParaApi', () => {
  it('superficieParaApi_CuandoLaCaraEsCentralEnUnMolar_EntoncesEsOclusal', () => {
    expect(superficieParaApi(16, 'O')).toBe('Oclusal')
    expect(superficieParaApi(85, 'O')).toBe('Oclusal')
  })

  it('superficieParaApi_CuandoLaCaraEsCentralEnUnaPiezaAnterior_EntoncesEsIncisal', () => {
    expect(superficieParaApi(11, 'O')).toBe('Incisal')
    expect(superficieParaApi(43, 'O')).toBe('Incisal')
    expect(superficieParaApi(52, 'O')).toBe('Incisal')
  })

  it('superficieParaApi_CuandoLaCaraEsLateral_EntoncesUsaElNombreDelEnumDeLaApi', () => {
    expect(superficieParaApi(24, 'M')).toBe('Mesial')
    expect(superficieParaApi(24, 'D')).toBe('Distal')
    expect(superficieParaApi(24, 'V')).toBe('Vestibular')
    expect(superficieParaApi(24, 'P')).toBe('Palatina')
    expect(superficieParaApi(36, 'L')).toBe('Lingual')
  })
})

describe('caraDesdeApi', () => {
  it('caraDesdeApi_CuandoLlegaUnaSuperficie_EntoncesDevuelveLaCaraDelDibujo', () => {
    expect(caraDesdeApi('Oclusal')).toBe('O')
    expect(caraDesdeApi('Incisal')).toBe('O')
    expect(caraDesdeApi('Palatina')).toBe('P')
    expect(caraDesdeApi('Lingual')).toBe('L')
  })

  it('caraDesdeApi_CuandoNoHaySuperficie_EntoncesEsLaPiezaCompleta', () => {
    expect(caraDesdeApi(null)).toBeNull()
    expect(caraDesdeApi(undefined)).toBeNull()
    expect(caraDesdeApi('Desconocida')).toBeNull()
  })
})

describe('carasDePieza', () => {
  it('carasDePieza_CuandoLaPiezaEsSuperior_EntoncesLaCaraInternaEsPalatina', () => {
    expect(carasDePieza(16)).toEqual(['V', 'P', 'M', 'D', 'O'])
    expect(carasDePieza(61)).toContain('P')
  })

  it('carasDePieza_CuandoLaPiezaEsInferior_EntoncesLaCaraInternaEsLingual', () => {
    expect(carasDePieza(36)).toEqual(['V', 'L', 'M', 'D', 'O'])
    expect(carasDePieza(84)).not.toContain('P')
  })
})

describe('nombreCara', () => {
  it('nombreCara_CuandoLaCaraEsCentral_EntoncesDependeDeLaPieza', () => {
    expect(nombreCara(46, 'O')).toBe('Oclusal')
    expect(nombreCara(21, 'O')).toBe('Incisal')
  })
})
