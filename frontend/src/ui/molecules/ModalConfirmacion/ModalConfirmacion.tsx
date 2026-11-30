import { Button, Group, Modal, Stack, Text } from '@mantine/core'
import type { ReactNode } from 'react'

interface Props {
  abierto: boolean
  titulo: string
  mensaje: ReactNode
  /** Aclaración en gris debajo del mensaje (por ejemplo, qué se conserva). */
  detalle?: ReactNode
  etiquetaConfirmar: string
  color?: string
  cargando?: boolean
  onConfirmar: () => void
  onCerrar: () => void
}

/** Molecule: confirmación de una acción con consecuencias, en lugar del diálogo del navegador. */
export function ModalConfirmacion({
  abierto,
  titulo,
  mensaje,
  detalle,
  etiquetaConfirmar,
  color = 'red',
  cargando = false,
  onConfirmar,
  onCerrar,
}: Props) {
  return (
    <Modal opened={abierto} onClose={onCerrar} title={titulo}>
      <Stack>
        <Text size="sm">{mensaje}</Text>
        {detalle && (
          <Text size="sm" c="dimmed">
            {detalle}
          </Text>
        )}
        <Group justify="flex-end">
          <Button variant="default" onClick={onCerrar} disabled={cargando}>
            Cancelar
          </Button>
          <Button color={color} loading={cargando} onClick={onConfirmar}>
            {etiquetaConfirmar}
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}
