import { useState } from 'react'
import type { FormEvent } from 'react'
import { Alert, Anchor, Button, PasswordInput, Stack, Text, TextInput } from '@mantine/core'
import { Link, Navigate } from 'react-router-dom'
import { parsearError } from '../../infrastructure/http/errorParser'
import { useAuth } from '../../auth/useAuth'
import { LayoutAcceso } from '../../layouts/LayoutAcceso'
import { RUTAS, rutaInicial } from '../../routes/rutas'
import { Spinner } from '../../ui/atoms/Spinner/Spinner'

/**
 * Page: inicio de sesión del personal y de los pacientes.
 * Responsabilidad única: renderizar el formulario de login.
 * La lógica de autenticación vive en useAuth (DIP).
 */
export function LoginPage() {
  const { usuario, cargando, login } = useAuth()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  if (cargando) return <Spinner />

  if (usuario) {
    return <Navigate to={rutaInicial(usuario.roles)} replace />
  }

  async function enviar(evento: FormEvent) {
    evento.preventDefault()
    setError(null)
    setEnviando(true)

    try {
      await login({ email, password })
    } catch (e) {
      setError(parsearError(e))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <LayoutAcceso
      titulo="Iniciar sesión"
      descripcion="Ingresá con el correo y la contraseña de tu cuenta."
    >
      <form onSubmit={enviar}>
        <Stack>
          <TextInput
            label="Correo electrónico"
            type="email"
            autoComplete="username"
            placeholder="nombre@correo.com"
            value={email}
            onChange={(e) => setEmail(e.currentTarget.value)}
            required
            size="md"
          />
          <PasswordInput
            label="Contraseña"
            autoComplete="current-password"
            value={password}
            onChange={(e) => setPassword(e.currentTarget.value)}
            required
            size="md"
          />

          {error && (
            <Alert color="red" variant="light" role="alert">
              {error}
            </Alert>
          )}

          <Button type="submit" fullWidth loading={enviando} size="md">
            Ingresar
          </Button>
        </Stack>
      </form>

      <Text size="sm" c="dimmed" ta="center">
        ¿Sos paciente y todavía no tenés cuenta?{' '}
        <Anchor component={Link} to={RUTAS.registro} fw={600}>
          Creá tu cuenta
        </Anchor>
      </Text>
    </LayoutAcceso>
  )
}
