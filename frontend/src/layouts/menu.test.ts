import { describe, expect, it } from 'vitest'
import { RUTAS } from '../routes/rutas'
import { itemActivo, menuParaRoles } from './menu'

describe('menuParaRoles', () => {
  it('menuParaRoles_CuandoTieneVariosRoles_EntoncesUneLasPantallasSinRepetir', () => {
    const items = menuParaRoles(['Secretaria', 'Administrador'])
    const pacientes = items.filter((i) => i.ruta === RUTAS.pacientes)
    expect(pacientes).toHaveLength(1)
  })

  it('menuParaRoles_CuandoEsPaciente_EntoncesSoloVeElPortal', () => {
    const rutas = menuParaRoles(['Paciente']).map((i) => i.ruta)
    expect(rutas.every((r) => r.startsWith(RUTAS.paciente))).toBe(true)
  })
})

describe('itemActivo', () => {
  it('itemActivo_CuandoVariasRutasCoinciden_EntoncesEligeLaMasEspecifica', () => {
    const items = menuParaRoles(['Paciente'])
    expect(itemActivo(items, '/paciente/turnos/nuevo')?.ruta).toBe(RUTAS.portalReservar)
    expect(itemActivo(items, '/paciente/turnos')?.ruta).toBe(RUTAS.portalTurnos)
    expect(itemActivo(items, '/paciente')?.ruta).toBe(RUTAS.paciente)
  })
})
