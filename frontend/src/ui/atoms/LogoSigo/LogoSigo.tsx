import { Group, Stack, Text } from '@mantine/core'

interface Props {
  /** Tamaño del isotipo en píxeles. */
  tamanio?: number
  /** Muestra el nombre del sistema al lado del isotipo. */
  conNombre?: boolean
  /** Variante para fondos oscuros (texto claro). */
  invertido?: boolean
}

/** Atom: isotipo de SIGO (una pieza dental) con el nombre opcional. Es el mismo dibujo del favicon. */
export function LogoSigo({ tamanio = 34, conNombre = false, invertido = false }: Props) {
  return (
    <Group gap="sm" wrap="nowrap">
      <svg width={tamanio} height={tamanio} viewBox="0 0 32 32" role="img" aria-label="SIGO">
        <rect
          width="32"
          height="32"
          rx="8"
          fill={invertido ? '#ffffff' : 'var(--mantine-color-clinica-7)'}
        />
        <path
          fill={invertido ? 'var(--mantine-color-clinica-7)' : '#ffffff'}
          d="M11.3 6.5c-3 0-5.3 2.4-5.3 5.6 0 3 .9 4.6 1.7 6.6.8 2.1 1 4.9 1.7 6.6.4 1 1.1 1.7 1.9 1.7 1.4 0 1.7-1.6 2-3.4.4-2.2.8-3.9 2.7-3.9s2.3 1.7 2.7 3.9c.3 1.8.6 3.4 2 3.4.8 0 1.5-.7 1.9-1.7.7-1.7.9-4.5 1.7-6.6.8-2 1.7-3.6 1.7-6.6 0-3.2-2.3-5.6-5.3-5.6-2 0-3 1-4.7 1-1.7 0-2.7-1-4.7-1z"
        />
      </svg>
      {conNombre && (
        <Stack gap={0}>
          <Text
            fw={700}
            size="lg"
            lh={1.1}
            c={invertido ? 'white' : 'clinica.8'}
            style={{ letterSpacing: 0.5 }}
          >
            SIGO
          </Text>
          <Text size="xs" c={invertido ? 'clinica.1' : 'dimmed'} lh={1.2}>
            Centro Odontológico
          </Text>
        </Stack>
      )}
    </Group>
  )
}
