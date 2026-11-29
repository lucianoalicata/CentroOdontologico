import { Badge, Button, Group, Paper, Stack, Text } from '@mantine/core'
import { IconPlayerPlay, IconStethoscope } from '@tabler/icons-react'
import {
  horarioTexto,
  puedeContinuarAtencion,
  puedeIniciarAtencion,
} from '../../../domain/turnos/reglas'
import type { TurnoAgendaItemDto } from '../../../domain/turnos/types'
import { EstadoTurnoBadge } from '../../atoms/EstadoTurnoBadge/EstadoTurnoBadge'

interface FilaTurnoOdontologoProps {
  item: TurnoAgendaItemDto
  hoyIso: string
  cargandoAccion: boolean
  onIniciarAtencion: (item: TurnoAgendaItemDto) => void
  onContinuarAtencion: (item: TurnoAgendaItemDto) => void
}

/** Molecule: turno de la agenda del odontólogo con la acción de atención que corresponda. */
export function FilaTurnoOdontologo({
  item,
  hoyIso,
  cargandoAccion,
  onIniciarAtencion,
  onContinuarAtencion,
}: FilaTurnoOdontologoProps) {
  const { turno, nombrePaciente, tieneFicha } = item
  const esEntreTurno = turno.tipo === 'EntreTurno'

  return (
    <Paper withBorder p="md" radius="md">
      <Group justify="space-between" align="center" wrap="wrap" gap="md">
        <Stack gap={4} style={{ flex: 1, minWidth: 240 }}>
          <Group gap="xs">
            <Badge color={esEntreTurno ? 'yellow' : 'blue'} variant="light">
              {horarioTexto(turno)}
            </Badge>
            <EstadoTurnoBadge estado={turno.estado} />
            {!tieneFicha && (
              <Badge color="orange" variant="outline">
                Sin ficha vinculada
              </Badge>
            )}
          </Group>
          <Text fw={600}>{nombrePaciente}</Text>
          {turno.motivo && (
            <Text size="sm" c="dimmed">
              {turno.motivo}
            </Text>
          )}
        </Stack>

        {puedeContinuarAtencion(item) ? (
          <Button
            variant="light"
            color="orange"
            leftSection={<IconStethoscope size={16} />}
            onClick={() => onContinuarAtencion(item)}
          >
            Continuar atención
          </Button>
        ) : (
          puedeIniciarAtencion(item, hoyIso) && (
            <Button
              leftSection={<IconPlayerPlay size={16} />}
              loading={cargandoAccion}
              onClick={() => onIniciarAtencion(item)}
            >
              Iniciar atención
            </Button>
          )
        )}
      </Group>
    </Paper>
  )
}
