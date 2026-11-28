import { useCallback, useEffect, useState } from 'react'
import { historiaClinicaRepository } from '../../infrastructure/historiaClinica/historiaClinicaRepository'
import { odontologosRepository } from '../../infrastructure/odontologos/odontologosRepository'
import { pacientesRepository } from '../../infrastructure/pacientes/pacientesRepository'
import { avisarError, avisarExito } from '../../shared/utils/avisos'
import type {
  EntradaHistoriaClinicaDto,
  HistoriaClinicaDto,
} from '../../domain/historiaClinica/types'
import type { OdontologoActivoDto } from '../../domain/odontologos/types'
import type { PacienteDto } from '../../domain/pacientes/types'

/**
 * Caso de uso: ver la historia clínica de un paciente (alertas y evolución)
 * y editar sus alertas médicas. El alta de entradas vive en useRegistrarEntrada.
 */
export function useHistoriaClinica(pacienteId: number) {
  const idValido = Number.isInteger(pacienteId) && pacienteId > 0
  const [paciente, setPaciente] = useState<PacienteDto | null>(null)
  const [historia, setHistoria] = useState<HistoriaClinicaDto | null>(null)
  const [entradas, setEntradas] = useState<EntradaHistoriaClinicaDto[]>([])
  const [odontologos, setOdontologos] = useState<Map<number, string>>(new Map())
  const [cargando, setCargando] = useState(idValido)
  const [guardandoAlertas, setGuardandoAlertas] = useState(false)
  const [recarga, setRecarga] = useState(0)

  useEffect(() => {
    if (!idValido) return
    let cancelado = false

    async function cargar() {
      setCargando(true)
      try {
        // La historia se pide antes que la evolución: el primer acceso la crea.
        const [datosPaciente, datosHistoria] = await Promise.all([
          pacientesRepository.obtenerPorId(pacienteId),
          historiaClinicaRepository.obtener(pacienteId),
        ])
        const [evolucion, profesionales] = await Promise.all([
          historiaClinicaRepository.listarEvolucion(pacienteId),
          odontologosRepository.listarActivos().catch((): OdontologoActivoDto[] => []),
        ])
        if (cancelado) return

        setPaciente(datosPaciente)
        setHistoria(datosHistoria)
        // La API las devuelve de la más antigua a la más reciente; se muestran al revés.
        setEntradas([...evolucion].reverse())
        setOdontologos(new Map(profesionales.map((o): [number, string] => [o.id, `${o.nombre} ${o.apellido}`])))
      } catch (error) {
        if (!cancelado) avisarError(error)
      } finally {
        if (!cancelado) setCargando(false)
      }
    }

    cargar()
    return () => {
      cancelado = true
    }
  }, [pacienteId, idValido, recarga])

  const forzarRecarga = useCallback(() => setRecarga((n) => n + 1), [])

  /** Nombre del profesional; si ya no está activo, se muestra su número. */
  const nombreOdontologo = useCallback(
    (odontologoId: number) => odontologos.get(odontologoId) ?? `Odontólogo #${odontologoId}`,
    [odontologos],
  )

  async function guardarAlertas(alertas: string): Promise<boolean> {
    setGuardandoAlertas(true)
    try {
      const actualizada = await historiaClinicaRepository.actualizarAlertas(pacienteId, {
        alertasMedicas: alertas.trim() || null,
      })
      setHistoria(actualizada)
      avisarExito('Alertas médicas actualizadas.')
      return true
    } catch (error) {
      avisarError(error)
      return false
    } finally {
      setGuardandoAlertas(false)
    }
  }

  return {
    paciente,
    historia,
    entradas,
    cargando,
    guardandoAlertas,
    guardarAlertas,
    nombreOdontologo,
    forzarRecarga,
  }
}
