import { Stack, Text, ThemeIcon } from '@mantine/core'
import { IconInbox } from '@tabler/icons-react'
import type { ReactNode } from 'react'

interface Props {
  /** Texto principal: qué falta. */
  mensaje: string
  /** Indicación de qué hacer, en una línea. */
  descripcion?: string
  icono?: ReactNode
  /** Acción sugerida (por ejemplo, un botón para crear el primer registro). */
  accion?: ReactNode
  /** Variante compacta para listas dentro de una tarjeta. */
  compacto?: boolean
}

/**
 * Atom: estado vacío con un ícono suave, el mensaje y, si corresponde, una acción.
 * Sin estado propio. Solo presentación.
 */
export function EstadoVacio({ mensaje, descripcion, icono, accion, compacto = false }: Props) {
  return (
    <Stack align="center" gap={compacto ? 6 : 'xs'} py={compacto ? 'md' : 'xl'} ta="center">
      <ThemeIcon variant="light" color="gray" size={compacto ? 36 : 48} radius="xl">
        {icono ?? <IconInbox size={compacto ? 18 : 24} stroke={1.6} />}
      </ThemeIcon>
      <Text fw={500} c="gray.7" size={compacto ? 'sm' : 'md'}>
        {mensaje}
      </Text>
      {descripcion && (
        <Text size="sm" c="dimmed" maw={420}>
          {descripcion}
        </Text>
      )}
      {accion}
    </Stack>
  )
}
