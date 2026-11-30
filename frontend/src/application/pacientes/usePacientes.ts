import { useEffect, useState } from 'react'
import { useDebouncedValue } from '@mantine/hooks'
import { pacientesRepository } from '../../infrastructure/pacientes/pacientesRepository'
import { parsearError } from '../../infrastructure/http/errorParser'
import { avisarError, avisarExito } from '../../shared/utils/avisos'
import type { PacienteDto, VistaPadron } from '../../domain/pacientes/types'

const TAMANIO_PAGINA = 10

/**
 * Caso de uso: listar, filtrar y paginar el padrón (activos o dados de baja), dar de baja y
 * reactivar pacientes. Las reglas (por ejemplo, no dar de baja con turnos pendientes) las
 * aplica la API; el hook muestra su mensaje.
 * SRP: solo gestiona la lista de pacientes (no el formulario).
 * DIP: depende del repositorio (abstracción), no de apiClient directamente.
 */
export function usePacientes() {
  const [pacientes, setPacientes] = useState<PacienteDto[]>([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [filtro, setFiltro] = useState('')
  const [filtroDebounced] = useDebouncedValue(filtro, 350)
  const [vista, setVista] = useState<VistaPadron>('activos')

  const [pagina, setPagina] = useState(1)
  const [totalPaginas, setTotalPaginas] = useState(1)
  const [totalItems, setTotalItems] = useState(0)
  const [recarga, setRecarga] = useState(0)
  const [accionandoId, setAccionandoId] = useState<number | null>(null)

  useEffect(() => {
    let cancelado = false

    async function cargar() {
      setCargando(true)
      setError(null)
      try {
        const res = await pacientesRepository.buscar(
          filtroDebounced,
          pagina,
          TAMANIO_PAGINA,
          vista === 'inactivos',
        )
        if (cancelado) return
        setPacientes(res.items)
        setTotalPaginas(Math.max(1, res.totalPages))
        setTotalItems(res.totalItems)
        // Si la página quedó vacía (por ejemplo, tras una baja), vuelve a la última con datos.
        if (res.items.length === 0 && pagina > 1 && res.totalPages > 0 && pagina > res.totalPages) {
          setPagina(res.totalPages)
        }
      } catch (err) {
        if (cancelado) return
        setPacientes([])
        setError(parsearError(err))
      } finally {
        if (!cancelado) setCargando(false)
      }
    }

    void cargar()
    return () => {
      cancelado = true
    }
  }, [filtroDebounced, pagina, vista, recarga])

  function cambiarFiltro(valor: string) {
    setFiltro(valor)
    setPagina(1)
  }

  function cambiarVista(siguiente: VistaPadron) {
    setVista(siguiente)
    setPagina(1)
  }

  function cambiarPagina(nuevaPagina: number) {
    setPagina(nuevaPagina)
  }

  function forzarRecarga() {
    setRecarga((n) => n + 1)
  }

  async function ejecutar(
    paciente: PacienteDto,
    accion: () => Promise<unknown>,
    mensaje: string,
  ): Promise<boolean> {
    setAccionandoId(paciente.id)
    try {
      await accion()
      avisarExito(mensaje)
      forzarRecarga()
      return true
    } catch (err) {
      avisarError(err)
      return false
    } finally {
      setAccionandoId(null)
    }
  }

  const darDeBaja = (paciente: PacienteDto) =>
    ejecutar(
      paciente,
      () => pacientesRepository.darDeBaja(paciente.id),
      'Paciente dado de baja. Su historia clínica y su cuenta se conservan.',
    )

  const reactivar = (paciente: PacienteDto) =>
    ejecutar(
      paciente,
      () => pacientesRepository.reactivar(paciente.id),
      'Paciente reactivado correctamente.',
    )

  return {
    pacientes,
    cargando,
    error,
    filtro,
    vista,
    pagina,
    totalPaginas,
    totalItems,
    accionandoId,
    cambiarFiltro,
    cambiarVista,
    cambiarPagina,
    forzarRecarga,
    darDeBaja,
    reactivar,
  }
}
