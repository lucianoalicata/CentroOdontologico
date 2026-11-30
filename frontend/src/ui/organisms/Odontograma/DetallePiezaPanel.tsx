import { Alert, Badge, Box, Group, Paper, Stack, Text, Timeline } from '@mantine/core'
import { IconHistory, IconPointer } from '@tabler/icons-react'
import type { ReactNode } from 'react'
import { describirUbicacion } from '../../../domain/odontograma/detallePieza'
import {
  COLOR_ETAPA,
  condicionPorId,
  type HistorialPiezaItem,
  type MarcaOdontograma,
} from '../../../domain/odontograma/types'
import { formatearFechaHora } from '../../../shared/utils/fechas'
import { EstadoCargando } from '../../atoms/EstadoCargando/EstadoCargando'

interface Props {
  pieza: number | null
  /** Registros vigentes de la pieza en el odontograma que se está mirando. */
  marcas: MarcaOdontograma[]
  historial: HistorialPiezaItem[]
  cargandoHistorial?: boolean
  errorHistorial?: string | null
  /** Aclaración sobre el historial (por ejemplo, que llega hasta la fecha elegida). */
  notaHistorial?: string
  /** Acción en el encabezado (por ejemplo, actualizar el historial). */
  accion?: ReactNode
}

function EtapaBadge({ etapa }: { etapa: MarcaOdontograma['etapa'] }) {
  return (
    <Badge size="xs" variant="light" style={{ color: COLOR_ETAPA[etapa] }}>
      {etapa}
    </Badge>
  )
}

/**
 * Organism: detalle de una pieza en modo lectura. Muestra lo vigente en cada cara con sus
 * observaciones y el historial de registros. Lo comparten el portal del paciente y la vista de
 * lectura del odontólogo; no decide qué se muestra, solo presenta lo que recibe.
 */
export function DetallePiezaPanel({
  pieza,
  marcas,
  historial,
  cargandoHistorial = false,
  errorHistorial = null,
  notaHistorial,
  accion,
}: Props) {
  if (pieza === null) {
    return (
      <Paper withBorder p="md" radius="md">
        <Group gap="xs" wrap="nowrap">
          <IconPointer size={18} color="var(--mantine-color-dimmed)" />
          <Text size="sm" c="dimmed">
            Elegí una pieza en el odontograma para ver sus observaciones y su historial.
          </Text>
        </Group>
      </Paper>
    )
  }

  return (
    <Paper withBorder p="md" radius="md">
      <Stack gap="md">
        <Group justify="space-between" wrap="nowrap">
          <Text fw={700} size="sm">
            Pieza FDI #{pieza}
          </Text>
          {accion}
        </Group>

        <Stack gap={6}>
          <Text size="xs" fw={700} c="dimmed" tt="uppercase">
            Estado registrado
          </Text>
          {marcas.length === 0 ? (
            <Text size="sm" c="dimmed">
              Sin condiciones registradas en esta pieza.
            </Text>
          ) : (
            marcas.map((marca, idx) => {
              const def = condicionPorId(marca.condicion)
              return (
                <Group key={marca.id ?? idx} gap="xs" wrap="nowrap" align="flex-start">
                  <Box
                    mt={5}
                    w={10}
                    h={10}
                    style={{ borderRadius: '50%', backgroundColor: def.color, flexShrink: 0 }}
                  />
                  <Stack gap={0}>
                    <Group gap={6}>
                      <Text size="sm" fw={600}>
                        {def.nombre}
                      </Text>
                      <EtapaBadge etapa={marca.etapa} />
                    </Group>
                    <Text size="xs" c="dimmed">
                      {describirUbicacion(marca.pieza, marca.cara)}
                    </Text>
                    {marca.observaciones && <Text size="sm">{marca.observaciones}</Text>}
                  </Stack>
                </Group>
              )
            })
          )}
        </Stack>

        <Stack gap={6}>
          <Group gap={6}>
            <IconHistory size={14} />
            <Text size="xs" fw={700} c="dimmed" tt="uppercase">
              Historial
            </Text>
          </Group>
          {notaHistorial && (
            <Text size="xs" c="dimmed">
              {notaHistorial}
            </Text>
          )}
          {cargandoHistorial ? (
            <EstadoCargando filas={3} alto={20} />
          ) : errorHistorial ? (
            <Alert color="red" variant="light">
              {errorHistorial}
            </Alert>
          ) : historial.length === 0 ? (
            <Text size="sm" c="dimmed">
              No hay registros guardados para esta pieza.
            </Text>
          ) : (
            <Timeline bulletSize={12} lineWidth={2} color="clinica">
              {historial.map((item) => (
                <Timeline.Item
                  key={item.estadoPiezaId}
                  title={
                    <Group gap={6}>
                      <Text size="sm" fw={600}>
                        {item.condicionNombre}
                      </Text>
                      <EtapaBadge etapa={item.etapa} />
                    </Group>
                  }
                >
                  <Text size="xs" c="dimmed">
                    {formatearFechaHora(item.fechaRegistro)} · Odontograma{' '}
                    {item.tipoOdontograma.toLowerCase()} · {describirUbicacion(pieza, item.cara)}
                  </Text>
                  {item.observaciones && <Text size="sm">{item.observaciones}</Text>}
                </Timeline.Item>
              ))}
            </Timeline>
          )}
        </Stack>
      </Stack>
    </Paper>
  )
}
