import { describe, expect, it } from 'vitest'
import type { CargoDto, CuentaCorrienteDto } from '../pagos/types'
import {
  especialidades,
  horarioTurno,
  profesionalesDe,
  resumirCuenta,
  saludo,
  separarTurnos,
} from './reglas'
import type { ProfesionalDto, TurnoPacienteDto } from './types'

const profesionales: ProfesionalDto[] = [
  { id: 1, nombre: 'Carolina', apellido: 'Díaz', matricula: 'MP-1', especialidad: 'Ortodoncia' },
  { id: 2, nombre: 'Martín', apellido: 'Ruiz', matricula: 'MP-2', especialidad: 'Endodoncia' },
  { id: 3, nombre: 'Lía', apellido: 'Paz', matricula: 'MP-3', especialidad: 'Ortodoncia' },
]

function cargo(parcial: Partial<CargoDto>): CargoDto {
  return {
    id: 1,
    pacienteId: 1,
    fecha: '2026-11-01',
    concepto: 'Atención',
    origen: 'Manual',
    turnoId: null,
    entradaHistoriaClinicaId: null,
    presupuestoId: null,
    obraSocialId: null,
    obraSocialNombre: null,
    numeroAfiliado: null,
    porcentajeCobertura: 0,
    total: 1000,
    montoObraSocial: 0,
    montoPaciente: 1000,
    pagado: 0,
    saldo: 1000,
    estaSaldado: false,
    anulado: false,
    motivoAnulacion: null,
    items: [],
    cuotas: [],
    pagos: [],
    ...parcial,
  }
}

describe('especialidades', () => {
  it('especialidades_CuandoVariosProfesionalesLaComparten_EntoncesLaListaUnaVezYOrdenada', () => {
    expect(especialidades(profesionales)).toEqual(['Endodoncia', 'Ortodoncia'])
  })

  it('profesionalesDe_CuandoSeEligeUnaEspecialidad_EntoncesFiltra', () => {
    expect(profesionalesDe(profesionales, 'Ortodoncia').map((p) => p.id)).toEqual([1, 3])
    expect(profesionalesDe(profesionales, null)).toHaveLength(3)
  })
})

describe('turnos', () => {
  it('separarTurnos_CuandoHayProximosYAnteriores_EntoncesLosSeparaSinReordenar', () => {
    const turnos = [
      { id: 1, esProximo: true },
      { id: 2, esProximo: false },
    ] as TurnoPacienteDto[]
    const { proximos, anteriores } = separarTurnos(turnos)
    expect(proximos.map((t) => t.id)).toEqual([1])
    expect(anteriores.map((t) => t.id)).toEqual([2])
  })

  it('horarioTurno_CuandoEsEntreTurno_EntoncesIndicaOrdenDeLlegada', () => {
    expect(horarioTurno({ horaInicio: '09:00', horaFin: '09:30' })).toBe('09:00 a 09:30')
    expect(horarioTurno({ horaInicio: null, horaFin: null })).toBe('Por orden de llegada')
  })
})

describe('resumirCuenta', () => {
  it('resumirCuenta_CuandoHayCargosConYSinSaldo_EntoncesLosSeparaYBuscaLaProximaCuota', () => {
    const conCuotas = cargo({
      id: 2,
      cuotas: [
        { numero: 1, monto: 500, vencimiento: '2026-11-10', pagado: 500, saldo: 0, vencida: false },
        { numero: 2, monto: 500, vencimiento: '2026-12-10', pagado: 0, saldo: 500, vencida: false },
      ],
      saldo: 500,
    })
    const cuenta: CuentaCorrienteDto = {
      pacienteId: 1,
      totalFacturado: 3000,
      totalPagado: 1500,
      saldo: 1500,
      cuotasVencidas: 0,
      cargos: [
        cargo({ id: 1 }),
        conCuotas,
        cargo({ id: 3, saldo: 0, estaSaldado: true }),
        cargo({ id: 4, anulado: true }),
      ],
    }

    const resumen = resumirCuenta(cuenta)

    expect(resumen.pendientes.map((c) => c.id)).toEqual([1, 2])
    expect(resumen.saldados.map((c) => c.id)).toEqual([3])
    expect(resumen.proximaCuota).toMatchObject({ numero: 2, vencimiento: '2026-12-10', saldo: 500 })
  })

  it('resumirCuenta_CuandoNoHayCuotas_EntoncesNoHayProximaCuota', () => {
    const cuenta: CuentaCorrienteDto = {
      pacienteId: 1,
      totalFacturado: 0,
      totalPagado: 0,
      saldo: 0,
      cuotasVencidas: 0,
      cargos: [],
    }
    expect(resumirCuenta(cuenta).proximaCuota).toBeNull()
  })
})

describe('saludo', () => {
  it('saludo_SegunLaHora_EntoncesEligeElSaludo', () => {
    expect(saludo(new Date(2026, 10, 30, 9))).toBe('Buen día')
    expect(saludo(new Date(2026, 10, 30, 15))).toBe('Buenas tardes')
    expect(saludo(new Date(2026, 10, 30, 21))).toBe('Buenas noches')
  })
})
