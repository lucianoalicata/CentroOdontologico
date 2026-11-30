import { Link, useParams } from 'react-router-dom'
import { Anchor, Container, Group, Stack, Title } from '@mantine/core'
import { IconArrowLeft } from '@tabler/icons-react'
import { usePaciente } from '../../application/pacientes/usePaciente'
import { rutaHistoriaClinica } from '../../routes/rutas'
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
    <Container size="lg" py="md">
      <Stack gap="md">
        <Anchor component={Link} to={rutaHistoriaClinica(pacienteId)} size="sm">
          <Group gap={4}>
            <IconArrowLeft size={14} />
            Volver a la historia clínica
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
    </Container>
  )
}
