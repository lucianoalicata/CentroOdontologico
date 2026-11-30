import { useState } from 'react'
import { useConsulta } from '../comun/useConsulta'
import { portalRepository } from '../../infrastructure/portal/portalRepository'
import { useAuth } from '../../auth/useAuth'
import { avisarError, avisarExito } from '../../shared/utils/avisos'
import type { ActualizarContactoDto, CambiarContrasenaDto } from '../../domain/portal/misDatos'

/** Caso de uso: "Mis datos" del portal. Las reglas (contraseña, email único) las aplica la API. */
export function useMisDatos() {
  const consulta = useConsulta(() => portalRepository.obtenerMisDatos(), [])
  const { refrescarSesion } = useAuth()
  const [guardandoContacto, setGuardandoContacto] = useState(false)
  const [cambiandoContrasena, setCambiandoContrasena] = useState(false)

  async function actualizarContacto(dto: ActualizarContactoDto): Promise<boolean> {
    setGuardandoContacto(true)
    try {
      await portalRepository.actualizarContacto(dto)
      consulta.recargar()
      await refrescarSesion()
      avisarExito('Tus datos de contacto quedaron actualizados.')
      return true
    } catch (err) {
      avisarError(err, 'No se pudieron guardar tus datos')
      return false
    } finally {
      setGuardandoContacto(false)
    }
  }

  async function cambiarContrasena(dto: CambiarContrasenaDto): Promise<boolean> {
    setCambiandoContrasena(true)
    try {
      await portalRepository.cambiarContrasena(dto)
      avisarExito('Tu contraseña quedó actualizada.')
      return true
    } catch (err) {
      avisarError(err, 'No se pudo cambiar la contraseña')
      return false
    } finally {
      setCambiandoContrasena(false)
    }
  }

  return {
    ...consulta,
    datos: consulta.datos,
    actualizarContacto,
    guardandoContacto,
    cambiarContrasena,
    cambiandoContrasena,
  }
}
