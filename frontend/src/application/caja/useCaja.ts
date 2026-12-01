import { useConsulta } from '../comun/useConsulta'
import { cajaRepository } from '../../infrastructure/caja/cajaRepository'

/** Caso de uso: caja de un día (pagos registrados y totales por medio). */
export function useCajaDia(fecha: string) {
  const consulta = useConsulta(() => cajaRepository.obtenerCaja(fecha), [fecha])
  return { ...consulta, caja: consulta.datos }
}

/** Caso de uso: pacientes con saldo pendiente, o solo los que tienen cuotas vencidas. */
export function useSaldosPacientes(soloVencidas: boolean) {
  const consulta = useConsulta(() => cajaRepository.listarSaldos(soloVencidas), [soloVencidas])
  return { ...consulta, saldos: consulta.datos ?? [] }
}
