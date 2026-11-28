import type { TurnoAgendaItemDto } from '../../../domain/turnos/types'
import { FilaTurnoRecepcion } from '../../molecules/FilaTurnoRecepcion/FilaTurnoRecepcion'

export interface AgendaDiaRecepcionProps {
  turnosProgramados: TurnoAgendaItemDto[]
  entreTurnos: TurnoAgendaItemDto[]
  cargando: boolean
  error: string | null
  accionandoTurnoId: number | null
  onSolicitarCancelar: (item: TurnoAgendaItemDto) => void
  onMarcarAusente: (turnoId: number) => void
}

export function AgendaDiaRecepcion({
  turnosProgramados,
  entreTurnos,
  cargando,
  error,
  accionandoTurnoId,
  onSolicitarCancelar,
  onMarcarAusente,
}: AgendaDiaRecepcionProps) {
  if (cargando) {
    return (
      <div className="rounded-lg border border-slate-200 bg-white p-6 text-sm text-slate-500">
        Cargando agenda del día...
      </div>
    )
  }

  if (error) {
    return (
      <div className="rounded-lg border border-rose-200 bg-rose-50 p-4 text-sm text-rose-700">
        {error}
      </div>
    )
  }

  const sinTurnos = turnosProgramados.length === 0 && entreTurnos.length === 0
  if (sinTurnos) {
    return (
      <div className="rounded-lg border border-slate-200 bg-white p-6 text-center text-sm text-slate-500">
        No hay turnos registrados para el odontólogo y la fecha seleccionados.
      </div>
    )
  }

  return (
    <div className="space-y-6">
      <section className="space-y-2.5">
        <div className="flex items-center justify-between">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-sky-800">
            Turnos programados ({turnosProgramados.length})
          </h2>
        </div>

        {turnosProgramados.length === 0 ? (
          <p className="rounded-lg border border-dashed border-slate-200 bg-slate-50 px-4 py-3 text-xs text-slate-500">
            Sin turnos programados en esta fecha.
          </p>
        ) : (
          <div className="space-y-2">
            {turnosProgramados.map((item) => (
              <FilaTurnoRecepcion
                key={item.turno.id}
                item={item}
                ocupado={accionandoTurnoId === item.turno.id}
                onSolicitarCancelar={onSolicitarCancelar}
                onMarcarAusente={onMarcarAusente}
              />
            ))}
          </div>
        )}
      </section>

      <section className="space-y-2.5">
        <div className="flex items-center justify-between">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-amber-800">
            Entre-turnos ({entreTurnos.length})
          </h2>
        </div>

        {entreTurnos.length === 0 ? (
          <p className="rounded-lg border border-dashed border-slate-200 bg-slate-50 px-4 py-3 text-xs text-slate-500">
            Sin entre-turnos registrados en esta fecha.
          </p>
        ) : (
          <div className="space-y-2">
            {entreTurnos.map((item) => (
              <FilaTurnoRecepcion
                key={item.turno.id}
                item={item}
                ocupado={accionandoTurnoId === item.turno.id}
                onSolicitarCancelar={onSolicitarCancelar}
                onMarcarAusente={onMarcarAusente}
              />
            ))}
          </div>
        )}
      </section>
    </div>
  )
}