import { useEffect, useState } from 'react'
import { useForm } from '@mantine/form'
import { pacientesRepository } from '../../infrastructure/pacientes/pacientesRepository'
import { parsearError } from '../../infrastructure/http/errorParser'
import { avisarExito } from '../../shared/utils/avisos'
import type { PacienteDto, ValoresInicialesPaciente } from '../../domain/pacientes/types'

export type { ValoresInicialesPaciente }

interface UsePacienteFormOptions {
  abierto: boolean
  pacienteEditar?: PacienteDto | null
  valoresIniciales?: ValoresInicialesPaciente
  onGuardado: (paciente: PacienteDto) => void
  onCerrar: () => void
}

/**
 * Caso de uso: crear o editar un paciente.
 * El formulario solo exige los campos obligatorios; las reglas del padrón (DNI de 7 u 8 dígitos,
 * fecha de nacimiento válida, DNI único) las valida el dominio y su mensaje se muestra en el modal.
 * SRP: solo gestiona el formulario y la operación de guardado.
 * ISP: separado de usePacientes, que maneja la lista.
 */
export function usePacienteForm({
  abierto,
  pacienteEditar,
  valoresIniciales,
  onGuardado,
  onCerrar,
}: UsePacienteFormOptions) {
  const [guardando, setGuardando] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const esEdicion = Boolean(pacienteEditar)

  const form = useForm({
    initialValues: {
      nombre: '',
      apellido: '',
      dni: '',
      telefono: '',
      fechaNacimiento: '',
      domicilio: '',
    },
    validate: {
      nombre: (v) => (v.trim().length === 0 ? 'El nombre es obligatorio.' : null),
      apellido: (v) => (v.trim().length === 0 ? 'El apellido es obligatorio.' : null),
      dni: (v) => (!esEdicion && v.trim().length === 0 ? 'El DNI es obligatorio.' : null),
      telefono: (v) => (v.trim().length === 0 ? 'El teléfono es obligatorio.' : null),
      fechaNacimiento: (v) =>
        v.trim().length === 0 ? 'La fecha de nacimiento es obligatoria.' : null,
    },
  })

  // Sincroniza el formulario al abrir el modal
  useEffect(() => {
    if (!abierto) return

    if (pacienteEditar) {
      form.setValues({
        nombre: pacienteEditar.nombre,
        apellido: pacienteEditar.apellido,
        dni: pacienteEditar.dni,
        telefono: pacienteEditar.telefono,
        fechaNacimiento: pacienteEditar.fechaNacimiento,
        domicilio: pacienteEditar.domicilio ?? '',
      })
    } else {
      form.setValues({
        nombre: valoresIniciales?.nombre ?? '',
        apellido: valoresIniciales?.apellido ?? '',
        dni: valoresIniciales?.dni ?? '',
        telefono: valoresIniciales?.telefono ?? '',
        fechaNacimiento: valoresIniciales?.fechaNacimiento ?? '',
        domicilio: valoresIniciales?.domicilio ?? '',
      })
    }
    form.clearErrors()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [abierto, pacienteEditar, valoresIniciales])

  async function guardar(valores: typeof form.values) {
    setGuardando(true)
    setError(null)
    try {
      const domicilioLimpio = valores.domicilio.trim() || null
      let resultado: PacienteDto

      if (pacienteEditar) {
        resultado = await pacientesRepository.actualizar(pacienteEditar.id, {
          nombre: valores.nombre.trim(),
          apellido: valores.apellido.trim(),
          telefono: valores.telefono.trim(),
          fechaNacimiento: valores.fechaNacimiento,
          domicilio: domicilioLimpio,
        })
        avisarExito('Datos del paciente actualizados correctamente.')
      } else {
        resultado = await pacientesRepository.registrar({
          nombre: valores.nombre.trim(),
          apellido: valores.apellido.trim(),
          dni: valores.dni.replace(/\./g, '').trim(),
          telefono: valores.telefono.trim(),
          fechaNacimiento: valores.fechaNacimiento,
          domicilio: domicilioLimpio,
        })
        avisarExito('Paciente registrado correctamente.')
      }

      onGuardado(resultado)
      cerrar()
    } catch (err) {
      setError(parsearError(err))
    } finally {
      setGuardando(false)
    }
  }

  /** Cierra el modal descartando el error del intento anterior. */
  function cerrar() {
    setError(null)
    onCerrar()
  }

  return { form, guardando, error, esEdicion, guardar, cerrar }
}
