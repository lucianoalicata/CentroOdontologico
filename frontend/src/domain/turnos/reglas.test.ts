import { describe, expect, it } from 'vitest'
import {
  horarioTexto,
  puedeContinuarAtencion,
  puedeGestionarEnRecepcion,
  puedeRegistrarLlegada,
  puedeReprogramar,
  puedeIniciarAtencion,
  puedeVerAtencion,
  valoresInicialesDesdeTurno,
} from './reglas'
import type { TurnoAgendaItemDto, TurnoItemDto } from './types'

const HOY = '2026-11-30'

function turno(parcial: Partial<TurnoItemDto> = {}): TurnoItemDto {
  return {
    id: 1,
    tipo: 'Programado',
    estado: 'Pendiente',
    odontologoId: 1,
    pacienteId: 10,
    fecha: HOY,
    horaInicio: '09:00',
    horaFin: '09:30',
    ordenEntreTurno: null,
    pacienteWalkInNombre: null,
    pacienteWalkInTelefono: null,
    pacienteWalkInDni: null,
    motivo: null,
    motivoCancelacion: null,
    ...parcial,
  }
}

function item(parcial: Partial<TurnoItemDto> = {}, tieneFicha = true): TurnoAgendaItemDto {
  return { turno: turno(parcial), nombrePaciente: 'Gómez, Ana', tieneFicha }
}

describe('puedeIniciarAtencion', () => {
  it('puedeIniciarAtencion_CuandoEstaPendienteYEsDeHoy_EntoncesDevuelveTrue', () => {
    expect(puedeIniciarAtencion(item(), HOY)).toBe(true)
  })

  it('puedeIniciarAtencion_CuandoEsDeOtroDia_EntoncesDevuelveFalse', () => {
    expect(puedeIniciarAtencion(item({ fecha: '2026-12-01' }), HOY)).toBe(false)
  })

  it('puedeIniciarAtencion_CuandoNoEstaPendiente_EntoncesDevuelveFalse', () => {
    expect(puedeIniciarAtencion(item({ estado: 'EnCurso' }), HOY)).toBe(false)
    expect(puedeIniciarAtencion(item({ estado: 'Cancelado' }), HOY)).toBe(false)
  })
})

describe('puedeContinuarAtencion', () => {
  it('puedeContinuarAtencion_CuandoEstaEnCurso_EntoncesDevuelveTrue', () => {
    expect(puedeContinuarAtencion(item({ estado: 'EnCurso' }))).toBe(true)
    expect(puedeContinuarAtencion(item())).toBe(false)
  })
})

describe('puedeGestionarEnRecepcion', () => {
  it('puedeGestionarEnRecepcion_CuandoEstaPendiente_EntoncesPermiteCancelarYMarcarAusente', () => {
    expect(puedeGestionarEnRecepcion('Pendiente')).toBe(true)
    expect(puedeGestionarEnRecepcion('EnCurso')).toBe(false)
    expect(puedeGestionarEnRecepcion('Finalizado')).toBe(false)
  })
})

describe('horarioTexto', () => {
  it('horarioTexto_CuandoEsProgramado_EntoncesMuestraLaFranja', () => {
    expect(horarioTexto(turno())).toBe('09:00 - 09:30')
  })

  it('horarioTexto_CuandoEsEntreTurno_EntoncesMuestraElOrden', () => {
    expect(
      horarioTexto(
        turno({ tipo: 'EntreTurno', horaInicio: null, horaFin: null, ordenEntreTurno: 3 }),
      ),
    ).toBe('Entre-turno #3')
  })
})

describe('valoresInicialesDesdeTurno', () => {
  it('valoresInicialesDesdeTurno_CuandoHayDatosProvisorios_EntoncesSeparaApellidoYPrecargaContacto', () => {
    const valores = valoresInicialesDesdeTurno(
      turno({
        pacienteId: null,
        pacienteWalkInNombre: '  Juan Carlos   Pérez ',
        pacienteWalkInTelefono: '1155554444',
        pacienteWalkInDni: '30111222',
      }),
    )

    expect(valores).toEqual({
      nombre: 'Juan Carlos',
      apellido: 'Pérez',
      telefono: '1155554444',
      dni: '30111222',
    })
  })

  it('valoresInicialesDesdeTurno_CuandoElNombreEsUnaSolaPalabra_EntoncesLaUsaComoNombre', () => {
    const valores = valoresInicialesDesdeTurno(turno({ pacienteWalkInNombre: 'Juan' }))

    expect(valores).toEqual({ nombre: 'Juan', apellido: '', telefono: '', dni: '' })
  })
})

describe('puedeVerAtencion', () => {
  it('puedeVerAtencion_CuandoElTurnoFinalizoConFicha_EntoncesSePuedeRevisar', () => {
    const base = { turno: { estado: 'Finalizado' }, tieneFicha: true, nombrePaciente: 'X' }
    expect(puedeVerAtencion(base as never)).toBe(true)
    expect(puedeVerAtencion({ ...base, tieneFicha: false } as never)).toBe(false)
    expect(puedeVerAtencion({ ...base, turno: { estado: 'Ausente' } } as never)).toBe(false)
  })
})

describe('puedeRegistrarLlegada y puedeReprogramar', () => {
  const base = {
    id: 1,
    tipo: 'Programado' as const,
    estado: 'Pendiente' as const,
    odontologoId: 1,
    pacienteId: 10,
    fecha: '2026-11-30',
    horaInicio: '09:00',
    horaFin: '09:30',
    ordenEntreTurno: null,
    pacienteWalkInNombre: null,
    pacienteWalkInTelefono: null,
    pacienteWalkInDni: null,
    motivo: null,
    motivoCancelacion: null,
  }

  it('puedeRegistrarLlegada_CuandoEsPendienteDeHoySinLlegada_EntoncesDevuelveTrue', () => {
    expect(puedeRegistrarLlegada(base, '2026-11-30')).toBe(true)
    expect(puedeRegistrarLlegada({ ...base, horaLlegada: '08:55' }, '2026-11-30')).toBe(false)
    expect(puedeRegistrarLlegada(base, '2026-12-01')).toBe(false)
  })

  it('puedeReprogramar_CuandoEsEntreTurnoONoEstaPendiente_EntoncesDevuelveFalse', () => {
    expect(puedeReprogramar(base)).toBe(true)
    expect(puedeReprogramar({ ...base, tipo: 'EntreTurno' })).toBe(false)
    expect(puedeReprogramar({ ...base, estado: 'Cancelado' })).toBe(false)
  })
})
