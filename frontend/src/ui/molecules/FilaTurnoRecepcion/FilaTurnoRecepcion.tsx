import { Badge, Button, Group, Paper, Stack, Text } from '@mantine/core'
import type { TurnoAgendaItemDto } from '../../../domain/turnos/types'

export interface FilaTurnoRecepcionProps {
  item: TurnoAgendaItemDto
  ocupado?: boolean
  onSolicitarCancelar: (item: TurnoAgendaItemDto) => void
  onMarcarAusente: (turnoId: number) => void
}

export function FilaTurnoRecepcion({
  item,
  ocupado = false,
  onSolicitarCancelar,
  onMarcarAusente,
}: FilaTurnoRecepcionProps) {
  const { turno, nombrePaciente, tieneFicha } = item
  const esEntreTurno = turno.tipo === 'EntreTurno'
  const puedeGestionar =
    turno.estado === 'Pendiente' ||
    turno.estado === 'Programado' ||
    turno.estado === 'EnAtencion'

  const horarioTexto = esEntreTurno
    ? `Entre-turno${turno.ordenEntreTurno ? ` #${turno.ordenEntreTurno}` : ''}`
    : `${turno.horaInicio ?? '--:--'}${turno.horaFin ? ` - ${turno.horaFin}` : ''}`

  return (
    <Paper withBorder p="md" radius="md">
      <Group justify="space-between" align="center" gap="md" wrap="wrap">
        <Stack gap={6} style={{ flex: 1, minWidth: 240 }}>
          <Group gap="xs" wrap="wrap">
            <Badge color={esEntreTurno ? 'yellow' : 'blue'} variant="light">
              {horarioTexto}
            </Badge>

            <Text fw={600}>{nombrePaciente}</Text>

            {!tieneFicha && (
              <Badge color="gray" variant="outline">
                Sin ficha vinculada
              </Badge>
            )}

            <Badge color="dark" variant="light">
              {turno.estado}
            </Badge>
          </Group>

          {(turno.motivo || turno.pacienteWalkInTelefono || turno.motivoCancelacion) && (
            <Group gap="md" wrap="wrap">
              {turno.motivo && (
                <Text size="xs" c="dimmed">
                  Motivo: {turno.motivo}
                </Text>
              )}
              {!tieneFicha && turno.pacienteWalkInTelefono && (
                <Text size="xs" c="dimmed">
                  Tel: {turno.pacienteWalkInTelefono}
                </Text>
              )}
              {turno.motivoCancelacion && (
                <Text size="xs" c="red">
                  Cancelado: {turno.motivoCancelacion}
                </Text>
              )}
            </Group>
          )}
        </Stack>

        {puedeGestionar && (
          <Group gap="xs" wrap="wrap">
            <Button
              size="xs"
              variant="light"
              color="yellow"
              loading={ocupado}
              onClick={() => onMarcarAusente(turno.id)}
            >
              Marcar ausente
            </Button>

            <Button
              size="xs"
              variant="light"
              color="red"
              disabled={ocupado}
              onClick={() => onSolicitarCancelar(item)}
            >
              Cancelar
            </Button>
          </Group>
        )}
      </Group>
    </Paper>
  )
}   