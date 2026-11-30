import { describe, expect, it } from 'vitest'
import { cambiaElEmail, errorConfirmacion } from './misDatos'

describe('cambiaElEmail', () => {
  it('cambiaElEmail_CuandoSoloCambianMayusculasOEspacios_EntoncesNoEsOtroEmail', () => {
    expect(cambiaElEmail('juan@correo.test', ' Juan@Correo.test ')).toBe(false)
  })

  it('cambiaElEmail_CuandoEsOtraDireccion_EntoncesDevuelveTrue', () => {
    expect(cambiaElEmail('juan@correo.test', 'otro@correo.test')).toBe(true)
  })
})

describe('errorConfirmacion', () => {
  it('errorConfirmacion_CuandoNoCoinciden_EntoncesDevuelveElMensaje', () => {
    expect(errorConfirmacion('clave123', 'clave124')).not.toBeNull()
    expect(errorConfirmacion('clave123', 'clave123')).toBeNull()
    expect(errorConfirmacion('clave123', '')).toBeNull()
  })
})
