import { useState } from 'react'
import {
  Badge,
  Button,
  Group,
  Modal,
  Paper,
  SimpleGrid,
  Stack,
  Table,
  Text,
  TextInput,
  Textarea,
} from '@mantine/core'
import { IconCheck, IconPrinter, IconSend, IconX } from '@tabler/icons-react'
import {
  ETIQUETA_ESTADO_ITEM,
  ETIQUETA_ESTADO_PRESENTACION,
  ETIQUETA_MODALIDAD,
  nombrePeriodo,
} from '../../../domain/obrasSociales/reglas'
import type { ItemPresentacionDto, PresentacionDto } from '../../../domain/obrasSociales/types'
import { formatearFechaCalendario } from '../../../shared/utils/fechas'
import { formatearPrecio } from '../../../shared/utils/moneda'
import type { DatosClinicaDto } from '../../../domain/clinica/types'
import { PlanillaCirculo } from './PlanillaCirculo'

interface Props {
  presentacion: PresentacionDto
  /** Datos de la clínica para el encabezado de la planilla impresa. */
  clinica: DatosClinicaDto
  procesando: boolean
  onMarcarCargado: (itemCargoId: number, codigo: string) => Promise<boolean>
  onPresentar: () => Promise<boolean>
  onRegistrarResultado: (
    itemCargoId: number,
    aceptado: boolean,
    motivo: string | null,
  ) => Promise<boolean>
}

/**
 * Organism: detalle de una presentación según su circuito.
 * Planilla: se imprime y se marca presentada. Portal: cada prestación se marca cargada con su
 * código de autorización. Después de presentar se registra el resultado de cada prestación.
 */
export function DetallePresentacion({
  presentacion,
  clinica,
  procesando,
  onMarcarCargado,
  onPresentar,
  onRegistrarResultado,
}: Props) {
  const [codigos, setCodigos] = useState<Record<number, string>>({})
  const [rechazando, setRechazando] = useState<ItemPresentacionDto | null>(null)
  const [motivo, setMotivo] = useState('')
  const esPortal = presentacion.modalidad === 'PortalWeb'
  const abierta = presentacion.estado === 'Abierta'
  const presentada = presentacion.estado === 'Presentada'
  const estado = ETIQUETA_ESTADO_PRESENTACION[presentacion.estado]

  return (
    <Paper withBorder radius="md" p="md">
      <Stack>
        <Group justify="space-between">
          <div>
            <Group gap="xs">
              <Text fw={700} size="lg">
                {presentacion.obraSocialNombre} ·{' '}
                {nombrePeriodo(presentacion.anio, presentacion.mes)}
              </Text>
              <Badge color={estado.color} variant="light">
                {estado.etiqueta}
              </Badge>
            </Group>
            <Text size="sm" c="dimmed">
              {ETIQUETA_MODALIDAD[presentacion.modalidad]}
              {presentacion.fechaPresentacion &&
                ` · presentada el ${formatearFechaCalendario(presentacion.fechaPresentacion)}`}
            </Text>
          </div>
          <Group>
            {!esPortal && presentacion.items.length > 0 && (
              <Button
                variant="default"
                leftSection={<IconPrinter size={16} />}
                onClick={() => window.print()}
              >
                Imprimir planilla
              </Button>
            )}
            {abierta && (
              <Button
                leftSection={<IconSend size={16} />}
                loading={procesando}
                onClick={() => void onPresentar()}
              >
                {esPortal ? 'Marcar como presentada' : 'Marcar presentada en el Círculo'}
              </Button>
            )}
          </Group>
        </Group>

        <SimpleGrid cols={{ base: 2, sm: 4 }}>
          <Text size="sm">Prestaciones: {presentacion.items.length}</Text>
          <Text size="sm">Presentado: {formatearPrecio(presentacion.totalPresentado)}</Text>
          <Text size="sm" c="teal">
            Aceptado: {formatearPrecio(presentacion.totalAceptado)}
          </Text>
          <Text size="sm" c="red">
            Rechazado: {formatearPrecio(presentacion.totalRechazado)}
          </Text>
        </SimpleGrid>

        <Table.ScrollContainer minWidth={800}>
          <Table striped verticalSpacing="xs">
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Fecha</Table.Th>
                <Table.Th>Paciente</Table.Th>
                <Table.Th>Afiliado</Table.Th>
                <Table.Th>Prestación</Table.Th>
                <Table.Th ta="right">Importe</Table.Th>
                <Table.Th>Estado</Table.Th>
                <Table.Th>Acción</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {presentacion.items.map((i) => {
                const etiqueta = ETIQUETA_ESTADO_ITEM[i.estado]
                const resuelto = i.estado === 'Aceptado' || i.estado === 'Rechazado'
                return (
                  <Table.Tr key={i.itemCargoId}>
                    <Table.Td>{formatearFechaCalendario(i.fecha)}</Table.Td>
                    <Table.Td>{i.nombrePaciente}</Table.Td>
                    <Table.Td>{i.numeroAfiliado}</Table.Td>
                    <Table.Td>
                      {i.codigo} · {i.titulo}
                      {i.piezaDental ? ` (pieza ${i.piezaDental})` : ''}
                    </Table.Td>
                    <Table.Td ta="right">{formatearPrecio(i.monto)}</Table.Td>
                    <Table.Td>
                      <Badge color={etiqueta.color} variant="light">
                        {etiqueta.etiqueta}
                      </Badge>
                      {i.codigoAutorizacion && (
                        <Text size="xs" c="dimmed">
                          Aut. {i.codigoAutorizacion}
                        </Text>
                      )}
                      {i.motivoRechazo && (
                        <Text size="xs" c="red">
                          {i.motivoRechazo}
                        </Text>
                      )}
                    </Table.Td>
                    <Table.Td>
                      {abierta && esPortal && i.estado === 'Pendiente' && (
                        <Group gap="xs" wrap="nowrap">
                          <TextInput
                            size="xs"
                            placeholder="Código de autorización"
                            maxLength={50}
                            value={codigos[i.itemCargoId] ?? ''}
                            onChange={(e) => {
                              const valor = e.currentTarget.value
                              setCodigos((c) => ({ ...c, [i.itemCargoId]: valor }))
                            }}
                          />
                          <Button
                            size="xs"
                            variant="light"
                            disabled={!codigos[i.itemCargoId]?.trim()}
                            onClick={() =>
                              void onMarcarCargado(i.itemCargoId, codigos[i.itemCargoId].trim())
                            }
                          >
                            Cargado
                          </Button>
                        </Group>
                      )}
                      {presentada && !resuelto && (
                        <Group gap="xs" wrap="nowrap">
                          <Button
                            size="xs"
                            variant="light"
                            color="teal"
                            leftSection={<IconCheck size={14} />}
                            onClick={() => void onRegistrarResultado(i.itemCargoId, true, null)}
                          >
                            Aceptada
                          </Button>
                          <Button
                            size="xs"
                            variant="light"
                            color="red"
                            leftSection={<IconX size={14} />}
                            onClick={() => {
                              setMotivo('')
                              setRechazando(i)
                            }}
                          >
                            Rechazada
                          </Button>
                        </Group>
                      )}
                    </Table.Td>
                  </Table.Tr>
                )
              })}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      </Stack>

      {!esPortal && <PlanillaCirculo presentacion={presentacion} clinica={clinica} />}

      <Modal
        opened={rechazando !== null}
        onClose={() => setRechazando(null)}
        title="Prestación rechazada"
        centered
      >
        <Stack>
          <Text size="sm">
            {rechazando &&
              `${rechazando.nombrePaciente} · ${rechazando.codigo} ${rechazando.titulo}`}
          </Text>
          <Textarea
            label="Motivo del rechazo"
            withAsterisk
            autosize
            minRows={2}
            maxLength={300}
            value={motivo}
            onChange={(e) => setMotivo(e.currentTarget.value)}
          />
          <Group justify="flex-end">
            <Button variant="default" onClick={() => setRechazando(null)}>
              Cancelar
            </Button>
            <Button
              color="red"
              disabled={!motivo.trim()}
              loading={procesando}
              onClick={async () => {
                if (
                  rechazando &&
                  (await onRegistrarResultado(rechazando.itemCargoId, false, motivo.trim()))
                )
                  setRechazando(null)
              }}
            >
              Registrar rechazo
            </Button>
          </Group>
        </Stack>
      </Modal>
    </Paper>
  )
}
