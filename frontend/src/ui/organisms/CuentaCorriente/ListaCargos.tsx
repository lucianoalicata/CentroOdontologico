import { Accordion, Badge, Button, Group, Stack, Table, Text } from '@mantine/core'
import { IconCash, IconCalendarDollar, IconBan, IconReceipt } from '@tabler/icons-react'
import {
  ETIQUETA_MEDIO_PAGO,
  ETIQUETA_ORIGEN,
  accionesCargo,
  estadoCargo,
} from '../../../domain/pagos/reglas'
import type { CargoDto } from '../../../domain/pagos/types'
import { formatearFechaCalendario, formatearFechaHora } from '../../../shared/utils/fechas'
import { formatearPrecio } from '../../../shared/utils/moneda'
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio'

interface Props {
  cargos: CargoDto[]
  puedeCobrar: boolean
  onPagar: (c: CargoDto) => void
  onFinanciar: (c: CargoDto) => void
  onAnular: (c: CargoDto) => void
  /** Dirección del comprobante imprimible de un pago (si se puede emitir). */
  urlComprobante?: (pagoId: number) => string
}

const COLOR_ESTADO = { Anulado: 'gray', Saldado: 'teal', ConDeuda: 'red' } as const
const ETIQUETA_ESTADO = { Anulado: 'Anulado', Saldado: 'Saldado', ConDeuda: 'Con deuda' } as const

/** Organism: cargos del paciente con sus prestaciones, cuotas y pagos. */
export function ListaCargos({
  cargos,
  puedeCobrar,
  onPagar,
  onFinanciar,
  onAnular,
  urlComprobante,
}: Props) {
  if (cargos.length === 0) return <EstadoVacio mensaje="El paciente no tiene cargos." />

  return (
    <Accordion variant="separated" radius="md">
      {cargos.map((c) => {
        const estado = estadoCargo(c)
        const acciones = accionesCargo(c)
        return (
          <Accordion.Item key={c.id} value={String(c.id)} opacity={c.anulado ? 0.6 : 1}>
            <Accordion.Control>
              <Group justify="space-between" wrap="nowrap" pr="sm">
                <div>
                  <Text fw={600}>
                    {c.concepto} · {formatearFechaCalendario(c.fecha)}
                  </Text>
                  <Text size="xs" c="dimmed">
                    {ETIQUETA_ORIGEN[c.origen]}
                    {c.obraSocialNombre
                      ? ` · ${c.obraSocialNombre} ${c.porcentajeCobertura} %`
                      : ' · Particular'}
                  </Text>
                </div>
                <Group gap="xs" wrap="nowrap">
                  <Text fw={600}>{formatearPrecio(c.saldo)}</Text>
                  <Badge color={COLOR_ESTADO[estado]} variant="light">
                    {ETIQUETA_ESTADO[estado]}
                  </Badge>
                </Group>
              </Group>
            </Accordion.Control>
            <Accordion.Panel>
              <Stack gap="md">
                <Table withTableBorder>
                  <Table.Thead>
                    <Table.Tr>
                      <Table.Th>Prestación</Table.Th>
                      <Table.Th>Pieza</Table.Th>
                      <Table.Th ta="right">Cant.</Table.Th>
                      <Table.Th ta="right">Subtotal</Table.Th>
                    </Table.Tr>
                  </Table.Thead>
                  <Table.Tbody>
                    {c.items.map((i, idx) => (
                      <Table.Tr key={idx}>
                        <Table.Td>
                          {i.codigo} · {i.titulo}
                        </Table.Td>
                        <Table.Td>{i.piezaDental ?? '—'}</Table.Td>
                        <Table.Td ta="right">{i.cantidad}</Table.Td>
                        <Table.Td ta="right">
                          {formatearPrecio(i.precioUnitario * i.cantidad)}
                        </Table.Td>
                      </Table.Tr>
                    ))}
                  </Table.Tbody>
                </Table>

                <Text size="sm">
                  Total {formatearPrecio(c.total)}
                  {c.montoObraSocial > 0 &&
                    ` · Obra social ${formatearPrecio(c.montoObraSocial)}`}{' '}
                  · Paciente {formatearPrecio(c.montoPaciente)} · Pagado {formatearPrecio(c.pagado)}
                </Text>

                {c.anulado && (
                  <Text size="sm" c="dimmed">
                    Anulado: {c.motivoAnulacion}
                  </Text>
                )}

                {c.cuotas.length > 0 && (
                  <Table withTableBorder>
                    <Table.Thead>
                      <Table.Tr>
                        <Table.Th>Cuota</Table.Th>
                        <Table.Th>Vencimiento</Table.Th>
                        <Table.Th ta="right">Importe</Table.Th>
                        <Table.Th ta="right">Saldo</Table.Th>
                        <Table.Th>Estado</Table.Th>
                      </Table.Tr>
                    </Table.Thead>
                    <Table.Tbody>
                      {c.cuotas.map((q) => (
                        <Table.Tr key={q.numero}>
                          <Table.Td>{q.numero}</Table.Td>
                          <Table.Td>{formatearFechaCalendario(q.vencimiento)}</Table.Td>
                          <Table.Td ta="right">{formatearPrecio(q.monto)}</Table.Td>
                          <Table.Td ta="right">{formatearPrecio(q.saldo)}</Table.Td>
                          <Table.Td>
                            <Badge
                              variant="light"
                              color={q.saldo === 0 ? 'teal' : q.vencida ? 'red' : 'gray'}
                            >
                              {q.saldo === 0 ? 'Paga' : q.vencida ? 'Vencida' : 'Pendiente'}
                            </Badge>
                          </Table.Td>
                        </Table.Tr>
                      ))}
                    </Table.Tbody>
                  </Table>
                )}

                {c.pagos.length > 0 && (
                  <Stack gap={2}>
                    <Text size="sm" fw={600}>
                      Pagos
                    </Text>
                    {c.pagos.map((p) => (
                      <Group key={p.id} gap="xs" wrap="nowrap">
                        <Text size="sm">
                          {formatearFechaHora(p.fecha)} · {ETIQUETA_MEDIO_PAGO[p.medio]} ·{' '}
                          {formatearPrecio(p.monto)}
                          {p.numeroCuota ? ` (desde la cuota ${p.numeroCuota})` : ''}
                        </Text>
                        {urlComprobante && (
                          <Button
                            component="a"
                            href={urlComprobante(p.id)}
                            target="_blank"
                            rel="noopener"
                            size="compact-xs"
                            variant="subtle"
                            leftSection={<IconReceipt size={12} />}
                          >
                            Comprobante
                          </Button>
                        )}
                      </Group>
                    ))}
                  </Stack>
                )}

                {puedeCobrar &&
                  (acciones.puedePagar || acciones.puedeFinanciar || acciones.puedeAnular) && (
                    <Group>
                      {acciones.puedePagar && (
                        <Button
                          size="xs"
                          leftSection={<IconCash size={14} />}
                          onClick={() => onPagar(c)}
                        >
                          Registrar pago
                        </Button>
                      )}
                      {acciones.puedeFinanciar && (
                        <Button
                          size="xs"
                          variant="light"
                          leftSection={<IconCalendarDollar size={14} />}
                          onClick={() => onFinanciar(c)}
                        >
                          Financiar en cuotas
                        </Button>
                      )}
                      {acciones.puedeAnular && (
                        <Button
                          size="xs"
                          variant="subtle"
                          color="red"
                          leftSection={<IconBan size={14} />}
                          onClick={() => onAnular(c)}
                        >
                          Anular
                        </Button>
                      )}
                    </Group>
                  )}
              </Stack>
            </Accordion.Panel>
          </Accordion.Item>
        )
      })}
    </Accordion>
  )
}
