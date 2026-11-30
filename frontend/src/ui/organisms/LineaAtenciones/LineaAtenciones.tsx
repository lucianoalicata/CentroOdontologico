import { Badge, Group, List, Stack, Text, Timeline } from '@mantine/core'
import { IconPencil, IconStethoscope } from '@tabler/icons-react'
import type { ReactNode } from 'react'
import type { EntradaHistoriaClinicaDto } from '../../../domain/historiaClinica/types'
import { formatearFecha, formatearHora } from '../../../shared/utils/fechas'

interface Props {
  atenciones: EntradaHistoriaClinicaDto[]
  /** Acción por atención (por ejemplo, ver el odontograma de esa fecha). */
  accion?: (atencion: EntradaHistoriaClinicaDto) => ReactNode
  /** Contenido adicional por atención (por ejemplo, los cambios del odontograma). */
  detalle?: (atencion: EntradaHistoriaClinicaDto) => ReactNode
  /** Oculta las observaciones (vista resumida). */
  sinComentario?: boolean
}

/**
 * Organism: atenciones en una línea de tiempo, de la más reciente a la más antigua. Las entradas
 * son inmutables: una corrección aparece como una atención nueva que señala a la que corrige.
 */
export function LineaAtenciones({ atenciones, accion, detalle, sinComentario = false }: Props) {
  const porId = new Map(atenciones.map((a) => [a.id, a]))

  return (
    <Timeline bulletSize={26} lineWidth={2} color="clinica">
      {atenciones.map((a) => {
        const corregida = porId.get(a.corrigeEntradaId ?? -1)
        return (
          <Timeline.Item
            key={a.id}
            bullet={a.corrigeEntradaId ? <IconPencil size={13} /> : <IconStethoscope size={13} />}
            title={
              <Group gap="xs" justify="space-between" wrap="nowrap">
                <Group gap="xs">
                  <Text fw={600} size="sm">
                    {formatearFecha(a.fechaCreacion)} · {formatearHora(a.fechaCreacion)}
                  </Text>
                  {a.corrigeEntradaId && (
                    <Badge color="orange" size="sm">
                      Corrige la atención del{' '}
                      {corregida
                        ? formatearFecha(corregida.fechaCreacion)
                        : `#${a.corrigeEntradaId}`}
                    </Badge>
                  )}
                  {a.corregidaPorEntradaId && (
                    <Badge color="gray" size="sm">
                      Corregida
                    </Badge>
                  )}
                </Group>
                {accion?.(a)}
              </Group>
            }
          >
            <Stack gap={4} mt={4} opacity={a.corregidaPorEntradaId ? 0.65 : 1}>
              <Text size="xs" c="dimmed">
                {a.odontologo ?? `Profesional #${a.odontologoId}`}
              </Text>
              {!sinComentario && a.comentario && (
                <Text size="sm" style={{ whiteSpace: 'pre-line' }}>
                  {a.comentario}
                </Text>
              )}
              {a.prestaciones.length > 0 && (
                <List size="sm" spacing={2}>
                  {a.prestaciones.map((p) => (
                    <List.Item key={p.id}>
                      {p.titulo}
                      {p.piezaDental ? ` · pieza ${p.piezaDental}` : ''}
                      {p.cantidad > 1 ? ` · x${p.cantidad}` : ''}
                    </List.Item>
                  ))}
                </List>
              )}
              {detalle?.(a)}
            </Stack>
          </Timeline.Item>
        )
      })}
    </Timeline>
  )
}
