import { useState } from 'react'
import { useConsulta } from '../comun/useConsulta'
import { DATOS_CLINICA_PREDETERMINADOS, type DatosClinicaDto } from '../../domain/clinica/types'
import { clinicaRepository } from '../../infrastructure/clinica/clinicaRepository'
import { avisarError, avisarExito } from '../../shared/utils/avisos'

// Los datos cambian muy poco: se piden una vez por sesión y se comparten entre pantallas.
let enCache: Promise<DatosClinicaDto> | null = null

function obtenerConCache(): Promise<DatosClinicaDto> {
  enCache ??= clinicaRepository.obtener().catch(() => {
    enCache = null
    return DATOS_CLINICA_PREDETERMINADOS
  })
  return enCache
}

/** Caso de uso: datos de la clínica para encabezar documentos; nunca es null (usa los predeterminados). */
export function useDatosClinica(): DatosClinicaDto {
  const { datos } = useConsulta(obtenerConCache, [])
  return datos ?? DATOS_CLINICA_PREDETERMINADOS
}

/** Caso de uso: edición de los datos de la clínica por el administrador. */
export function useEditarDatosClinica() {
  const consulta = useConsulta(() => clinicaRepository.obtener(), [])
  const [guardando, setGuardando] = useState(false)

  async function guardar(datos: DatosClinicaDto): Promise<boolean> {
    setGuardando(true)
    try {
      const guardados = await clinicaRepository.actualizar(datos)
      enCache = Promise.resolve(guardados)
      consulta.recargar()
      avisarExito('Los datos de la clínica quedaron guardados.')
      return true
    } catch (err) {
      avisarError(err, 'No se pudieron guardar los datos')
      return false
    } finally {
      setGuardando(false)
    }
  }

  return { ...consulta, guardar, guardando }
}
