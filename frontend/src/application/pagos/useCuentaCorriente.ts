import { useCallback, useEffect, useState } from 'react'
import type { AtencionPendienteDto, CuentaCorrienteDto, MedioPago } from '../../domain/pagos/types'
import { cuentaCorrienteRepository } from '../../infrastructure/pagos/pagosRepository'
import { avisarError, avisarExito } from '../../shared/utils/avisos'

/** Caso de uso: cuenta corriente del paciente (facturar atenciones, cuotas, pagos y anulaciones). */
export function useCuentaCorriente(pacienteId: number) {
  const [cuenta, setCuenta] = useState<CuentaCorrienteDto | null>(null)
  const [pendientes, setPendientes] = useState<AtencionPendienteDto[]>([])
  const [cargando, setCargando] = useState(true)
  const [recarga, setRecarga] = useState(0)

  useEffect(() => {
    let cancelado = false
    async function cargar() {
      setCargando(true)
      try {
        const [datos, atenciones] = await Promise.all([
          cuentaCorrienteRepository.obtener(pacienteId),
          cuentaCorrienteRepository.atencionesPendientes(pacienteId),
        ])
        if (!cancelado) {
          setCuenta(datos)
          setPendientes(atenciones)
        }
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
    cuenta,
    pendientes,
    cargando,
    recargar,
    facturarAtencion: (entradaId: number, afiliacionId: number | null) =>
      ejecutar(
        () => cuentaCorrienteRepository.facturarAtencion(entradaId, afiliacionId),
        'Atención facturada.',
      ),
    crearManual: (concepto: string, importe: number) =>
      ejecutar(
        () => cuentaCorrienteRepository.crearManual(pacienteId, concepto, importe),
        'Cargo registrado.',
      ),
    financiar: (cargoId: number, cantidad: number, primerVencimiento: string) =>
      ejecutar(
        () => cuentaCorrienteRepository.financiar(cargoId, cantidad, primerVencimiento),
        'Plan de cuotas registrado.',
      ),
    registrarPago: (cargoId: number, monto: number, medio: MedioPago) =>
      ejecutar(
        () => cuentaCorrienteRepository.registrarPago(cargoId, monto, medio),
        'Pago registrado.',
      ),
    anular: (cargoId: number, motivo: string) =>
      ejecutar(() => cuentaCorrienteRepository.anular(cargoId, motivo), 'Cargo anulado.'),
  }
}
