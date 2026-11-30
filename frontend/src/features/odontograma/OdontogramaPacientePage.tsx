import { Link, useParams } from 'react-router-dom'
import { Anchor, Group, Stack, Title } from '@mantine/core'
import { IconArrowLeft } from '@tabler/icons-react'
import { usePaciente } from '../../application/pacientes/usePaciente'
import { rutaFichaPaciente } from '../../routes/rutas'
import { edadEnAnios } from '../../shared/utils/fechas'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { OdontogramaPanel } from './OdontogramaPanel'

/** Page: odontograma de un paciente (ruta con el id del paciente). */
export function OdontogramaPacientePage() {
  const { pacienteId: paramPacienteId } = useParams()
  const pacienteId = Number(paramPacienteId)
  const idValido = Number.isInteger(pacienteId) && pacienteId > 0
  if (!idValido) return <EstadoVacio mensaje="El paciente indicado no es válido." />
  return <OdontogramaPaciente pacienteId={pacienteId} />
}

function OdontogramaPaciente({ pacienteId }: { pacienteId: number }) {
  const { paciente } = usePaciente(pacienteId)

  return (
    <Stack gap="md">
      <Anchor component={Link} to={rutaFichaPaciente(pacienteId, 'odontograma')} size="sm">
        <Group gap={4}>
          <IconArrowLeft size={14} />
          Ir a la ficha del paciente
        </Group>
      </Anchor>
      <OdontogramaPanel
        pacienteId={pacienteId}
        edadPaciente={edadEnAnios(paciente?.fechaNacimiento)}
        titulo={
          <Title order={2}>
            Odontograma:{' '}
            {paciente ? `${paciente.apellido}, ${paciente.nombre}` : `paciente #${pacienteId}`}
          </Title>
        }
      />
    </Stack>
  )
}
