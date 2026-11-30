import { Button, Group, Text, Title } from '@mantine/core'
import type { ReactNode } from 'react'

interface Props {
  titulo: string
  descripcion?: ReactNode
  etiquetaAccion?: string
  iconoAccion?: ReactNode
  onAccion?: () => void
  /** Contenido adicional a la derecha (filtros o acciones secundarias). */
  extra?: ReactNode
}

/**
 * Molecule: cabecera de página con título, descripción y acción principal.
 * Reutilizable en cualquier pantalla con una acción de creación.
 */
export function CabeceraPagina({
  titulo,
  descripcion,
  etiquetaAccion,
  iconoAccion,
  onAccion,
  extra,
}: Props) {
  return (
    <Group justify="space-between" align="flex-end" wrap="wrap" gap="md">
      <div>
        <Title order={2} c="gray.9">
          {titulo}
        </Title>
        {descripcion && (
          <Text size="sm" c="dimmed" mt={4}>
            {descripcion}
          </Text>
        )}
      </div>
      <Group gap="sm">
        {extra}
        {etiquetaAccion && onAccion && (
          <Button leftSection={iconoAccion} onClick={onAccion}>
            {etiquetaAccion}
          </Button>
        )}
      </Group>
    </Group>
  )
}
