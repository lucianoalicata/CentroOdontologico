import { useState } from 'react'
import {
  Button,
  Group,
  Modal,
  PasswordInput,
  SimpleGrid,
  Stack,
  Text,
  TextInput,
} from '@mantine/core'
import type { AltaOdontologoDto, AltaSecretariaDto, TipoAlta } from '../../../domain/personal/types'

interface Props {
  /** Tipo de alta; null cierra el modal. */
  tipo: TipoAlta | null
  guardando: boolean
  onCerrar: () => void
  onAltaOdontologo: (dto: AltaOdontologoDto) => Promise<boolean>
  onAltaSecretaria: (dto: AltaSecretariaDto) => Promise<boolean>
}

/** Organism: alta de un odontólogo o de una secretaría con su cuenta de acceso. Las reglas las valida la API. */
export function AltaPersonalModal({
  tipo,
  guardando,
  onCerrar,
  onAltaOdontologo,
  onAltaSecretaria,
}: Props) {
  const [campos, setCampos] = useState({
    nombre: '',
    apellido: '',
    email: '',
    password: '',
    matricula: '',
    especialidad: 'Odontología general',
    legajo: '',
  })
  const cambiar = (campo: keyof typeof campos) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setCampos({ ...campos, [campo]: e.currentTarget.value })

  async function guardar(e: React.FormEvent) {
    e.preventDefault()
    const base = {
      nombre: campos.nombre,
      apellido: campos.apellido,
      email: campos.email,
      password: campos.password,
    }
    const ok =
      tipo === 'odontologo'
        ? await onAltaOdontologo({
            ...base,
            matricula: campos.matricula,
            especialidad: campos.especialidad,
          })
        : await onAltaSecretaria({ ...base, legajo: campos.legajo })
    if (ok) onCerrar()
  }

  return (
    <Modal
      opened={tipo !== null}
      onClose={onCerrar}
      title={tipo === 'odontologo' ? 'Nuevo odontólogo' : 'Nueva secretaría'}
      size="lg"
      centered
    >
      <form onSubmit={(e) => void guardar(e)}>
        <Stack>
          <SimpleGrid cols={{ base: 1, sm: 2 }}>
            <TextInput label="Nombre" required value={campos.nombre} onChange={cambiar('nombre')} />
            <TextInput
              label="Apellido"
              required
              value={campos.apellido}
              onChange={cambiar('apellido')}
            />
            <TextInput
              label="Email"
              type="email"
              required
              autoComplete="off"
              value={campos.email}
              onChange={cambiar('email')}
            />
            <PasswordInput
              label="Contraseña inicial"
              description="Al menos 8 caracteres, con letras y números."
              required
              autoComplete="new-password"
              value={campos.password}
              onChange={cambiar('password')}
            />
            {tipo === 'odontologo' ? (
              <>
                <TextInput
                  label="Matrícula"
                  required
                  value={campos.matricula}
                  onChange={cambiar('matricula')}
                />
                <TextInput
                  label="Especialidad"
                  required
                  value={campos.especialidad}
                  onChange={cambiar('especialidad')}
                />
              </>
            ) : (
              <TextInput
                label="Legajo"
                required
                value={campos.legajo}
                onChange={cambiar('legajo')}
              />
            )}
          </SimpleGrid>
          <Text size="xs" c="dimmed">
            Comunicale la contraseña inicial a la persona por un medio seguro.
            {tipo === 'odontologo' && ' Después cargá sus horarios de atención en Horarios.'}
          </Text>
          <Group justify="flex-end">
            <Button variant="default" onClick={onCerrar} disabled={guardando}>
              Cancelar
            </Button>
            <Button type="submit" loading={guardando}>
              Dar de alta
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}
