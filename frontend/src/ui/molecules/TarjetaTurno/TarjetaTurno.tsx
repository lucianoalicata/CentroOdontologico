import { Badge, Box, Group, Paper, Stack, Text } from '@mantine/core'
import type { ReactNode } from 'react'
import { ESTADO_TURNO_PACIENTE, horarioTurno } from '../../../domain/portal/reglas'
import type { TurnoPacienteDto } from '../../../domain/portal/types'
import { formatearDiaCalendario } from '../../../shared/utils/fechas'

const MES_CORTO = [
  'ene',
  'feb',
  'mar',
  'abr',
  'may',
  'jun',
  'jul',
  'ago',
  'sep',
  'oct',
  'nov',
  'dic',
]

interface Props {
  turno: TurnoPacienteDto
  /** Acciones a la derecha (por ejemplo, cancelar). */
  acciones?: ReactNode
  /** Texto de ayuda debajo (por ejemplo, por qué no se puede cancelar). */
  nota?: ReactNode
}

/** Molecule: turno del paciente con el día destacado, el profesional, el horario y su estado. */
export function TarjetaTurno({ turno, acciones, nota }: Props) {
  const [, mes, dia] = turno.fecha.split('-').map(Number)
  const estado = ESTADO_TURNO_PACIENTE[turno.estado]

  return (
    <Paper withBorder p="md" shadow="xs">
      <Group justify="space-between" wrap="nowrap" align="center">
        <Group wrap="nowrap" gap="md">
          <Box
            w={56}
            py={6}
            ta="center"
            style={{
              borderRadius: 'var(--mantine-radius-md)',
              background: 'var(--mantine-color-clinica-0)',
              flexShrink: 0,
            }}
          >
            <Text fw={700} size="xl" lh={1.1} c="clinica.8">
              {dia}
            </Text>
            <Text size="xs" tt="uppercase" c="clinica.7" fw={600}>
              {MES_CORTO[mes - 1]}
            </Text>
          </Box>
          <Stack gap={2}>
            <Group gap="xs">
              <Text fw={600}>{formatearDiaCalendario(turno.fecha)}</Text>
              <Badge color={estado.color} size="sm">
                {estado.etiqueta}
              </Badge>
            </Group>
            <Text size="sm" c="gray.7">
              {horarioTurno(turno)} · {turno.odontologo}
              {turno.especialidad ? ` · ${turno.especialidad}` : ''}
            </Text>
            {turno.motivo && (
              <Text size="xs" c="dimmed">
                Motivo: {turno.motivo}
              </Text>
            )}
            {nota}
          </Stack>
        </Group>
        {acciones}
      </Group>
    </Paper>
  )
}
