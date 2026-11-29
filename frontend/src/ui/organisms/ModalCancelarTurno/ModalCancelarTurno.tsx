import { useState, type FormEvent } from 'react'
import { Button, Group, Modal, Stack, Text, Textarea } from '@mantine/core'
import type { TurnoAgendaItemDto } from '../../../domain/turnos/types'

export interface ModalCancelarTurnoProps {
  item: TurnoAgendaItemDto | null
  enviando?: boolean
  onCerrar: () => void
  onConfirmar: (turnoId: number, motivo: string) => Promise<void>
}

/**
 * Organism: confirma la cancelación de un turno exigiendo el motivo.
 */
export function ModalCancelarTurno({
  item,
  enviando = false,
  onCerrar,
  onConfirmar,
}: ModalCancelarTurnoProps) {
  const [motivo, setMotivo] = useState('')
  const [errorValidacion, setErrorValidacion] = useState<string | null>(null)

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!item) return
    const limpio = motivo.trim()
    if (!limpio) {
      setErrorValidacion('Ingresá el motivo de la cancelación.')
      return
    }
    setErrorValidacion(null)
    await onConfirmar(item.turno.id, limpio)
  }

  return (
    <Modal opened={item !== null} onClose={onCerrar} title="Cancelar turno" centered>
      {item && (
        <form onSubmit={handleSubmit}>
          <Stack>
            <Text size="sm" c="dimmed">
              Paciente:{' '}
              <Text span fw={500} c="dark">
                {item.nombrePaciente}
              </Text>
            </Text>
            <Textarea
              label="Motivo de cancelación"
              withAsterisk
              autosize
              minRows={3}
              maxLength={500}
              value={motivo}
              onChange={(e) => setMotivo(e.currentTarget.value)}
              disabled={enviando}
              placeholder="Ej.: el paciente solicitó reprogramar por teléfono"
              error={errorValidacion}
              data-autofocus
            />
            <Group justify="flex-end">
              <Button variant="default" onClick={onCerrar} disabled={enviando}>
                Volver
              </Button>
              <Button type="submit" color="red" loading={enviando}>
                Confirmar cancelación
              </Button>
            </Group>
          </Stack>
        </form>
      )}
    </Modal>
  )
}
