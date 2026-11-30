import { Alert, Group, Paper, Stack, Text, TextInput } from '@mantine/core'
import { EstadoCargando } from '../../atoms/EstadoCargando/EstadoCargando'
import type { TurnoAgendaItemDto } from '../../../domain/turnos/types'
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio'
import { FilaTurnoOdontologo } from '../../molecules/FilaTurnoOdontologo/FilaTurnoOdontologo'

interface AgendaDiaOdontologoProps {
  fechaIso: string
  hoyIso: string
  onCambiarFecha: (fecha: string) => void
  turnos: TurnoAgendaItemDto[]
  cargando: boolean
  procesandoTurnoId: number | null
  error: string | null
  onIniciarAtencion: (item: TurnoAgendaItemDto) => void
  onContinuarAtencion: (item: TurnoAgendaItemDto) => void
}

/** Organism: agenda de un día del odontólogo (programados por hora y entre-turnos al final). */
export function AgendaDiaOdontologo({
  fechaIso,
  hoyIso,
  onCambiarFecha,
  turnos,
  cargando,
  procesandoTurnoId,
  error,
  onIniciarAtencion,
  onContinuarAtencion,
}: AgendaDiaOdontologoProps) {
  return (
    <Stack gap="md">
      <Group justify="space-between" align="flex-end" wrap="wrap">
        <TextInput
          type="date"
          label="Fecha"
          value={fechaIso}
          onChange={(e) => onCambiarFecha(e.currentTarget.value || hoyIso)}
        />
        <Text size="sm" c="dimmed">
          {turnos.length} {turnos.length === 1 ? 'turno' : 'turnos'} en el día
        </Text>
      </Group>

      {error && (
        <Alert color="red" variant="light">
          {error}
        </Alert>
      )}

      {cargando ? (
        <EstadoCargando filas={4} alto={28} />
      ) : turnos.length === 0 ? (
        <Paper withBorder radius="md">
          <EstadoVacio mensaje="No hay turnos para la fecha seleccionada." />
        </Paper>
      ) : (
        <Stack gap="sm">
          {turnos.map((item) => (
            <FilaTurnoOdontologo
              key={item.turno.id}
              item={item}
              hoyIso={hoyIso}
              cargandoAccion={procesandoTurnoId === item.turno.id}
              onIniciarAtencion={onIniciarAtencion}
              onContinuarAtencion={onContinuarAtencion}
            />
          ))}
        </Stack>
      )}
    </Stack>
  )
}
