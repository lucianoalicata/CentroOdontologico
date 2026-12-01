import { describe, expect, it } from 'vitest'
import { DATOS_CLINICA_PREDETERMINADOS, lineaContacto } from './types'

describe('lineaContacto', () => {
  it('lineaContacto_CuandoHayDatosCargados_EntoncesLosUneEnOrden', () => {
    expect(
      lineaContacto({
        nombre: 'Clínica',
        direccion: 'San Martín 100',
        telefono: '381 444-5555',
        email: null,
        cuit: '20-12345678-6',
      }),
    ).toBe('San Martín 100 · Tel. 381 444-5555 · CUIT 20-12345678-6')
  })

  it('lineaContacto_CuandoNoHayDatos_EntoncesDevuelveVacio', () => {
    expect(lineaContacto(DATOS_CLINICA_PREDETERMINADOS)).toBe('')
  })
})
