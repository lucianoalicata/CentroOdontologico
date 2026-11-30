import { useState } from 'react'
import { useForm } from '@mantine/form'
import { useAuth } from '../../auth/useAuth'
import { parsearError } from '../../infrastructure/http/errorParser'

/**
 * Caso de uso: crear la cuenta web del paciente. El formulario solo exige los campos y que las
 * contraseñas coincidan; las reglas (contraseña segura, DNI, titularidad de la ficha, email único)
 * las aplica la API y su mensaje se muestra tal cual.
 */
export function useRegistroPaciente() {
  const { registrarPaciente } = useAuth()
  const [enviando, setEnviando] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const form = useForm({
    initialValues: {
      nombre: '',
      apellido: '',
      dni: '',
      fechaNacimiento: '',
      telefono: '',
      email: '',
      password: '',
      confirmacion: '',
    },
    validate: {
      nombre: (v) => (v.trim() ? null : 'Ingresá tu nombre.'),
      apellido: (v) => (v.trim() ? null : 'Ingresá tu apellido.'),
      dni: (v) => (v.trim() ? null : 'Ingresá tu DNI.'),
      fechaNacimiento: (v) => (v ? null : 'Ingresá tu fecha de nacimiento.'),
      telefono: (v) => (v.trim() ? null : 'Ingresá un teléfono de contacto.'),
      email: (v) => (v.trim() ? null : 'Ingresá tu correo electrónico.'),
      password: (v) => (v ? null : 'Elegí una contraseña.'),
      confirmacion: (v, valores) =>
        v === valores.password ? null : 'Las contraseñas no coinciden.',
    },
  })

  async function registrar(valores: typeof form.values) {
    setEnviando(true)
    setError(null)
    try {
      await registrarPaciente({
        nombre: valores.nombre.trim(),
        apellido: valores.apellido.trim(),
        dni: valores.dni.replace(/\./g, '').trim(),
        fechaNacimiento: valores.fechaNacimiento,
        telefono: valores.telefono.trim(),
        email: valores.email.trim(),
        password: valores.password,
      })
    } catch (err) {
      setError(parsearError(err))
    } finally {
      setEnviando(false)
    }
  }

  return { form, enviando, error, registrar }
}
