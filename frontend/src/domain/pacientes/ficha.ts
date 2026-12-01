import type { Rol } from '../auth/types'
import type { EstadoTurno, TipoTurno } from '../turnos/types'

/** Pestañas de la ficha unificada del paciente. */
export type PestanaFicha =
  'datos' | 'turnos' | 'historia' | 'odontograma' | 'cuenta' | 'presupuestos'

export const ETIQUETA_PESTANA: Record<PestanaFicha, string> = {
  datos: 'Datos',
  turnos: 'Turnos',
  historia: 'Historia clínica',
  odontograma: 'Odontograma',
  cuenta: 'Cuenta y cobertura',
  presupuestos: 'Presupuestos',
}

const CLINICAS: PestanaFicha[] = ['historia', 'odontograma']

/**
 * Pestañas que ve el usuario. La historia clínica y el odontograma son solo para el personal
 * clínico (odontólogo y administrador); la secretaría no accede a datos clínicos. La API aplica
 * la misma regla: esto solo evita mostrar pestañas que responderían 403.
 */
export function pestanasFicha(roles: Rol[]): PestanaFicha[] {
  const esClinico = roles.includes('Odontologo') || roles.includes('Administrador')
  const todas: PestanaFicha[] = [
    'datos',
    'turnos',
    'historia',
    'odontograma',
    'cuenta',
    'presupuestos',
  ]
  return todas.filter((p) => esClinico || !CLINICAS.includes(p))
}

/** Pestaña pedida en la dirección si el usuario la puede ver; si no, la de datos. */
export function pestanaInicial(pedida: string | null, permitidas: PestanaFicha[]): PestanaFicha {
  return permitidas.find((p) => p === pedida) ?? 'datos'
}

/** Turno en la ficha del paciente (GET /api/pacientes/{id}/turnos), sin datos clínicos. */
export interface TurnoFichaDto {
  id: number
  tipo: TipoTurno
  estado: EstadoTurno
  fecha: string
  horaInicio: string | null
  horaFin: string | null
  odontologoId: number
  odontologo: string
  motivo: string | null
  esProximo: boolean
  motivoCancelacion?: string | null
  turnoOriginalId?: number | null
  reprogramadoATurnoId?: number | null
}

/** Separa los turnos en próximos y anteriores, respetando el orden que da la API. */
export function separarTurnos(turnos: TurnoFichaDto[]): {
  proximos: TurnoFichaDto[]
  anteriores: TurnoFichaDto[]
} {
  return {
    proximos: turnos.filter((t) => t.esProximo),
    anteriores: turnos.filter((t) => !t.esProximo),
  }
}
