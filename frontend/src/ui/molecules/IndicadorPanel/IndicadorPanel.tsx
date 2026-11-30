import { Group, Paper, Stack, Text, ThemeIcon } from '@mantine/core'
import type { ReactNode } from 'react'

interface Props {
  etiqueta: string
  valor: ReactNode
  detalle?: ReactNode
  icono: ReactNode
  color?: string
}

/** Molecule: indicador de un panel de inicio (valor destacado con su etiqueta). Solo presentación. */
export function IndicadorPanel({ etiqueta, valor, detalle, icono, color = 'clinica' }: Props) {
  return (
    <Paper withBorder p="md" shadow="xs">
      <Group justify="space-between" align="flex-start" wrap="nowrap">
        <Stack gap={2}>
          <Text size="xs" c="dimmed" tt="uppercase" fw={600}>
            {etiqueta}
          </Text>
          <Text fz={26} fw={700} lh={1.2}>
            {valor}
          </Text>
          {detalle && (
            <Text size="xs" c="dimmed">
              {detalle}
            </Text>
          )}
        </Stack>
        <ThemeIcon variant="light" color={color} size={38} radius="md">
          {icono}
        </ThemeIcon>
      </Group>
    </Paper>
  )
}
