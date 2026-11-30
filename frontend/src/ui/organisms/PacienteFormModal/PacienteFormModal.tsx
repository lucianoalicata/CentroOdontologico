import { Alert, Button, Group, Modal, Stack, TextInput } from '@mantine/core'
import { usePacienteForm } from '../../../application/pacientes/usePacienteForm'
import {
  LONGITUD_MAXIMA_PACIENTE,
  type PacienteDto,
  type ValoresInicialesPaciente,
} from '../../../domain/pacientes/types'
import { fechaLocalIso } from '../../../shared/utils/fechas'

interface Props {
  abierto: boolean
  onCerrar: () => void
  onGuardado: (paciente: PacienteDto) => void
  pacienteEditar?: PacienteDto | null
  valoresIniciales?: ValoresInicialesPaciente
}

/**
 * Organism: modal de creación/edición de paciente.
 * Delega toda la lógica al hook usePacienteForm (DIP).
 */
export function PacienteFormModal({
  abierto,
  onCerrar,
  onGuardado,
  pacienteEditar,
  valoresIniciales,
}: Props) {
  const { form, guardando, error, esEdicion, guardar, cerrar } = usePacienteForm({
    abierto,
    pacienteEditar,
    valoresIniciales,
    onGuardado,
    onCerrar,
  })

  return (
    <Modal
      opened={abierto}
      onClose={cerrar}
      title={esEdicion ? 'Editar paciente' : 'Nuevo paciente'}
      size="md"
    >
      <form onSubmit={form.onSubmit(guardar)}>
        <Stack>
          {error && (
            <Alert color="red" variant="light">
              {error}
            </Alert>
          )}

          <Group grow>
            <TextInput
              label="Nombre"
              required
              maxLength={LONGITUD_MAXIMA_PACIENTE.nombre}
              {...form.getInputProps('nombre')}
            />
            <TextInput
              label="Apellido"
              required
              maxLength={LONGITUD_MAXIMA_PACIENTE.apellido}
              {...form.getInputProps('apellido')}
            />
          </Group>

          <Group grow>
            <TextInput
              label="DNI"
              placeholder="Sin puntos"
              description={esEdicion ? 'El DNI no se modifica' : undefined}
              inputMode="numeric"
              maxLength={10}
              required={!esEdicion}
              disabled={esEdicion}
              {...form.getInputProps('dni')}
            />
            <TextInput
              label="Fecha de nacimiento"
              type="date"
              required
              max={fechaLocalIso()}
              {...form.getInputProps('fechaNacimiento')}
            />
          </Group>

          <TextInput
            label="Teléfono"
            required
            maxLength={LONGITUD_MAXIMA_PACIENTE.telefono}
            {...form.getInputProps('telefono')}
          />
          <TextInput
            label="Domicilio"
            placeholder="Calle, número, localidad (opcional)"
            maxLength={LONGITUD_MAXIMA_PACIENTE.domicilio}
            {...form.getInputProps('domicilio')}
          />

          <Group justify="flex-end" mt="md">
            <Button variant="default" onClick={cerrar} disabled={guardando}>
              Cancelar
            </Button>
            <Button type="submit" loading={guardando}>
              {esEdicion ? 'Guardar cambios' : 'Registrar paciente'}
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}
