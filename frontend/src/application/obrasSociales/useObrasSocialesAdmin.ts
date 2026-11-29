import { useEffect, useState } from 'react'
import type { GuardarObraSocialDto, ObraSocialDto } from '../../domain/obrasSociales/types'
import { obrasSocialesRepository } from '../../infrastructure/obrasSociales/obrasSocialesRepository'
import { avisarError, avisarExito } from '../../shared/utils/avisos'

/** Caso de uso: gestionar las obras sociales con las que trabaja la clínica (administrador). */
export function useObrasSocialesAdmin() {
  const [obrasSociales, setObrasSociales] = useState<ObraSocialDto[]>([])
  const [cargando, setCargando] = useState(true)
  const [recarga, setRecarga] = useState(0)

  useEffect(() => {
    let cancelado = false
    async function cargar() {
      setCargando(true)
      try {
        const lista = await obrasSocialesRepository.listarTodas()
        if (!cancelado) setObrasSociales(lista)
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

  async function ejecutar(accion: () => Promise<unknown>, mensaje: string): Promise<boolean> {
    try {
      await accion()
      avisarExito(mensaje)
      setRecarga((n) => n + 1)
      return true
    } catch (error) {
      avisarError(error)
      return false
    }
  }

  return {
    obrasSociales,
    cargando,
    guardar: (dto: GuardarObraSocialDto, id?: number) =>
      ejecutar(
        () =>
          id ? obrasSocialesRepository.actualizar(id, dto) : obrasSocialesRepository.crear(dto),
        id ? 'Obra social actualizada.' : 'Obra social registrada.',
      ),
    darDeBaja: (o: ObraSocialDto) =>
      ejecutar(() => obrasSocialesRepository.darDeBaja(o.id), 'Obra social dada de baja.'),
    reactivar: (o: ObraSocialDto) =>
      ejecutar(() => obrasSocialesRepository.reactivar(o.id), 'Obra social reactivada.'),
  }
}
