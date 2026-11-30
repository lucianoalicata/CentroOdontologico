import { useState } from 'react'
import {
  Alert,
  Button,
  Group,
  PasswordInput,
  SimpleGrid,
  Stack,
  Text,
  TextInput,
} from '@mantine/core'
import { IconAddressBook, IconId, IconLock } from '@tabler/icons-react'
import { useMisDatos } from '../../application/portal/useMisDatos'
import { cambiaElEmail, errorConfirmacion, type MisDatosDto } from '../../domain/portal/misDatos'
import { formatearFechaCalendario } from '../../shared/utils/fechas'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { TarjetaSeccion } from '../../ui/molecules/TarjetaSeccion/TarjetaSeccion'

type UseMisDatos = ReturnType<typeof useMisDatos>

function Dato({ etiqueta, valor }: { etiqueta: string; valor: string }) {
  return (
    <Stack gap={2}>
      <Text size="xs" c="dimmed" tt="uppercase" fw={600}>
        {etiqueta}
      </Text>
      <Text size="sm">{valor}</Text>
    </Stack>
  )
}

function FormContacto({
  datos,
  onGuardar,
  guardando,
}: {
  datos: MisDatosDto
  onGuardar: UseMisDatos['actualizarContacto']
  guardando: boolean
}) {
  const [telefono, setTelefono] = useState(datos.telefono)
  const [email, setEmail] = useState(datos.email)
  const [password, setPassword] = useState('')
  const pidePassword = cambiaElEmail(datos.email, email)
  const sinCambios = !pidePassword && telefono.trim() === datos.telefono

  async function guardar(e: React.FormEvent) {
    e.preventDefault()
    const ok = await onGuardar({
      telefono,
      email,
      passwordActual: pidePassword ? password : null,
    })
    if (ok) setPassword('')
  }

  return (
    <form onSubmit={(e) => void guardar(e)}>
      <Stack>
        <SimpleGrid cols={{ base: 1, sm: 2 }}>
          <TextInput
            label="Teléfono"
            autoComplete="tel"
            required
            value={telefono}
            onChange={(e) => setTelefono(e.currentTarget.value)}
          />
          <TextInput
            label="Email"
            type="email"
            autoComplete="email"
            required
            value={email}
            onChange={(e) => setEmail(e.currentTarget.value)}
            description="Es el usuario con el que ingresás al portal."
          />
        </SimpleGrid>
        {pidePassword && (
          <PasswordInput
            label="Contraseña actual"
            description="Para cambiar el email confirmá tu contraseña."
            autoComplete="current-password"
            required
            value={password}
            onChange={(e) => setPassword(e.currentTarget.value)}
            maw={360}
          />
        )}
        <Group justify="flex-end">
          <Button type="submit" loading={guardando} disabled={sinCambios}>
            Guardar contacto
          </Button>
        </Group>
      </Stack>
    </form>
  )
}

function FormContrasena({
  onCambiar,
  cambiando,
}: {
  onCambiar: UseMisDatos['cambiarContrasena']
  cambiando: boolean
}) {
  const [actual, setActual] = useState('')
  const [nueva, setNueva] = useState('')
  const [confirmacion, setConfirmacion] = useState('')
  const error = errorConfirmacion(nueva, confirmacion)

  async function cambiar(e: React.FormEvent) {
    e.preventDefault()
    if (nueva !== confirmacion) return
    const ok = await onCambiar({ passwordActual: actual, passwordNueva: nueva })
    if (ok) {
      setActual('')
      setNueva('')
      setConfirmacion('')
    }
  }

  return (
    <form onSubmit={(e) => void cambiar(e)}>
      <Stack>
        <SimpleGrid cols={{ base: 1, sm: 3 }}>
          <PasswordInput
            label="Contraseña actual"
            autoComplete="current-password"
            required
            value={actual}
            onChange={(e) => setActual(e.currentTarget.value)}
          />
          <PasswordInput
            label="Contraseña nueva"
            description="Al menos 8 caracteres, con letras y números."
            autoComplete="new-password"
            required
            value={nueva}
            onChange={(e) => setNueva(e.currentTarget.value)}
          />
          <PasswordInput
            label="Repetir contraseña nueva"
            autoComplete="new-password"
            required
            value={confirmacion}
            error={error}
            onChange={(e) => setConfirmacion(e.currentTarget.value)}
          />
        </SimpleGrid>
        <Group justify="flex-end">
          <Button
            type="submit"
            loading={cambiando}
            disabled={!actual || !nueva || nueva !== confirmacion}
          >
            Cambiar contraseña
          </Button>
        </Group>
      </Stack>
    </form>
  )
}

/** Page: datos de la cuenta del paciente en el portal (contacto y contraseña). */
export function MisDatosPage() {
  const misDatos = useMisDatos()
  const { datos, cargando, error } = misDatos

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Mis datos"
        descripcion="Tus datos personales, de contacto y el acceso al portal."
      />

      {cargando && !datos ? (
        <EstadoCargando filas={5} alto={28} />
      ) : !datos ? (
        <Alert color="red" variant="light">
          {error ?? 'No se pudieron cargar tus datos.'}
        </Alert>
      ) : (
        <>
          <TarjetaSeccion
            titulo="Datos de la ficha"
            descripcion="Los mantiene la clínica. Si alguno no es correcto, pedí la corrección en recepción."
            icono={<IconId size={18} />}
          >
            <SimpleGrid cols={{ base: 1, sm: 2, md: 4 }}>
              <Dato etiqueta="Apellido y nombre" valor={`${datos.apellido}, ${datos.nombre}`} />
              <Dato etiqueta="DNI" valor={datos.dni} />
              <Dato etiqueta="Nacimiento" valor={formatearFechaCalendario(datos.fechaNacimiento)} />
              <Dato etiqueta="Domicilio" valor={datos.domicilio ?? 'Sin domicilio cargado'} />
            </SimpleGrid>
          </TarjetaSeccion>

          <TarjetaSeccion
            titulo="Contacto"
            descripcion="Usamos estos datos para avisarte de tus turnos."
            icono={<IconAddressBook size={18} />}
          >
            <FormContacto
              key={`${datos.email}|${datos.telefono}`}
              datos={datos}
              onGuardar={misDatos.actualizarContacto}
              guardando={misDatos.guardandoContacto}
            />
          </TarjetaSeccion>

          <TarjetaSeccion titulo="Contraseña" icono={<IconLock size={18} />}>
            <FormContrasena
              onCambiar={misDatos.cambiarContrasena}
              cambiando={misDatos.cambiandoContrasena}
            />
          </TarjetaSeccion>
        </>
      )}
    </Stack>
  )
}
