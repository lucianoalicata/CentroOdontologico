import { Badge, Stack, Table, Text } from '@mantine/core'
import { IconCalendarOff } from '@tabler/icons-react'
import { separarTurnos, type TurnoFichaDto } from '../../../domain/pacientes/ficha'
import { ETIQUETA_ESTADO } from '../../../domain/turnos/reglas'
import { formatearFechaCalendario } from '../../../shared/utils/fechas'
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio'

interface Props {
  turnos: TurnoFichaDto[]
}

function TablaTurnos({ turnos }: Props) {
  return (
    <Table.ScrollContainer minWidth={600}>
      <Table striped verticalSpacing="xs">
        <Table.Thead>
          <Table.Tr>
            <Table.Th>Fecha</Table.Th>
            <Table.Th>Horario</Table.Th>
            <Table.Th>Profesional</Table.Th>
            <Table.Th>Estado</Table.Th>
            <Table.Th>Motivo</Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {turnos.map((t) => {
            const estado = ETIQUETA_ESTADO[t.estado]
            return (
              <Table.Tr key={t.id}>
                <Table.Td>{formatearFechaCalendario(t.fecha)}</Table.Td>
                <Table.Td>
                  {t.horaInicio ? `${t.horaInicio} a ${t.horaFin ?? ''}` : 'Entre-turno'}
                </Table.Td>
                <Table.Td>{t.odontologo}</Table.Td>
                <Table.Td>
                  <Badge color={estado.color} variant="light">
                    {estado.etiqueta}
                  </Badge>
                </Table.Td>
                <Table.Td>
                  {t.motivo ?? '—'}
                  {t.reprogramadoATurnoId && (
                    <Text size="xs" c="dimmed">
                      Reprogramado a otro turno
                    </Text>
                  )}
                  {t.turnoOriginalId && (
                    <Text size="xs" c="dimmed">
                      Viene de un turno reprogramado
                    </Text>
                  )}
                </Table.Td>
              </Table.Tr>
            )
          })}
        </Table.Tbody>
      </Table>
    </Table.ScrollContainer>
  )
}

/** Organism: turnos de la ficha del paciente, próximos y anteriores. Solo presentación. */
export function TurnosPaciente({ turnos }: Props) {
  if (turnos.length === 0) {
    return (
      <EstadoVacio
        icono={<IconCalendarOff size={24} stroke={1.6} />}
        mensaje="El paciente no tiene turnos registrados."
      />
    )
  }

  const { proximos, anteriores } = separarTurnos(turnos)
  return (
    <Stack gap="lg">
      <Stack gap="xs">
        <Text fw={600}>Próximos</Text>
        {proximos.length === 0 ? (
          <Text size="sm" c="dimmed">
            No tiene turnos próximos.
          </Text>
        ) : (
          <TablaTurnos turnos={proximos} />
        )}
      </Stack>
      <Stack gap="xs">
        <Text fw={600}>Anteriores</Text>
        {anteriores.length === 0 ? (
          <Text size="sm" c="dimmed">
            Todavía no tiene turnos anteriores.
          </Text>
        ) : (
          <TablaTurnos turnos={anteriores} />
        )}
      </Stack>
    </Stack>
  )
}
