import { useState } from 'react'
import { useConsulta } from '../comun/useConsulta'
import { personalRepository } from '../../infrastructure/personal/personalRepository'
import { avisarError, avisarExito } from '../../shared/utils/avisos'
import type { AltaOdontologoDto, AltaSecretariaDto } from '../../domain/personal/types'

/** Caso de uso: gestión del personal. Las reglas (permisos, turnos pendientes, contraseña) las aplica la API. */
export function usePersonal(inactivos: boolean) {
  const consulta = useConsulta(() => personalRepository.listar(inactivos), [inactivos])
  const [procesando, setProcesando] = useState(false)

  async function ejecutar(
    accion: () => Promise<unknown>,
    exito: string,
    titulo: string,
  ): Promise<boolean> {
    setProcesando(true)
    try {
      await accion()
      avisarExito(exito)
      consulta.recargar()
      return true
    } catch (err) {
      avisarError(err, titulo)
      return false
    } finally {
      setProcesando(false)
    }
  }

  return {
    ...consulta,
    personal: consulta.datos ?? [],
    procesando,
    altaOdontologo: (dto: AltaOdontologoDto) =>
      ejecutar(
        () => personalRepository.altaOdontologo(dto),
        'El odontólogo quedó dado de alta.',
        'No se pudo dar de alta',
      ),
    altaSecretaria: (dto: AltaSecretariaDto) =>
      ejecutar(
        () => personalRepository.altaSecretaria(dto),
        'La secretaría quedó dada de alta.',
        'No se pudo dar de alta',
      ),
    darDeBaja: (usuarioId: number) =>
      ejecutar(
        () => personalRepository.darDeBaja(usuarioId),
        'La cuenta quedó dada de baja.',
        'No se pudo dar de baja',
      ),
    reactivar: (usuarioId: number) =>
      ejecutar(
        () => personalRepository.reactivar(usuarioId),
        'La cuenta quedó reactivada.',
        'No se pudo reactivar',
      ),
    restablecerContrasena: (usuarioId: number, password: string) =>
      ejecutar(
        () => personalRepository.restablecerContrasena(usuarioId, password),
        'La contraseña provisoria quedó guardada. Comunicásela a la persona.',
        'No se pudo restablecer',
      ),
  }
}
