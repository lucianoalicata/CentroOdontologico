import { Badge, Group, Paper, Stack, Text } from '@mantine/core'
import { IconDental } from '@tabler/icons-react'
import {
  describirUbicacion,
  type CambioOdontograma,
} from '../../../domain/odontograma/detallePieza'
import { COLOR_ETAPA } from '../../../domain/odontograma/types'

interface Props {
  cambios: CambioOdontograma[]
}

/** Molecule: registros del odontograma hechos en una atención (pieza, cara, condición, etapa y observaciones). */
export function CambiosOdontograma({ cambios }: Props) {
  if (cambios.length === 0) return null

  return (
    <Paper withBorder radius="md" p="xs" bg="gray.0">
      <Stack gap={6}>
        <Group gap={6}>
          <IconDental size={14} />
          <Text size="xs" fw={700} c="dimmed" tt="uppercase">
            Cambios en el odontograma
          </Text>
        </Group>
        {cambios.map((c) => (
          <Stack key={c.estadoPiezaId} gap={0}>
            <Group gap={6}>
              <Text size="sm" fw={600}>
                {c.condicionNombre}
              </Text>
              <Badge size="xs" variant="light" style={{ color: COLOR_ETAPA[c.etapa] }}>
                {c.etapa}
              </Badge>
              <Text size="xs" c="dimmed">
                {describirUbicacion(c.pieza, c.cara)}
              </Text>
            </Group>
            {c.observaciones && <Text size="sm">{c.observaciones}</Text>}
          </Stack>
        ))}
      </Stack>
    </Paper>
  )
}
