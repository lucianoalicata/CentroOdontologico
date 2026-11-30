import { Skeleton, Stack } from '@mantine/core'

interface Props {
  /** Cantidad de renglones de relleno. */
  filas?: number
  /** Alto de cada renglón. */
  alto?: number
}

/**
 * Atom: marcador de carga con la forma aproximada del contenido (en lugar de un indicador
 * giratorio), para que la pantalla no salte cuando llegan los datos.
 */
export function EstadoCargando({ filas = 3, alto = 18 }: Props) {
  return (
    <Stack gap="sm" py="xs" aria-busy="true" aria-label="Cargando">
      {Array.from({ length: filas }, (_, i) => (
        <Skeleton key={i} height={alto} width={i === filas - 1 ? '60%' : '100%'} radius="sm" />
      ))}
    </Stack>
  )
}
