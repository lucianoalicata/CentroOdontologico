import { useLocation, useNavigate, useParams } from 'react-router-dom';
import { Alert, Button, Container, Group, Paper, Stack, Text, Title } from '@mantine/core';
import type { TurnoAgendaOdontologo } from '../../domain/turnos/agendaOdontologo';
import { EstadoTurnoBadge } from '../../ui/atoms/EstadoTurnoBadge/EstadoTurnoBadge';

interface LocationStateAtencion {
  turno?: TurnoAgendaOdontologo;
}

export function AtencionProvisoriaPage() {
  const { turnoId } = useParams<{ turnoId: string }>();
  const navigate = useNavigate();
  const location = useLocation();
  const state = (location.state as LocationStateAtencion | null) ?? null;
  const turno = state?.turno;

  return (
    <Container size="md" py="md">
      <Stack gap="lg">
        <Group justify="space-between" align="center">
          <Title order={2}>Atención provisoria</Title>
          <Button variant="default" onClick={() => navigate(-1)}>
            Volver a la agenda
          </Button>
        </Group>

        <Alert color="blue" variant="light" title="Modo de atención provisorio">
          Pantalla provisoria de consulta iniciada para el turno seleccionado.
          Aquí se integrará el detalle clínico, evolución y odontograma.
        </Alert>

        <Paper withBorder p="md" radius="md">
          <Stack gap="xs">
            <Group justify="space-between">
              <Text fw={700}>
                Paciente: {turno?.pacienteNombre ?? 'Paciente en atención'}
              </Text>
              <EstadoTurnoBadge estado={turno?.estado ?? 'EnAtencion'} />
            </Group>
            <Text size="sm" c="dimmed">
              ID de turno: {turno?.id ?? turnoId}
            </Text>
            <Text size="sm" c="dimmed">
              DNI: {turno?.pacienteDni ?? 'Sin dato'} · Ficha clínica:{' '}
              {turno?.fichaClinicaId ?? 'Vinculada'}
            </Text>
            <Text size="sm">
              Horario: {turno?.horaInicio ?? '--:--'} - {turno?.horaFin ?? '--:--'}
            </Text>
            <Text size="sm">Motivo: {turno?.motivo ?? 'Consulta odontológica'}</Text>
          </Stack>
        </Paper>
      </Stack>
    </Container>
  );
}