import {
  Accordion,
  Alert,
  Badge,
  Button,
  Group,
  Paper,
  SimpleGrid,
  Stack,
  Table,
  Text,
  Title,
  Tooltip,
} from '@mantine/core'
import { IconCreditCard, IconReceipt, IconShieldCheck } from '@tabler/icons-react'
import { useCuentaPaciente } from '../../application/portal/usePortalPaciente'
import { ETIQUETA_VERIFICACION } from '../../domain/obrasSociales/reglas'
import type { CargoDto } from '../../domain/pagos/types'
import { resumirCuenta } from '../../domain/portal/reglas'
import { formatearFechaCalendario } from '../../shared/utils/fechas'
import { formatearPrecio } from '../../shared/utils/moneda'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { TarjetaSeccion } from '../../ui/molecules/TarjetaSeccion/TarjetaSeccion'

function Indicador({
  etiqueta,
  valor,
  destacado = false,
}: {
  etiqueta: string
  valor: string
  destacado?: boolean
}) {
  return (
    <Paper withBorder p="md" shadow="xs">
      <Text size="xs" c="dimmed" tt="uppercase" fw={600}>
        {etiqueta}
      </Text>
      <Text fw={700} size="xl" mt={4} c={destacado ? 'clinica.8' : 'gray.9'}>
        {valor}
      </Text>
    </Paper>
  )
}

/** Page: estado de cuenta (saldado y pendiente) y cobertura del paciente. */
export function CuentaCoberturaPage() {
  const { cuenta, cobertura, pagarEnLinea, iniciandoPago } = useCuentaPaciente()
  const datos = cuenta.datos
  const resumen = datos ? resumirCuenta(datos.cuenta) : null

  function detalleCargo(cargo: CargoDto) {
    return (
      <Stack gap="xs">
        <Table withRowBorders={false} verticalSpacing={4}>
          <Table.Tbody>
            {cargo.items.map((item, i) => (
              <Table.Tr key={i}>
                <Table.Td>
                  {item.titulo}
                  {item.piezaDental ? ` · pieza ${item.piezaDental}` : ''}
                  {item.cantidad > 1 ? ` · x${item.cantidad}` : ''}
                </Table.Td>
                <Table.Td ta="right">
                  {formatearPrecio(item.precioUnitario * item.cantidad)}
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
        {cargo.obraSocialNombre && (
          <Text size="sm" c="dimmed">
            {cargo.obraSocialNombre} cubre {cargo.porcentajeCobertura}%:{' '}
            {formatearPrecio(cargo.montoObraSocial)}. A tu cargo:{' '}
            {formatearPrecio(cargo.montoPaciente)}.
          </Text>
        )}
        {cargo.cuotas.length > 0 && (
          <Group gap="xs">
            {cargo.cuotas.map((q) => (
              <Badge
                key={q.numero}
                color={q.saldo <= 0 ? 'clinica' : q.vencida ? 'red' : 'gray'}
                variant="light"
              >
                Cuota {q.numero}: {formatearPrecio(q.monto)} ·{' '}
                {formatearFechaCalendario(q.vencimiento)}
                {q.saldo <= 0 ? ' · paga' : q.vencida ? ' · vencida' : ''}
              </Badge>
            ))}
          </Group>
        )}
        {cargo.pagos.length > 0 && (
          <Text size="xs" c="dimmed">
            Pagos: {cargo.pagos.map((p) => formatearPrecio(p.monto)).join(' · ')}
          </Text>
        )}
      </Stack>
    )
  }

  function listaCargos(cargos: CargoDto[], conPago: boolean) {
    return (
      <Accordion variant="separated" radius="md" chevronPosition="left">
        {cargos.map((cargo) => (
          <Accordion.Item key={cargo.id} value={String(cargo.id)}>
            <Accordion.Control>
              <Group justify="space-between" wrap="nowrap" pr="sm">
                <div>
                  <Text fw={600} size="sm">
                    {cargo.concepto}
                  </Text>
                  <Text size="xs" c="dimmed">
                    {formatearFechaCalendario(cargo.fecha)}
                  </Text>
                </div>
                <Stack gap={0} align="flex-end">
                  <Text fw={600} size="sm">
                    {formatearPrecio(conPago ? cargo.saldo : cargo.montoPaciente)}
                  </Text>
                  <Text size="xs" c="dimmed">
                    {conPago ? 'saldo' : 'pagado'}
                  </Text>
                </Stack>
              </Group>
            </Accordion.Control>
            <Accordion.Panel>
              <Stack>
                {detalleCargo(cargo)}
                {conPago && (
                  <Group justify="flex-end">
                    <Tooltip
                      label="El pago en línea estará disponible próximamente. Podés abonar en la clínica."
                      disabled={datos?.pagoEnLineaDisponible}
                      multiline
                      w={260}
                    >
                      <Button
                        leftSection={<IconCreditCard size={16} />}
                        variant="light"
                        disabled={!datos?.pagoEnLineaDisponible}
                        loading={iniciandoPago === cargo.id}
                        onClick={() => void pagarEnLinea(cargo.id)}
                      >
                        Pagar en línea
                      </Button>
                    </Tooltip>
                  </Group>
                )}
              </Stack>
            </Accordion.Panel>
          </Accordion.Item>
        ))}
      </Accordion>
    )
  }

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Cuenta y cobertura"
        descripcion="Lo que está a tu cargo después de la cobertura de tu obra social."
      />

      {cuenta.cargando && !datos ? (
        <EstadoCargando filas={4} alto={40} />
      ) : cuenta.error ? (
        <Alert color="red" variant="light">
          {cuenta.error}
        </Alert>
      ) : datos && resumen ? (
        <>
          <SimpleGrid cols={{ base: 1, sm: 3 }} spacing="md">
            <Indicador
              etiqueta="Saldo pendiente"
              valor={formatearPrecio(datos.cuenta.saldo)}
              destacado
            />
            <Indicador etiqueta="Pagado" valor={formatearPrecio(datos.cuenta.totalPagado)} />
            <Indicador
              etiqueta="Total a tu cargo"
              valor={formatearPrecio(datos.cuenta.totalFacturado)}
            />
          </SimpleGrid>

          {datos.cuenta.cuotasVencidas > 0 && (
            <Alert color="orange" variant="light">
              Tenés {datos.cuenta.cuotasVencidas} cuota(s) vencida(s). Acercate a la clínica para
              regularizarlas.
            </Alert>
          )}

          <Stack gap="sm">
            <Title order={4}>Pendientes</Title>
            {resumen.pendientes.length === 0 ? (
              <Paper withBorder p="md">
                <EstadoVacio
                  compacto
                  icono={<IconReceipt size={18} />}
                  mensaje="No tenés saldos pendientes."
                />
              </Paper>
            ) : (
              listaCargos(resumen.pendientes, true)
            )}
          </Stack>

          {resumen.saldados.length > 0 && (
            <Stack gap="sm">
              <Title order={4}>Saldados</Title>
              {listaCargos(resumen.saldados, false)}
            </Stack>
          )}
        </>
      ) : null}

      <TarjetaSeccion
        titulo="Cobertura"
        descripcion="La verificación la hace la clínica antes de facturar a tu obra social."
        icono={<IconShieldCheck size={18} />}
      >
        {cobertura.cargando && !cobertura.datos ? (
          <EstadoCargando filas={2} />
        ) : cobertura.error ? (
          <Alert color="red" variant="light">
            {cobertura.error}
          </Alert>
        ) : (cobertura.datos ?? []).length === 0 ? (
          <EstadoVacio
            compacto
            mensaje="Atención particular"
            descripcion="Si tenés obra social, presentá tu credencial en recepción para cargarla."
          />
        ) : (
          <SimpleGrid cols={{ base: 1, sm: 2 }} spacing="sm">
            {(cobertura.datos ?? []).map((a) => (
              <Paper key={a.id} withBorder p="md">
                <Group justify="space-between" wrap="nowrap" align="flex-start">
                  <div>
                    <Text fw={600}>{a.obraSocialNombre}</Text>
                    <Text size="sm" c="dimmed">
                      Afiliado {a.numeroAfiliado}
                      {a.plan ? ` · Plan ${a.plan}` : ''}
                    </Text>
                    <Text size="xs" c="dimmed" mt={4}>
                      Cobertura general: {a.porcentajeCobertura}%
                    </Text>
                  </div>
                  <Badge color={ETIQUETA_VERIFICACION[a.estadoVerificacion].color}>
                    {ETIQUETA_VERIFICACION[a.estadoVerificacion].etiqueta}
                  </Badge>
                </Group>
              </Paper>
            ))}
          </SimpleGrid>
        )}
      </TarjetaSeccion>
    </Stack>
  )
}
