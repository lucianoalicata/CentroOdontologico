import { AxiosError, AxiosHeaders } from 'axios'
import { describe, expect, it } from 'vitest'
import { parsearError } from './errorParser'

function errorDeApi(status: number, data: unknown): AxiosError {
  const config = { headers: new AxiosHeaders() }
  return new AxiosError('error', 'ERR_BAD_REQUEST', config, null, {
    status,
    statusText: '',
    headers: {},
    config,
    data,
  })
}

describe('parsearError', () => {
  it('parsearError_CuandoLaApiLimitaLosIntentos_EntoncesMuestraElDetalleConLaEspera', () => {
    const error = errorDeApi(429, {
      title: 'Demasiados intentos',
      detail: 'Hiciste demasiados intentos. Volvé a probar en 42 segundos.',
    })
    expect(parsearError(error)).toBe('Hiciste demasiados intentos. Volvé a probar en 42 segundos.')
  })

  it('parsearError_CuandoNoHayRespuesta_EntoncesInformaElProblemaDeConexion', () => {
    const error = new AxiosError('Network Error', 'ERR_NETWORK', { headers: new AxiosHeaders() })
    expect(parsearError(error)).toContain('No se pudo conectar')
  })
})
