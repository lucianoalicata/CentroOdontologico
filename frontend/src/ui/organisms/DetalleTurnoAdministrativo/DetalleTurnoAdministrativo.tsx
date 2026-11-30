import { Alert, Badge, Divider, Drawer, Group, Stack, Table, Text } from '@mantine/core'
import { useDetalleTurno } from '../../../application/turnos/useHistorialTurnos'
import { ETIQUETA_MEDIO_PAGO } from '../../../domain/pagos/reglas'
import { ETIQUETA_ESTADO } from '../../../domain/turnos/reglas'
import { formatearDiaCalendario, formatearFecha } from '../../../shared/utils/fechas'
import { formatearPrecio } from '../../../shared/utils/moneda'
import { EstadoCargando } from '../../atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio'

interface Props {
  turnoId: number | null
  onCerrar: () => void
}

/**
 * Organism: detalle administrativo de un turno (prestaciones realizadas, cargos y pagos).
 * No muestra datos clínicos: la API no los envía.
 */
export function DetalleTurnoAdministrativo({ turnoId, onCerrar }: Props) {
  const { detalle, cargando, error } = useDetalleTurno(turnoId)
  const turno = detalle?.turno

  return (
    <Drawer
      opened={turnoId !== null}
      onClose={onCerrar}
      position="right"
      size="lg"
      title="Detalle del turno"
    >
      {cargando ? (
        <EstadoCargando filas={6} />
      ) : error ? (
        <Alert color="red" variant="light">
          {error}
        </Alert>
      ) : turno ? (
        <Stack gap="lg">
          <Stack gap={4}>
            <Group justify="space-between">
              <Text fw={600} size="lg">
                {turno.paciente}
              </Text>
              <Badge color={ETIQUETA_ESTADO[turno.estado].color}>
                {ETIQUETA_ESTADO[turno.estado].etiqueta}
              </Badge>
            </Group>
            <Text size="sm" c="dimmed">
              {formatearDiaCalendario(turno.fecha)} · {turno.horaInicio ?? 'Entre-turno'} ·{' '}
              {turno.odontologo}
            </Text>
            {turno.dni && (
              <Text size="sm" c="dimmed">
                DNI {turno.dni}
              </Text>
            )}
            {turno.motivo && <Text size="sm">Motivo: {turno.motivo}</Text>}
          </Stack>

          <Divider label="Prestaciones realizadas" labelPosition="left" />
          {detalle.prestaciones.length === 0 ? (
            <EstadoVacio compacto mensaje="No hay prestaciones registradas en este turno." />
          ) : (
            <Table withRowBorders={false} verticalSpacing={4}>
              <Table.Tbody>
                {detalle.prestaciones.map((p, i) => (
                  <Table.Tr key={i}>
                    <Table.Td ff="monospace" c="dimmed" w={70}>
                      {p.codigo}
                    </Table.Td>
                    <Table.Td>
                      {p.titulo}
                      {p.piezaDental ? ` · pieza ${p.piezaDental}` : ''}
                    </Table.Td>
                    <Table.Td ta="right">x{p.cantidad}</Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          )}

          <Divider label="Facturación y cobros" labelPosition="left" />
          {detalle.cargos.length === 0 ? (
            <EstadoVacio
              compacto
              mensaje="El turno todavía no se facturó."
              descripcion="Se factura desde la cuenta del paciente, en Atenciones pendientes."
            />
          ) : (
            <Stack gap="md">
              {detalle.cargos.map((c) => (
                <Stack key={c.cargoId} gap={6} opacity={c.anulado ? 0.6 : 1}>
                  <Group justify="space-between">
                    <Text fw={600} size="sm">
                      {c.concepto}
                    </Text>
                    <Badge color={c.anulado ? 'red' : c.saldo > 0 ? 'yellow' : 'clinica'}>
                      {c.anulado ? 'Anulado' : c.saldo > 0 ? 'Con saldo' : 'Saldado'}
                    </Badge>
                  </Group>
                  <Text size="sm" c="dimmed">
                    {c.cobertura} · Total {formatearPrecio(c.total)}
                    {c.montoObraSocial > 0
                      ? ` · obra social ${formatearPrecio(c.montoObraSocial)}`
                      : ''}
                  </Text>
                  <Text size="sm">
                    A cargo del paciente {formatearPrecio(c.montoPaciente)} · pagado{' '}
                    {formatearPrecio(c.pagado)} · saldo{' '}
                    <Text span fw={600}>
                      {formatearPrecio(c.saldo)}
                    </Text>
                  </Text>
                  {c.pagos.map((p, i) => (
                    <Text key={i} size="xs" c="dimmed">
                      {formatearFecha(p.fecha)} · {ETIQUETA_MEDIO_PAGO[p.medio]} ·{' '}
                      {formatearPrecio(p.monto)}
                    </Text>
                  ))}
                </Stack>
              ))}
            </Stack>
          )}
        </Stack>
      ) : null}
    </Drawer>
  )
}
