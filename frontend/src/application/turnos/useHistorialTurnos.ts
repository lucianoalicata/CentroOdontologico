import { useState } from 'react'
import { useDebouncedValue } from '@mantine/hooks'
import { useConsulta } from '../comun/useConsulta'
import { historialRepository } from '../../infrastructure/turnos/historialRepository'
import { filtroInicial, type FiltroHistorial } from '../../domain/turnos/historial'
import { fechaLocalIso } from '../../shared/utils/fechas'

/**
 * Caso de uso: buscar turnos del historial con filtros. El texto del paciente espera a que se
 * deje de escribir; cualquier cambio de filtro vuelve a la primera página. Las validaciones
 * (rango, permisos por rol) las aplica la API y su mensaje se muestra tal cual.
 */
export function useHistorialTurnos() {
  const [filtro, setFiltro] = useState<FiltroHistorial>(() =>
    filtroInicial(fechaLocalIso(), fechaLocalIso(-30)),
  )
  const [pacienteDemorado] = useDebouncedValue(filtro.paciente, 350)
  const efectivo = { ...filtro, paciente: pacienteDemorado }

  const consulta = useConsulta(
    () => historialRepository.buscar(efectivo),
    [JSON.stringify(efectivo)],
  )

  function cambiar<K extends keyof FiltroHistorial>(clave: K, valor: FiltroHistorial[K]) {
    setFiltro((actual) => ({
      ...actual,
      [clave]: valor,
      pageIndex: clave === 'pageIndex' ? (valor as number) : 1,
    }))
  }

  function limpiar() {
    setFiltro(filtroInicial(fechaLocalIso(), fechaLocalIso(-30)))
  }

  return {
    filtro,
    cambiar,
    limpiar,
    resultado: consulta.datos,
    cargando: consulta.cargando,
    error: consulta.error,
    recargar: consulta.recargar,
  }
}

/** Detalle administrativo de un turno (null cierra el panel). */
export function useDetalleTurno(turnoId: number | null) {
  const consulta = useConsulta(
    () => (turnoId ? historialRepository.obtenerDetalle(turnoId) : Promise.resolve(null)),
    [turnoId],
  )
  return { detalle: consulta.datos, cargando: consulta.cargando, error: consulta.error }
}
