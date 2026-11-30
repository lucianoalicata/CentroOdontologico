import { useState } from 'react'
import { useConsulta } from '../comun/useConsulta'
import { portalRepository } from '../../infrastructure/portal/portalRepository'
import { avisarError, avisarExito } from '../../shared/utils/avisos'
import type { TipoOdontogramaApi } from '../../domain/odontograma/types'
import type { TurnoPacienteDto } from '../../domain/portal/types'

/** Casos de uso del portal: cada hook consulta una sección; las reglas las aplica la API. */

export function useMisTurnos() {
  const consulta = useConsulta(() => portalRepository.listarTurnos(), [])
  const [cancelando, setCancelando] = useState(false)

  async function cancelar(turno: TurnoPacienteDto, motivo: string): Promise<boolean> {
    setCancelando(true)
    try {
      await portalRepository.cancelar(turno.id, motivo.trim() || null)
      avisarExito('Tu turno quedó cancelado.')
      consulta.recargar()
      return true
    } catch (err) {
      avisarError(err, 'No se pudo cancelar')
      return false
    } finally {
      setCancelando(false)
    }
  }

  return { ...consulta, turnos: consulta.datos ?? [], cancelar, cancelando }
}

export function useAtencionesPaciente() {
  const consulta = useConsulta(() => portalRepository.listarAtenciones(), [])
  return { ...consulta, atenciones: consulta.datos ?? [] }
}

export function useOdontogramaPaciente(tipo: TipoOdontogramaApi) {
  const consulta = useConsulta(() => portalRepository.obtenerOdontograma(tipo), [tipo])
  return { ...consulta, odontograma: consulta.datos }
}

export function useCuentaPaciente() {
  const cuenta = useConsulta(() => portalRepository.obtenerCuenta(), [])
  const cobertura = useConsulta(() => portalRepository.listarCobertura(), [])
  const [iniciandoPago, setIniciandoPago] = useState<number | null>(null)

  /** Abre la página de la pasarela. Mientras no haya pasarela, la API explica cómo pagar. */
  async function pagarEnLinea(cargoId: number) {
    setIniciandoPago(cargoId)
    try {
      const intencion = await portalRepository.iniciarPagoEnLinea(cargoId)
      window.location.assign(intencion.urlPago)
    } catch (err) {
      avisarError(err, 'Pago en línea')
    } finally {
      setIniciandoPago(null)
    }
  }

  return { cuenta, cobertura, pagarEnLinea, iniciandoPago }
}

/** Resumen para la pantalla de inicio: turnos, cuenta y cobertura a la vez. */
export function useInicioPortal() {
  const turnos = useConsulta(() => portalRepository.listarTurnos(), [])
  const cuenta = useConsulta(() => portalRepository.obtenerCuenta(), [])
  const cobertura = useConsulta(() => portalRepository.listarCobertura(), [])
  return { turnos, cuenta, cobertura }
}
