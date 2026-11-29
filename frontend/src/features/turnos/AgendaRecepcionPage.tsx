import { useState } from 'react'
import { useOdontologos } from '../../application/odontologos/useOdontologos'
import { useAgendaRecepcion } from '../../application/turnos/useAgendaRecepcion'
import type { TurnoAgendaItemDto } from '../../domain/turnos/types'
import { AgendaDiaRecepcion } from '../../ui/organisms/AgendaDiaRecepcion/AgendaDiaRecepcion'
import { ModalCancelarTurno } from '../../ui/organisms/ModalCancelarTurno/ModalCancelarTurno'

function obtenerFechaHoyLocal(): string {
  const ahora = new Date()
  const year = ahora.getFullYear()
  const month = String(ahora.getMonth() + 1).padStart(2, '0')
  const day = String(ahora.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

export function AgendaRecepcionPage() {
  const { odontologos, cargando: cargandoOdontologos } = useOdontologos(true)

  const [odontologoSeleccionadoId, setOdontologoSeleccionadoId] = useState<number | null>(null)
  const [seleccionManual, setSeleccionManual] = useState(false)
  const [fecha, setFecha] = useState<string>(() => obtenerFechaHoyLocal())
  const [incluirCancelados, setIncluirCancelados] = useState(false)
  const [turnoACancelar, setTurnoACancelar] = useState<TurnoAgendaItemDto | null>(null)

  const odontologoId = seleccionManual
    ? odontologoSeleccionadoId
    : (odontologoSeleccionadoId ?? odontologos[0]?.id ?? null)

  const {
    turnosProgramados,
    entreTurnos,
    cargando,
    error,
    accionandoTurnoId,
    recargar,
    cancelarTurno,
    marcarAusente,
  } = useAgendaRecepcion({
    odontologoId,
    fecha,
    incluirCancelados,
  })

  async function handleConfirmarCancelacion(turnoId: number, motivo: string) {
    await cancelarTurno(turnoId, motivo)
    setTurnoACancelar(null)
  }

  return (
    <div className="space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-xl font-semibold text-slate-900">Agenda del día — Recepción</h1>
          <p className="text-sm text-slate-600">
            Consultá turnos programados y entre-turnos por odontólogo y fecha, y gestioná ausencias o cancelaciones.
          </p>
        </div>

        <button
          type="button"
          onClick={() => void recargar()}
          disabled={cargando || !odontologoId}
          className="rounded-md border border-slate-300 bg-white px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
        >
          Actualizar
        </button>
      </header>

      <section className="grid grid-cols-1 gap-4 rounded-xl border border-slate-200 bg-white p-4 sm:grid-cols-3">
        <div>
          <label htmlFor="selector-odontologo" className="block text-xs font-semibold uppercase tracking-wide text-slate-600">
            Odontólogo
          </label>
          <select
            id="selector-odontologo"
            value={odontologoId ?? ''}
            disabled={cargandoOdontologos || odontologos.length === 0}
            onChange={(e) => {
              const valor = Number(e.target.value)
              setSeleccionManual(true)
              setOdontologoSeleccionadoId(Number.isNaN(valor) || valor <= 0 ? null : valor)
            }}
            className="mt-1 w-full rounded-md border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-sky-500 focus:outline-none"
          >
            {cargandoOdontologos && <option value="">Cargando odontólogos...</option>}
            {!cargandoOdontologos && odontologos.length === 0 && (
              <option value="">Sin odontólogos activos</option>
            )}
            {odontologos.map((od) => (
              <option key={od.id} value={od.id}>
                {(`${od.nombre ?? ''} ${od.apellido ?? ''}`.trim()) || `Odontólogo #${od.id}`}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label htmlFor="selector-fecha" className="block text-xs font-semibold uppercase tracking-wide text-slate-600">
            Fecha
          </label>
          <input
            id="selector-fecha"
            type="date"
            value={fecha}
            onChange={(e) => setFecha(e.target.value)}
            className="mt-1 w-full rounded-md border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-sky-500 focus:outline-none"
          />
        </div>

        <div className="flex items-end pb-1">
          <label className="inline-flex cursor-pointer items-center gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              checked={incluirCancelados}
              onChange={(e) => setIncluirCancelados(e.target.checked)}
              className="h-4 w-4 rounded border-slate-300 text-sky-600 focus:ring-sky-500"
            />
            Mostrar cancelados
          </label>
        </div>
      </section>

      <AgendaDiaRecepcion
        turnosProgramados={turnosProgramados}
        entreTurnos={entreTurnos}
        cargando={cargando}
        error={error}
        accionandoTurnoId={accionandoTurnoId}
        onSolicitarCancelar={(item) => setTurnoACancelar(item)}
        onMarcarAusente={(turnoId) => void marcarAusente(turnoId)}
      />

      <ModalCancelarTurno
        key={turnoACancelar?.turno.id ?? 'cerrado'}
        item={turnoACancelar}
        enviando={turnoACancelar ? accionandoTurnoId === turnoACancelar.turno.id : false}
        onCerrar={() => setTurnoACancelar(null)}
        onConfirmar={handleConfirmarCancelacion}
      />
    </div>
  )
}