import { useCallback, useEffect, useState } from 'react'
import type {
  AfiliacionDto,
  GuardarAfiliacionDto,
  ObraSocialDto,
} from '../../domain/obrasSociales/types'
import { obrasSocialesRepository } from '../../infrastructure/obrasSociales/obrasSocialesRepository'
import { avisarError, avisarExito } from '../../shared/utils/avisos'

/** Caso de uso: coberturas del paciente (afiliaciones y su verificación). */
export function useAfiliaciones(pacienteId: number) {
  const [afiliaciones, setAfiliaciones] = useState<AfiliacionDto[]>([])
  const [obrasSociales, setObrasSociales] = useState<ObraSocialDto[]>([])
  const [cargando, setCargando] = useState(true)
  const [procesandoId, setProcesandoId] = useState<number | null>(null)
  const [recarga, setRecarga] = useState(0)

  useEffect(() => {
    let cancelado = false
    async function cargar() {
      setCargando(true)
      try {
        const [lista, catalogo] = await Promise.all([
          obrasSocialesRepository.listarAfiliaciones(pacienteId),
          obrasSocialesRepository.listarActivas(),
        ])
        if (!cancelado) {
          setAfiliaciones(lista)
          setObrasSociales(catalogo)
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

  async function registrar(dto: GuardarAfiliacionDto): Promise<boolean> {
    try {
      await obrasSocialesRepository.registrarAfiliacion(pacienteId, dto)
      avisarExito('Afiliación registrada. Verificala con la obra social antes de facturar.')
      recargar()
      return true
    } catch (error) {
      avisarError(error)
      return false
    }
  }

  async function verificar(afiliacion: AfiliacionDto) {
    setProcesandoId(afiliacion.id)
    try {
      const resultado = await obrasSocialesRepository.verificarAfiliacion(afiliacion.id)
      if (resultado.puedeFacturarse)
        avisarExito(resultado.detalleVerificacion ?? 'Afiliación activa.', 'Verificación')
      else
        avisarError(
          resultado.detalleVerificacion ?? 'La afiliación no está activa.',
          'Verificación',
        )
      recargar()
    } catch (error) {
      avisarError(error)
    } finally {
      setProcesandoId(null)
    }
  }

  async function darDeBaja(afiliacion: AfiliacionDto) {
    setProcesandoId(afiliacion.id)
    try {
      await obrasSocialesRepository.darDeBajaAfiliacion(afiliacion.id)
      avisarExito('Afiliación dada de baja.')
      recargar()
    } catch (error) {
      avisarError(error)
    } finally {
      setProcesandoId(null)
    }
  }

  // Obras sociales a las que todavía no está afiliado.
  const disponibles = obrasSociales.filter(
    (o) => !afiliaciones.some((a) => a.obraSocialId === o.id),
  )

  return {
    afiliaciones,
    disponibles,
    cargando,
    procesandoId,
    registrar,
    verificar,
    darDeBaja,
    recargar,
  }
}
