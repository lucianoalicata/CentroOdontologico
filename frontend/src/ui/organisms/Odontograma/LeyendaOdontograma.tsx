import { Badge, Box, Group, Paper, Stack, Text } from '@mantine/core';
import {
  COLOR_ETAPA,
  CONDICIONES_DENTALES,
  type EtapaPieza,
} from '../../../domain/odontograma/types';

export function LeyendaOdontograma() {
  const etapas: EtapaPieza[] = ['Existente', 'Planificado', 'Realizado'];

  return (
    <Paper withBorder p="sm" radius="md">
      <Stack gap="xs">
        <Group gap="md" wrap="wrap">
          <Text size="xs" fw={700} c="dimmed" tt="uppercase">
            Etapas:
          </Text>
          {etapas.map((etapa) => (
            <Group key={etapa} gap={6}>
              <Box
                w={10}
                h={10}
                style={{ borderRadius: '50%', backgroundColor: COLOR_ETAPA[etapa] }}
              />
              <Text size="xs">{etapa}</Text>
            </Group>
          ))}
        </Group>

        <Group gap="sm" wrap="wrap">
          <Text size="xs" fw={700} c="dimmed" tt="uppercase">
            Condiciones:
          </Text>
          {CONDICIONES_DENTALES.map((cond) => (
            <Badge
              key={cond.id}
              variant="light"
              size="sm"
              leftSection={
                <Box
                  w={8}
                  h={8}
                  style={{ borderRadius: '50%', backgroundColor: cond.color }}
                />
              }
            >
              {cond.signo} · {cond.nombre}
            </Badge>
          ))}
        </Group>
      </Stack>
    </Paper>
  );
}