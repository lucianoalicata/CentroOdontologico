import {
  Alert,
  Anchor,
  Button,
  Group,
  PasswordInput,
  SimpleGrid,
  Stack,
  Text,
  TextInput,
} from '@mantine/core'
import { IconInfoCircle } from '@tabler/icons-react'
import { Link, Navigate } from 'react-router-dom'
import { useRegistroPaciente } from '../../application/identidad/useRegistroPaciente'
import { useAuth } from '../../auth/useAuth'
import { LayoutAcceso } from '../../layouts/LayoutAcceso'
import { RUTAS, rutaInicial } from '../../routes/rutas'
import { fechaLocalIso } from '../../shared/utils/fechas'
import { Spinner } from '../../ui/atoms/Spinner/Spinner'

/** Page: alta de la cuenta web del paciente. Si la clínica ya tiene su ficha, la cuenta se vincula a ella. */
export function RegistroPacientePage() {
  const { usuario, cargando } = useAuth()
  const { form, enviando, error, registrar } = useRegistroPaciente()

  if (cargando) return <Spinner />
  if (usuario) return <Navigate to={rutaInicial(usuario.roles)} replace />

  return (
    <LayoutAcceso
      titulo="Crear cuenta de paciente"
      descripcion="Con tu cuenta podés reservar turnos y consultar tu información en la clínica."
    >
      <Alert variant="light" color="clinica" icon={<IconInfoCircle size={18} />}>
        Si ya te atendiste en la clínica, usá el mismo DNI y fecha de nacimiento de tu ficha: tu
        cuenta quedará vinculada a tu historia.
      </Alert>

      <form onSubmit={form.onSubmit(registrar)}>
        <Stack gap="sm">
          <SimpleGrid cols={{ base: 1, xs: 2 }} spacing="sm">
            <TextInput label="Nombre" autoComplete="given-name" {...form.getInputProps('nombre')} />
            <TextInput
              label="Apellido"
              autoComplete="family-name"
              {...form.getInputProps('apellido')}
            />
            <TextInput
              label="DNI"
              placeholder="Sin puntos"
              inputMode="numeric"
              maxLength={10}
              {...form.getInputProps('dni')}
            />
            <TextInput
              label="Fecha de nacimiento"
              type="date"
              max={fechaLocalIso()}
              {...form.getInputProps('fechaNacimiento')}
            />
          </SimpleGrid>
          <TextInput
            label="Teléfono"
            autoComplete="tel"
            placeholder="Ej. 381 555-0000"
            {...form.getInputProps('telefono')}
          />
          <TextInput
            label="Correo electrónico"
            type="email"
            autoComplete="email"
            {...form.getInputProps('email')}
          />
          <SimpleGrid cols={{ base: 1, xs: 2 }} spacing="sm">
            <PasswordInput
              label="Contraseña"
              autoComplete="new-password"
              description="Al menos 8 caracteres, con letras y números."
              {...form.getInputProps('password')}
            />
            <PasswordInput
              label="Repetir contraseña"
              autoComplete="new-password"
              {...form.getInputProps('confirmacion')}
            />
          </SimpleGrid>

          {error && (
            <Alert color="red" variant="light" role="alert">
              {error}
            </Alert>
          )}

          <Group grow mt="xs">
            <Button type="submit" loading={enviando} size="md">
              Crear cuenta
            </Button>
          </Group>
        </Stack>
      </form>

      <Text size="sm" c="dimmed" ta="center">
        ¿Ya tenés cuenta?{' '}
        <Anchor component={Link} to={RUTAS.login} fw={600}>
          Iniciá sesión
        </Anchor>
      </Text>
    </LayoutAcceso>
  )
}
