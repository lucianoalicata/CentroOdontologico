import { useEffect, useState } from 'react'
import { useDebouncedValue } from '@mantine/hooks'
import type { PacienteDto } from '../../domain/pacientes/types'
import { parsearError } from '../../infrastructure/http/errorParser'
import { pacientesRepository } from '../../infrastructure/pacientes/pacientesRepository'

const TAMANO_PAGINA = 8

/**
 * Caso de uso: buscar pacientes activos por texto (DNI o apellido) para elegir uno.
 * Espera a que el usuario deje de escribir antes de consultar la API.
 */
export function useBuscarPacientes(filtro: string, habilitado = true) {
  const [filtroDemorado] = useDebouncedValue(filtro.trim(), 300)
  const [resultados, setResultados] = useState<PacienteDto[]>([])
  const [buscando, setBuscando] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (!habilitado) return
    let activo = true

    async function buscar() {
      setBuscando(true)
      setError(null)
      try {
        const pagina = await pacientesRepository.buscar(filtroDemorado, 1, TAMANO_PAGINA)
        if (activo) setResultados(pagina.items)
      } catch (err) {
        if (activo) setError(parsearError(err))
      } finally {
        if (activo) setBuscando(false)
      }
    }

    void buscar()
    return () => {
      activo = false
    }
  }, [filtroDemorado, habilitado])

  return { resultados, buscando, error }
}
