import { useState } from 'react'
import {
  Alert,
  Anchor,
  Badge,
  Button,
  Group,
  Paper,
  SimpleGrid,
  Stack,
  Switch,
  Table,
  Tabs,
  Text,
  TextInput,
} from '@mantine/core'
import { IconCash, IconReceipt, IconUsers } from '@tabler/icons-react'
import { Link } from 'react-router-dom'
import { useCajaDia, useSaldosPacientes } from '../../application/caja/useCaja'
import { totalesSaldos } from '../../domain/caja/types'
import { ETIQUETA_MEDIO_PAGO } from '../../domain/pagos/reglas'
import { rutaFichaPaciente, rutaImprimirComprobante } from '../../routes/rutas'
import { fechaLocalIso, formatearFechaCalendario, formatearHora } from '../../shared/utils/fechas'
import { formatearPrecio } from '../../shared/utils/moneda'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { IndicadorPanel } from '../../ui/molecules/IndicadorPanel/IndicadorPanel'

function CajaDelDia() {
  const [fecha, setFecha] = useState(fechaLocalIso())
  const { caja, cargando, error } = useCajaDia(fecha)

  return (
    <Stack>
      <Group justify="space-between" align="flex-end">
        <TextInput
          type="date"
          label="Día"
          max={fechaLocalIso()}
          value={fecha}
          onChange={(e) => setFecha(e.currentTarget.value || fechaLocalIso())}
          w={200}
        />
      </Group>

      {cargando && !caja ? (
        <EstadoCargando filas={5} alto={28} />
      ) : error ? (
        <Alert color="red" variant="light">
          {error}
        </Alert>
      ) : caja ? (
        <>
          <SimpleGrid cols={{ base: 1, sm: 2, lg: 5 }}>
            <IndicadorPanel
              etiqueta="Total del día"
              valor={formatearPrecio(caja.total)}
              detalle={`${caja.cantidad} ${caja.cantidad === 1 ? 'pago' : 'pagos'}`}
              icono={<IconCash size={20} />}
              color="teal"
            />
            {caja.porMedio.map((m) => (
              <IndicadorPanel
                key={m.medio}
                etiqueta={ETIQUETA_MEDIO_PAGO[m.medio]}
                valor={formatearPrecio(m.total)}
                detalle={`${m.cantidad} ${m.cantidad === 1 ? 'pago' : 'pagos'}`}
                icono={<IconReceipt size={20} />}
              />
            ))}
          </SimpleGrid>

          <Paper withBorder p="md">
            {caja.movimientos.length === 0 ? (
              <EstadoVacio
                mensaje={`No se registraron pagos el ${formatearFechaCalendario(caja.fecha)}.`}
              />
            ) : (
              <Table.ScrollContainer minWidth={760}>
                <Table striped verticalSpacing="xs">
                  <Table.Thead>
                    <Table.Tr>
                      <Table.Th>Hora</Table.Th>
                      <Table.Th>Paciente</Table.Th>
                      <Table.Th>Concepto</Table.Th>
                      <Table.Th>Medio</Table.Th>
                      <Table.Th ta="right">Importe</Table.Th>
                      <Table.Th>Registró</Table.Th>
                      <Table.Th />
                    </Table.Tr>
                  </Table.Thead>
                  <Table.Tbody>
                    {caja.movimientos.map((m) => (
                      <Table.Tr key={m.pagoId}>
                        <Table.Td>{formatearHora(m.fechaUtc)}</Table.Td>
                        <Table.Td>
                          <Anchor
                            component={Link}
                            to={rutaFichaPaciente(m.pacienteId, 'cuenta')}
                            size="sm"
                          >
                            {m.paciente}
                          </Anchor>
                        </Table.Td>
                        <Table.Td>
                          {m.concepto}
                          {m.numeroCuota ? ` (cuota ${m.numeroCuota})` : ''}
                        </Table.Td>
                        <Table.Td>{ETIQUETA_MEDIO_PAGO[m.medio]}</Table.Td>
                        <Table.Td ta="right">{formatearPrecio(m.monto)}</Table.Td>
                        <Table.Td>{m.registradoPor}</Table.Td>
                        <Table.Td>
                          <Button
                            component="a"
                            href={rutaImprimirComprobante(m.pacienteId, m.pagoId)}
                            target="_blank"
                            rel="noopener"
                            size="compact-xs"
                            variant="subtle"
                          >
                            Comprobante
                          </Button>
                        </Table.Td>
                      </Table.Tr>
                    ))}
                  </Table.Tbody>
                </Table>
              </Table.ScrollContainer>
            )}
          </Paper>
        </>
      ) : null}
    </Stack>
  )
}

function SaldosPendientes() {
  const [soloVencidas, setSoloVencidas] = useState(false)
  const { saldos, cargando, error } = useSaldosPacientes(soloVencidas)
  const totales = totalesSaldos(saldos)

  return (
    <Stack>
      <Group justify="space-between">
        <Switch
          label="Solo con cuotas vencidas"
          checked={soloVencidas}
          onChange={(e) => setSoloVencidas(e.currentTarget.checked)}
        />
        {saldos.length > 0 && (
          <Text size="sm">
            {saldos.length} pacientes · saldo {formatearPrecio(totales.saldo)} · vencido{' '}
            {formatearPrecio(totales.vencido)}
          </Text>
        )}
      </Group>

      <Paper withBorder p="md">
        {cargando && saldos.length === 0 ? (
          <EstadoCargando filas={5} alto={28} />
        ) : error ? (
          <Alert color="red" variant="light">
            {error}
          </Alert>
        ) : saldos.length === 0 ? (
          <EstadoVacio
            mensaje={
              soloVencidas
                ? 'No hay pacientes con cuotas vencidas.'
                : 'No hay pacientes con saldo pendiente.'
            }
          />
        ) : (
          <Table.ScrollContainer minWidth={760}>
            <Table striped verticalSpacing="xs">
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>Paciente</Table.Th>
                  <Table.Th>Teléfono</Table.Th>
                  <Table.Th ta="right">Saldo</Table.Th>
                  <Table.Th ta="right">Vencido</Table.Th>
                  <Table.Th>Cuotas vencidas</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {saldos.map((s) => (
                  <Table.Tr key={s.pacienteId}>
                    <Table.Td>
                      <Anchor
                        component={Link}
                        to={rutaFichaPaciente(s.pacienteId, 'cuenta')}
                        size="sm"
                      >
                        {s.paciente}
                      </Anchor>
                      <Text size="xs" c="dimmed">
                        DNI {s.dni}
                      </Text>
                    </Table.Td>
                    <Table.Td>{s.telefono}</Table.Td>
                    <Table.Td ta="right">{formatearPrecio(s.saldo)}</Table.Td>
                    <Table.Td ta="right">
                      {s.montoVencido > 0 ? formatearPrecio(s.montoVencido) : '—'}
                    </Table.Td>
                    <Table.Td>
                      {s.cuotasVencidas > 0 ? (
                        <Badge color="red" variant="light">
                          {s.cuotasVencidas} desde el{' '}
                          {formatearFechaCalendario(s.vencimientoMasAntiguo)}
                        </Badge>
                      ) : (
                        <Text size="sm" c="dimmed">
                          Al día
                        </Text>
                      )}
                    </Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          </Table.ScrollContainer>
        )}
      </Paper>
    </Stack>
  )
}

/** Page: caja del día y pacientes con saldo pendiente o cuotas vencidas (secretaría y administración). */
export function CajaPage() {
  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Caja y saldos"
        descripcion="Pagos registrados por día y pacientes con deuda para gestionar el cobro."
      />
      <Tabs defaultValue="caja" keepMounted={false}>
        <Tabs.List>
          <Tabs.Tab value="caja" leftSection={<IconCash size={16} />}>
            Caja del día
          </Tabs.Tab>
          <Tabs.Tab value="saldos" leftSection={<IconUsers size={16} />}>
            Saldos pendientes
          </Tabs.Tab>
        </Tabs.List>
        <Tabs.Panel value="caja" pt="lg">
          <CajaDelDia />
        </Tabs.Panel>
        <Tabs.Panel value="saldos" pt="lg">
          <SaldosPendientes />
        </Tabs.Panel>
      </Tabs>
    </Stack>
  )
}
