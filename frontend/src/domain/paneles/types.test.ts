import { describe, expect, it } from 'vitest'
import {
  leerPeriodo,
  pendientesDeAtender,
  periodoDe,
  totalesDelDia,
  type TurnoPanelDto,
} from './types'

describe('totalesDelDia', () => {
  it('totalesDelDia_CuandoHayVariosProfesionales_EntoncesSumaSinLosCancelados', () => {
    const fila = { odontologoId: 1, odontologo: 'A', ausentes: 0 }
    expect(
      totalesDelDia([
        { ...fila, total: 5, pendientes: 2, enCurso: 1, finalizados: 1, cancelados: 1 },
        { ...fila, total: 3, pendientes: 1, enCurso: 0, finalizados: 2, cancelados: 0 },
      ]),
    ).toEqual({ total: 7, activos: 4, atendidos: 3 })
  })
})

describe('pendientesDeAtender', () => {
  it('pendientesDeAtender_CuandoHayEstadosMezclados_EntoncesCuentaPendientesYEnCurso', () => {
    const turno = (estado: TurnoPanelDto['estado']): TurnoPanelDto => ({
      turnoId: 1,
      horaInicio: '09:00',
      estado,
      tipo: 'Programado',
      pacienteId: 1,
      paciente: 'P',
      odontologoId: 1,
      odontologo: 'O',
      motivo: null,
    })
    expect(pendientesDeAtender([turno('Pendiente'), turno('EnCurso'), turno('Finalizado')])).toBe(2)
  })
})

describe('periodos', () => {
  it('periodoDe_CuandoRecibeUnaFecha_EntoncesDevuelveAnioYMes', () => {
    expect(periodoDe(new Date(2026, 10, 30))).toBe('2026-11')
    expect(leerPeriodo('2026-11')).toEqual({ anio: 2026, mes: 11 })
    expect(leerPeriodo('noviembre')).toBeNull()
  })
})
