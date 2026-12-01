import { Alert, Paper, Stack, Text, Title } from '@mantine/core'
import { EstadoCargando } from '../../atoms/EstadoCargando/EstadoCargando'
import type { TurnoAgendaItemDto } from '../../../domain/turnos/types'
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio'
import { FilaTurnoRecepcion } from '../../molecules/FilaTurnoRecepcion/FilaTurnoRecepcion'

export interface AgendaDiaRecepcionProps {
  turnosProgramados: TurnoAgendaItemDto[]
  entreTurnos: TurnoAgendaItemDto[]
  cargando: boolean
  error: string | null
  accionandoTurnoId: number | null
  onSolicitarCancelar: (item: TurnoAgendaItemDto) => void
  onMarcarAusente: (turnoId: number) => void
  onRegistrarLlegada: (turnoId: number) => void
  onSolicitarReprogramar: (item: TurnoAgendaItemDto) => void
  hoyIso: string
}

interface SeccionProps {
  titulo: string
  color: string
  vacio: string
  items: TurnoAgendaItemDto[]
  accionandoTurnoId: number | null
  onSolicitarCancelar: (item: TurnoAgendaItemDto) => void
  onMarcarAusente: (turnoId: number) => void
  onRegistrarLlegada: (turnoId: number) => void
  onSolicitarReprogramar: (item: TurnoAgendaItemDto) => void
  hoyIso: string
}

function SeccionTurnos({
  titulo,
  color,
  vacio,
  items,
  accionandoTurnoId,
  ...acciones
}: SeccionProps) {
  return (
    <Stack gap="xs">
      <Title order={5} c={color} tt="uppercase">
        {titulo} ({items.length})
      </Title>
      {items.length === 0 ? (
        <Paper withBorder radius="md" p="sm" bg="gray.0">
          <Text size="xs" c="dimmed">
            {vacio}
          </Text>
        </Paper>
      ) : (
        items.map((item) => (
          <FilaTurnoRecepcion
            key={item.turno.id}
            item={item}
            ocupado={accionandoTurnoId === item.turno.id}
            {...acciones}
          />
        ))
      )}
    </Stack>
  )
}

/**
 * Organism: agenda del día de recepción. Programados ordenados por hora y
 * entre-turnos al final, por orden de llegada.
 */
export function AgendaDiaRecepcion({
  turnosProgramados,
  entreTurnos,
  cargando,
  error,
  ...resto
}: AgendaDiaRecepcionProps) {
  if (cargando) return <EstadoCargando filas={4} alto={28} />

  if (error) {
    return (
      <Alert color="red" variant="light">
        {error}
      </Alert>
    )
  }

  if (turnosProgramados.length === 0 && entreTurnos.length === 0) {
    return (
      <Paper withBorder radius="md">
        <EstadoVacio mensaje="No hay turnos registrados para el odontólogo y la fecha seleccionados." />
      </Paper>
    )
  }

  return (
    <Stack gap="lg">
      <SeccionTurnos
        titulo="Turnos programados"
        color="blue.8"
        vacio="Sin turnos programados en esta fecha."
        items={turnosProgramados}
        {...resto}
      />
      <SeccionTurnos
        titulo="Entre-turnos"
        color="yellow.8"
        vacio="Sin entre-turnos registrados en esta fecha."
        items={entreTurnos}
        {...resto}
      />
    </Stack>
  )
}
