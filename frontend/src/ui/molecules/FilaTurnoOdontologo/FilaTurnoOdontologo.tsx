import { Button, Group, Paper, Stack, Text } from '@mantine/core';
import {
  puedeIniciarAtencion,
  type TurnoAgendaOdontologo,
} from '../../../domain/turnos/agendaOdontologo';
import { EstadoTurnoBadge } from '../../atoms/EstadoTurnoBadge/EstadoTurnoBadge';

interface FilaTurnoOdontologoProps {
  turno: TurnoAgendaOdontologo;
  cargandoAccion: boolean;
  onIniciarAtencion: (turno: TurnoAgendaOdontologo) => void;
}

export function FilaTurnoOdontologo({
  turno,
  cargandoAccion,
  onIniciarAtencion,
}: FilaTurnoOdontologoProps) {
  const habilitado = puedeIniciarAtencion(turno);

  return (
    <Paper withBorder p="md" radius="md">
      <Group justify="space-between" align="center" wrap="wrap" gap="md">
        <Stack gap={4}>
          <Group gap="xs">
            <Text fw={700} size="sm">
              {turno.horaInicio} - {turno.horaFin}
            </Text>
            <EstadoTurnoBadge estado={turno.estado} />
            {!turno.tieneFichaClinica && (
              <Text size="xs" c="orange" fw={600}>
                Sin ficha clínica
              </Text>
            )}
          </Group>

          <Text fw={600}>
            {turno.pacienteNombre ?? 'Paciente sin asignar'}
            {turno.pacienteDni ? ` · DNI ${turno.pacienteDni}` : ''}
          </Text>

          <Text size="sm" c="dimmed">
            {turno.motivo}
          </Text>
        </Stack>

        <Button
          onClick={() => onIniciarAtencion(turno)}
          disabled={!habilitado}
          loading={cargandoAccion}
        >
          Iniciar atención
        </Button>
      </Group>
    </Paper>
  );
}