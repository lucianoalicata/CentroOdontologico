import { useEffect, useState, type FormEvent } from 'react'
import type { TurnoAgendaItemDto } from '../../../domain/turnos/types'

export interface ModalCancelarTurnoProps {
  item: TurnoAgendaItemDto | null
  enviando?: boolean
  onCerrar: () => void
  onConfirmar: (turnoId: number, motivo: string) => Promise<void>
}

export function ModalCancelarTurno({
  item,
  enviando = false,
  onCerrar,
  onConfirmar,
}: ModalCancelarTurnoProps) {
  const [motivo, setMotivo] = useState('')
  const [errorValidacion, setErrorValidacion] = useState<string | null>(null)

  useEffect(() => {
    setMotivo('')
    setErrorValidacion(null)
  }, [item])

  if (!item) return null

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    const limpio = motivo.trim()
    if (!limpio) {
      setErrorValidacion('Ingresá el motivo de la cancelación.')
      return
    }

    setErrorValidacion(null)
    await onConfirmar(item!.turno.id, limpio)
  }

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4"
      role="dialog"
      aria-modal="true"
      aria-labelledby="titulo-cancelar-turno"
    >
      <div className="w-full max-w-md rounded-xl bg-white p-5 shadow-lg">
        <h2 id="titulo-cancelar-turno" className="text-base font-semibold text-slate-900">
          Cancelar turno
        </h2>
        <p className="mt-1 text-sm text-slate-600">
          Paciente: <span className="font-medium text-slate-800">{item.nombrePaciente}</span>
        </p>

        <form onSubmit={handleSubmit} className="mt-4 space-y-4">
          <div>
            <label htmlFor="motivo-cancelacion" className="block text-sm font-medium text-slate-700">
              Motivo de cancelación *
            </label>
            <textarea
              id="motivo-cancelacion"
              rows={3}
              value={motivo}
              onChange={(e) => setMotivo(e.target.value)}
              disabled={enviando}
              placeholder="Ej.: Paciente solicitó reprogramar por teléfono"
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-sky-500 focus:outline-none"
            />
            {errorValidacion && (
              <p className="mt-1 text-xs text-rose-600">{errorValidacion}</p>
            )}
          </div>

          <div className="flex justify-end gap-2">
            <button
              type="button"
              disabled={enviando}
              onClick={onCerrar}
              className="rounded-md border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
            >
              Volver
            </button>
            <button
              type="submit"
              disabled={enviando}
              className="rounded-md bg-rose-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-rose-700 disabled:opacity-50"
            >
              {enviando ? 'Cancelando...' : 'Confirmar cancelación'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}