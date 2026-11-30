import { Badge, SimpleGrid, Stack, Text } from '@mantine/core'
import type { PacienteDto } from '../../../domain/pacientes/types'
import { edadEnAnios, formatearFechaCalendario } from '../../../shared/utils/fechas'

interface Props {
  paciente: PacienteDto
}

function Dato({ etiqueta, valor }: { etiqueta: string; valor: React.ReactNode }) {
  return (
    <Stack gap={2}>
      <Text size="xs" c="dimmed" tt="uppercase" fw={600}>
        {etiqueta}
      </Text>
      <Text size="sm">{valor}</Text>
    </Stack>
  )
}

/** Organism: datos personales y de contacto del paciente, en modo lectura. */
export function DatosPaciente({ paciente }: Props) {
  const edad = edadEnAnios(paciente.fechaNacimiento)
  return (
    <SimpleGrid cols={{ base: 1, sm: 2, md: 3 }} spacing="lg">
      <Dato etiqueta="Apellido y nombre" valor={`${paciente.apellido}, ${paciente.nombre}`} />
      <Dato etiqueta="DNI" valor={paciente.dni} />
      <Dato
        etiqueta="Nacimiento"
        valor={`${formatearFechaCalendario(paciente.fechaNacimiento)}${edad !== null ? ` (${edad} años)` : ''}`}
      />
      <Dato etiqueta="Teléfono" valor={paciente.telefono} />
      <Dato etiqueta="Domicilio" valor={paciente.domicilio ?? 'Sin domicilio cargado'} />
      <Dato
        etiqueta="Portal del paciente"
        valor={
          <Badge color={paciente.tieneCuentaWeb ? 'teal' : 'gray'} variant="light">
            {paciente.tieneCuentaWeb ? 'Con cuenta web' : 'Sin cuenta web'}
          </Badge>
        }
      />
    </SimpleGrid>
  )
}
