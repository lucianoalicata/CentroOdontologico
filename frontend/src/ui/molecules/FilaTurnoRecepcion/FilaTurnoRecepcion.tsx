import { Badge, Button, Group, Paper, Stack, Text } from '@mantine/core'
import {
  horarioTexto,
  puedeGestionarEnRecepcion,
  puedeRegistrarLlegada,
  puedeReprogramar,
} from '../../../domain/turnos/reglas'
import type { TurnoAgendaItemDto } from '../../../domain/turnos/types'
import { EstadoTurnoBadge } from '../../atoms/EstadoTurnoBadge/EstadoTurnoBadge'

export interface FilaTurnoRecepcionProps {
  item: TurnoAgendaItemDto
  ocupado?: boolean
  onSolicitarCancelar: (item: TurnoAgendaItemDto) => void
  onMarcarAusente: (turnoId: number) => void
  onRegistrarLlegada: (turnoId: number) => void
  onSolicitarReprogramar: (item: TurnoAgendaItemDto) => void
  /** Día de hoy (YYYY-MM-DD): la llegada solo se registra en turnos del día. */
  hoyIso: string
}

export function FilaTurnoRecepcion({
  item,
  ocupado = false,
  onSolicitarCancelar,
  onMarcarAusente,
  onRegistrarLlegada,
  onSolicitarReprogramar,
  hoyIso,
}: FilaTurnoRecepcionProps) {
  const { turno, nombrePaciente, tieneFicha } = item
  const esEntreTurno = turno.tipo === 'EntreTurno'
  const puedeGestionar = puedeGestionarEnRecepcion(turno.estado)

  return (
    <Paper withBorder p="md" radius="md">
      <Group justify="space-between" align="center" gap="md" wrap="wrap">
        <Stack gap={6} style={{ flex: 1, minWidth: 240 }}>
          <Group gap="xs" wrap="wrap">
            <Badge color={esEntreTurno ? 'yellow' : 'blue'} variant="light">
              {horarioTexto(turno)}
            </Badge>

            <Text fw={600}>{nombrePaciente}</Text>

            {!tieneFicha && (
              <Badge color="gray" variant="outline">
                Sin ficha vinculada
              </Badge>
            )}

            <EstadoTurnoBadge estado={turno.estado} />

            {turno.horaLlegada && turno.estado === 'Pendiente' && (
              <Badge color="teal" variant="filled">
                En sala desde las {turno.horaLlegada}
              </Badge>
            )}
            {turno.turnoOriginalId && (
              <Badge color="grape" variant="light">
                Reprogramado
              </Badge>
            )}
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
            {puedeRegistrarLlegada(turno, hoyIso) && (
              <Button
                size="xs"
                color="teal"
                loading={ocupado}
                onClick={() => onRegistrarLlegada(turno.id)}
              >
                Llegó
              </Button>
            )}
            {puedeReprogramar(turno) && (
              <Button
                size="xs"
                variant="light"
                disabled={ocupado}
                onClick={() => onSolicitarReprogramar(item)}
              >
                Reprogramar
              </Button>
            )}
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
