import { useCallback, useEffect, useState } from 'react'
import type { ItemPresupuestoPedidoDto, PresupuestoDto } from '../../domain/pagos/types'
import { presupuestosRepository } from '../../infrastructure/pagos/pagosRepository'
import { avisarError, avisarExito } from '../../shared/utils/avisos'

/** Caso de uso: presupuestos del paciente (los arma el odontólogo; el personal registra la respuesta). */
export function usePresupuestos(pacienteId: number, onCargoGenerado?: () => void) {
  const [presupuestos, setPresupuestos] = useState<PresupuestoDto[]>([])
  const [cargando, setCargando] = useState(true)
  const [recarga, setRecarga] = useState(0)

  useEffect(() => {
    let cancelado = false
    async function cargar() {
      setCargando(true)
      try {
        const lista = await presupuestosRepository.listar(pacienteId)
        if (!cancelado) setPresupuestos(lista)
      } catch (error) {
        if (!cancelado) avisarError(error)
      } finally {
        if (!cancelado) setCargando(false)
      }
    }
    void cargar()
    return () => {
      cancelado = true
    }
  }, [pacienteId, recarga])

  const recargar = useCallback(() => setRecarga((n) => n + 1), [])

  async function ejecutar(accion: () => Promise<unknown>, mensaje: string): Promise<boolean> {
    try {
      await accion()
      avisarExito(mensaje)
      recargar()
      return true
    } catch (error) {
      avisarError(error)
      return false
    }
  }

  return {
    presupuestos,
    cargando,
    crear: (items: ItemPresupuestoPedidoDto[], observaciones: string | null) =>
      ejecutar(
        () => presupuestosRepository.crear(pacienteId, items, observaciones),
        'Presupuesto registrado.',
      ),
    aceptar: async (
      id: number,
      afiliacionId: number | null,
      cuotas: number | null,
      primerVencimiento: string | null,
    ) => {
      const ok = await ejecutar(
        () => presupuestosRepository.aceptar(id, afiliacionId, cuotas, primerVencimiento),
        'Presupuesto aceptado: el cargo quedó en la cuenta corriente.',
      )
      if (ok) onCargoGenerado?.()
      return ok
    },
    rechazar: (id: number) =>
      ejecutar(() => presupuestosRepository.rechazar(id), 'Presupuesto rechazado.'),
  }
}
