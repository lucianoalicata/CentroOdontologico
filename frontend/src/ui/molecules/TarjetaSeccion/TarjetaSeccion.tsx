import { Group, Paper, Text, ThemeIcon } from '@mantine/core'
import type { ReactNode } from 'react'

interface Props {
  titulo: string
  descripcion?: string
  icono?: ReactNode
  /** Acciones a la derecha del título (por ejemplo, "Ver todo"). */
  acciones?: ReactNode
  children: ReactNode
}

/** Molecule: bloque de contenido con encabezado (ícono, título y acciones). */
export function TarjetaSeccion({ titulo, descripcion, icono, acciones, children }: Props) {
  return (
    <Paper withBorder p="lg" shadow="xs">
      <Group justify="space-between" align="flex-start" mb="md" wrap="nowrap">
        <Group gap="sm" wrap="nowrap" align="flex-start">
          {icono && (
            <ThemeIcon variant="light" size={34} radius="md">
              {icono}
            </ThemeIcon>
          )}
          <div>
            <Text fw={600}>{titulo}</Text>
            {descripcion && (
              <Text size="sm" c="dimmed">
                {descripcion}
              </Text>
            )}
          </div>
        </Group>
        {acciones}
      </Group>
      {children}
    </Paper>
  )
}
