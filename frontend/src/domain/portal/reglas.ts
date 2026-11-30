// Presentación del portal del paciente. Las reglas (anticipación, topes, cancelación) las aplica
// la API; acá solo se ordena y se nombra lo que llega.
import type { CargoDto, CuentaCorrienteDto } from '../pagos/types'
import { ETIQUETA_ESTADO } from '../turnos/reglas'
import type { EstadoTurno } from '../turnos/types'
import type { ProfesionalDto, TurnoPacienteDto } from './types'

/** Estado del turno con el lenguaje del paciente y el mismo color que ve el personal. */
export const ESTADO_TURNO_PACIENTE: Record<EstadoTurno, { etiqueta: string; color: string }> = {
  Pendiente: { etiqueta: 'Reservado', color: ETIQUETA_ESTADO.Pendiente.color },
  EnCurso: { etiqueta: 'En atención', color: ETIQUETA_ESTADO.EnCurso.color },
  Finalizado: { etiqueta: 'Atendido', color: ETIQUETA_ESTADO.Finalizado.color },
  Ausente: { etiqueta: 'No asistió', color: ETIQUETA_ESTADO.Ausente.color },
  Cancelado: { etiqueta: 'Cancelado', color: ETIQUETA_ESTADO.Cancelado.color },
}

export function nombreProfesional(p: Pick<ProfesionalDto, 'nombre' | 'apellido'>): string {
  return `${p.nombre} ${p.apellido}`.trim()
}

/** Especialidades disponibles, sin repetir y en orden alfabético. */
export function especialidades(profesionales: ProfesionalDto[]): string[] {
  return [...new Set(profesionales.map((p) => p.especialidad).filter(Boolean))].sort((a, b) =>
    a.localeCompare(b, 'es'),
  )
}

export function profesionalesDe(profesionales: ProfesionalDto[], especialidad: string | null) {
  return especialidad ? profesionales.filter((p) => p.especialidad === especialidad) : profesionales
}

export function separarTurnos(turnos: TurnoPacienteDto[]) {
  return {
    proximos: turnos.filter((t) => t.esProximo),
    anteriores: turnos.filter((t) => !t.esProximo),
  }
}

/** Horario para mostrar: el de la franja, o "Por orden de llegada" en un entre-turno. */
export function horarioTurno(turno: Pick<TurnoPacienteDto, 'horaInicio' | 'horaFin'>): string {
  if (!turno.horaInicio) return 'Por orden de llegada'
  return turno.horaFin ? `${turno.horaInicio} a ${turno.horaFin}` : turno.horaInicio
}

export interface ResumenCuenta {
  pendientes: CargoDto[]
  saldados: CargoDto[]
  /** Próxima cuota impaga (la de vencimiento más cercano), si hay planes de cuotas. */
  proximaCuota: { cargo: CargoDto; numero: number; vencimiento: string; saldo: number } | null
}

/** Separa los cargos vigentes en pendientes y saldados, y busca la próxima cuota a pagar. */
export function resumirCuenta(cuenta: CuentaCorrienteDto): ResumenCuenta {
  const vigentes = cuenta.cargos.filter((c) => !c.anulado)
  const pendientes = vigentes.filter((c) => c.saldo > 0)
  const saldados = vigentes.filter((c) => c.saldo <= 0)

  const cuotas = pendientes
    .flatMap((cargo) => cargo.cuotas.filter((q) => q.saldo > 0).map((q) => ({ cargo, ...q })))
    .sort((a, b) => a.vencimiento.localeCompare(b.vencimiento))
  const primera = cuotas[0]

  return {
    pendientes,
    saldados,
    proximaCuota: primera
      ? {
          cargo: primera.cargo,
          numero: primera.numero,
          vencimiento: primera.vencimiento,
          saldo: primera.saldo,
        }
      : null,
  }
}

/** Saludo según la hora del día. */
export function saludo(ahora: Date = new Date()): string {
  const hora = ahora.getHours()
  if (hora < 12) return 'Buen día'
  if (hora < 20) return 'Buenas tardes'
  return 'Buenas noches'
}
