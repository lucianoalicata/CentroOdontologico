import { useCallback, useEffect, useState } from 'react'
import type { ObraSocialDto, PresentacionDto } from '../../domain/obrasSociales/types'
import {
  obrasSocialesRepository,
  presentacionesRepository,
} from '../../infrastructure/obrasSociales/obrasSocialesRepository'
import { avisarError, avisarExito } from '../../shared/utils/avisos'

/** Caso de uso: presentaciones mensuales a obras sociales (secretaría y administrador). */
export function usePresentaciones() {
  const [obrasSociales, setObrasSociales] = useState<ObraSocialDto[]>([])
  const [presentaciones, setPresentaciones] = useState<PresentacionDto[]>([])
  const [seleccionada, setSeleccionada] = useState<PresentacionDto | null>(null)
  const [cargando, setCargando] = useState(true)
  const [procesando, setProcesando] = useState(false)
  const [recarga, setRecarga] = useState(0)

  useEffect(() => {
    let cancelado = false
    async function cargar() {
      setCargando(true)
      try {
        const [catalogo, lista] = await Promise.all([
          obrasSocialesRepository.listarActivas(),
          presentacionesRepository.listar(),
        ])
        if (!cancelado) {
          setObrasSociales(catalogo)
          setPresentaciones(lista)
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
  }, [recarga])

  /** Ejecuta una operación sobre la presentación y muestra su versión actualizada. */
  const ejecutar = useCallback(async (accion: () => Promise<PresentacionDto>, mensaje?: string) => {
    setProcesando(true)
    try {
      const actualizada = await accion()
      setSeleccionada(actualizada)
      setRecarga((n) => n + 1)
      if (mensaje) avisarExito(mensaje)
      return true
    } catch (error) {
      avisarError(error)
      return false
    } finally {
      setProcesando(false)
    }
  }, [])

  return {
    obrasSociales,
    presentaciones,
    seleccionada,
    cargando,
    procesando,
    seleccionar: (p: PresentacionDto | null) => setSeleccionada(p),
    armar: (obraSocialId: number, anio: number, mes: number) =>
      ejecutar(
        () => presentacionesRepository.armar(obraSocialId, anio, mes),
        'Presentación actualizada con las prestaciones del mes.',
      ),
    marcarCargado: (id: number, itemCargoId: number, codigo: string) =>
      ejecutar(() => presentacionesRepository.marcarCargado(id, itemCargoId, codigo)),
    presentar: (id: number) =>
      ejecutar(
        () => presentacionesRepository.presentar(id),
        'Presentación marcada como presentada.',
      ),
    registrarResultado: (
      id: number,
      itemCargoId: number,
      aceptado: boolean,
      motivo: string | null,
    ) =>
      ejecutar(() =>
        presentacionesRepository.registrarResultado(id, itemCargoId, aceptado, motivo),
      ),
  }
}
