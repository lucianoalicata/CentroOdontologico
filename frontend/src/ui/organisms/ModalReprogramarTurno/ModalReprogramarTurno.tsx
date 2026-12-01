import { useState } from 'react'
import { Alert, Button, Group, Modal, Select, Stack, Text, TextInput } from '@mantine/core'
import { useConsulta } from '../../../application/comun/useConsulta'
import { horarioTexto } from '../../../domain/turnos/reglas'
import type { ReprogramarTurnoDto, TurnoAgendaItemDto } from '../../../domain/turnos/types'
import { turnosRepository } from '../../../infrastructure/turnos/turnosRepository'
import { fechaLocalIso, formatearFechaCalendario } from '../../../shared/utils/fechas'

interface Props {
  /** Turno a reprogramar; null cierra el modal. */
  item: TurnoAgendaItemDto | null
  enviando: boolean
  onCerrar: () => void
  onConfirmar: (turnoId: number, dto: ReprogramarTurnoDto) => Promise<boolean>
}

/**
 * Organism: reprogramar un turno a otra franja libre del mismo profesional. El turno original
 * queda cancelado como "Reprogramado" y vinculado al nuevo (lo resuelve la API).
 */
export function ModalReprogramarTurno({ item, enviando, onCerrar, onConfirmar }: Props) {
  const turno = item?.turno ?? null
  const [fecha, setFecha] = useState(turno?.fecha ?? fechaLocalIso())
  const [hora, setHora] = useState<string | null>(null)
  const franjas = useConsulta(
    () =>
      turno
        ? turnosRepository.obtenerFranjasLibres(turno.odontologoId, fecha)
        : Promise.resolve([]),
    [turno?.odontologoId, fecha],
  )
  const opciones = (franjas.datos ?? []).map((f) => ({
    value: f.horaInicio,
    label: `${f.horaInicio} - ${f.horaFin}`,
  }))

  async function confirmar() {
    if (!turno || !hora) return
    if (await onConfirmar(turno.id, { fecha, horaInicio: hora })) onCerrar()
  }

  return (
    <Modal opened={item !== null} onClose={onCerrar} title="Reprogramar turno" centered>
      {item && turno && (
        <Stack>
          <Text size="sm">
            {item.nombrePaciente} · turno del {formatearFechaCalendario(turno.fecha)}{' '}
            {horarioTexto(turno)}
          </Text>
          <TextInput
            type="date"
            label="Nueva fecha"
            min={fechaLocalIso()}
            value={fecha}
            onChange={(e) => {
              setFecha(e.currentTarget.value)
              setHora(null)
            }}
          />
          {franjas.error ? (
            <Alert color="red" variant="light">
              {franjas.error}
            </Alert>
          ) : (
            <Select
              label="Franja libre"
              placeholder={
                franjas.cargando
                  ? 'Buscando franjas...'
                  : opciones.length === 0
                    ? 'No hay franjas libres ese día'
                    : 'Elegí un horario'
              }
              data={opciones}
              value={hora}
              onChange={setHora}
              disabled={franjas.cargando || opciones.length === 0}
            />
          )}
          <Text size="xs" c="dimmed">
            El turno actual queda cancelado como "Reprogramado" y vinculado al nuevo.
          </Text>
          <Group justify="flex-end">
            <Button variant="default" onClick={onCerrar} disabled={enviando}>
              Cancelar
            </Button>
            <Button onClick={() => void confirmar()} loading={enviando} disabled={!hora}>
              Reprogramar
            </Button>
          </Group>
        </Stack>
      )}
    </Modal>
  )
}
