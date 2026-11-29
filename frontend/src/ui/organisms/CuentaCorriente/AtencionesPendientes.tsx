import { Button, Group, Paper, Stack, Text } from '@mantine/core'
import { IconReceipt } from '@tabler/icons-react'
import type { AtencionPendienteDto } from '../../../domain/pagos/types'
import { formatearFechaCalendario } from '../../../shared/utils/fechas'
import { formatearPrecio } from '../../../shared/utils/moneda'

interface Props {
  atenciones: AtencionPendienteDto[]
  onFacturar: (a: AtencionPendienteDto) => void
}

/** Organism: atenciones con prestaciones que todavía no se facturaron. */
export function AtencionesPendientes({ atenciones, onFacturar }: Props) {
  if (atenciones.length === 0) return null

  return (
    <Paper withBorder radius="md" p="md" bg="yellow.0">
      <Stack gap="xs">
        <Text fw={600}>Atenciones sin facturar ({atenciones.length})</Text>
        {atenciones.map((a) => (
          <Group key={a.entradaId} justify="space-between" wrap="nowrap">
            <div>
              <Text size="sm" fw={500}>
                {formatearFechaCalendario(a.fecha)} · {formatearPrecio(a.total)}
              </Text>
              <Text size="xs" c="dimmed">
                {a.prestaciones
                  .map((p) => `${p.codigo} ${p.titulo}${p.cantidad > 1 ? ` x${p.cantidad}` : ''}`)
                  .join(' · ')}
              </Text>
            </div>
            <Button size="xs" leftSection={<IconReceipt size={14} />} onClick={() => onFacturar(a)}>
              Facturar
            </Button>
          </Group>
        ))}
      </Stack>
    </Paper>
  )
}
