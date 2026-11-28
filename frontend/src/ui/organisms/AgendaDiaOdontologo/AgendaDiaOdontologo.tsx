import { Alert, Group, Stack, Text, TextInput } from '@mantine/core';
import type { TurnoAgendaOdontologo } from '../../../domain/turnos/agendaOdontologo';
import { Spinner } from '../../atoms/Spinner/Spinner';
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio';
import { FilaTurnoOdontologo } from '../../molecules/FilaTurnoOdontologo/FilaTurnoOdontologo';

interface AgendaDiaOdontologoProps {
  fechaIso: string;
  onCambiarFecha: (fecha: string) => void;
  turnos: TurnoAgendaOdontologo[];
  cargando: boolean;
  procesandoTurnoId: string | null;
  error: string | null;
  onIniciarAtencion: (turno: TurnoAgendaOdontologo) => void;
}

export function AgendaDiaOdontologo({
  fechaIso,
  onCambiarFecha,
  turnos,
  cargando,
  procesandoTurnoId,
  error,
  onIniciarAtencion,
}: AgendaDiaOdontologoProps) {
  return (
    <Stack gap="md">
      <Group justify="space-between" align="flex-end" wrap="wrap">
        <TextInput
          type="date"
          label="Fecha de agenda"
          value={fechaIso}
          onChange={(e) => onCambiarFecha(e.currentTarget.value)}
        />
        <Text size="sm" c="dimmed">
          {turnos.length} {turnos.length === 1 ? 'turno' : 'turnos'} en el día
        </Text>
      </Group>

      {error && (
        <Alert color="red" title="Error en la agenda">
          {error}
        </Alert>
      )}

      {cargando ? (
        <Spinner />
      ) : turnos.length === 0 ? (
        <EstadoVacio mensaje="No hay turnos programados para la fecha seleccionada." />
      ) : (
        <Stack gap="sm">
          {turnos.map((turno) => (
            <FilaTurnoOdontologo
              key={turno.id}
              turno={turno}
              cargandoAccion={procesandoTurnoId === turno.id}
              onIniciarAtencion={onIniciarAtencion}
            />
          ))}
        </Stack>
      )}
    </Stack>
  );
}