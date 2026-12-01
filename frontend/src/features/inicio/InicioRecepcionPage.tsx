import { Alert, Badge, Button, Group, SimpleGrid, Stack, Table, Text } from '@mantine/core'
import {
  IconCalendarEvent,
  IconCash,
  IconDoorEnter,
  IconFileInvoice,
  IconRefresh,
  IconUsers,
} from '@tabler/icons-react'
import { Link } from 'react-router-dom'
import { usePanelRecepcion } from '../../application/paneles/usePaneles'
import { totalesDelDia } from '../../domain/paneles/types'
import { ETIQUETA_MEDIO_PAGO } from '../../domain/pagos/reglas'
import { RUTAS } from '../../routes/rutas'
import { formatearDiaCalendario } from '../../shared/utils/fechas'
import { formatearPrecio } from '../../shared/utils/moneda'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoTurnoBadge } from '../../ui/atoms/EstadoTurnoBadge/EstadoTurnoBadge'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { IndicadorPanel } from '../../ui/molecules/IndicadorPanel/IndicadorPanel'
import { TarjetaSeccion } from '../../ui/molecules/TarjetaSeccion/TarjetaSeccion'

/** Page: panel de inicio de la recepción con la operación del día. Sin datos clínicos. */
export function InicioRecepcionPage() {
  const { panel, cargando, error, recargar } = usePanelRecepcion()

  const actualizar = (
    <Button
      variant="default"
      size="xs"
      leftSection={<IconRefresh size={14} />}
      loading={cargando && panel !== null}
      onClick={recargar}
    >
      Actualizar
    </Button>
  )

  if (cargando && !panel) return <EstadoCargando filas={6} alto={32} />
  if (!panel)
    return (
      <Alert color="red" variant="light">
        {error ?? 'No se pudo cargar el panel.'}
      </Alert>
    )

  const totales = totalesDelDia(panel.profesionales)

  return (
    <Stack gap="lg">
      <Group justify="space-between" align="flex-end">
        <CabeceraPagina titulo="Inicio" descripcion={formatearDiaCalendario(panel.fecha)} />
        {actualizar}
      </Group>

      {error && (
        <Alert color="red" variant="light">
          {error}
        </Alert>
      )}

      <SimpleGrid cols={{ base: 1, sm: 2, lg: 4 }}>
        <IndicadorPanel
          etiqueta="Turnos del día"
          valor={totales.total}
          detalle={`${totales.atendidos} atendidos`}
          icono={<IconCalendarEvent size={20} />}
        />
        <IndicadorPanel
          etiqueta="Por atender"
          valor={totales.activos}
          detalle={`${panel.enEspera} en sala de espera`}
          icono={<IconDoorEnter size={20} />}
          color="blue"
        />
        <IndicadorPanel
          etiqueta="Sin facturar"
          valor={panel.pendientesFacturar}
          detalle={`Atendidos en los últimos ${panel.diasPendientesFacturar} días`}
          icono={<IconFileInvoice size={20} />}
          color={panel.pendientesFacturar > 0 ? 'orange' : 'teal'}
        />
        <IndicadorPanel
          etiqueta="Cobrado hoy"
          valor={formatearPrecio(panel.cobros.total)}
          detalle={`${panel.cobros.cantidad} ${panel.cobros.cantidad === 1 ? 'pago' : 'pagos'}`}
          icono={<IconCash size={20} />}
          color="teal"
        />
      </SimpleGrid>

      <SimpleGrid cols={{ base: 1, lg: 2 }}>
        <TarjetaSeccion
          titulo="Próximas llegadas"
          descripcion="Pacientes en atención y los que se esperan hoy"
          icono={<IconDoorEnter size={18} />}
          acciones={
            <Button component={Link} to={RUTAS.agendaRecepcion} size="xs" variant="light">
              Ir a la agenda
            </Button>
          }
        >
          {panel.proximasLlegadas.length === 0 ? (
            <EstadoVacio compacto mensaje="No quedan pacientes por llegar hoy." />
          ) : (
            <Table verticalSpacing="xs">
              <Table.Tbody>
                {panel.proximasLlegadas.map((t) => (
                  <Table.Tr key={t.turnoId}>
                    <Table.Td w={70} fw={600}>
                      {t.horaInicio ?? 'Entre-turno'}
                    </Table.Td>
                    <Table.Td>
                      <Text size="sm">{t.paciente}</Text>
                      <Text size="xs" c="dimmed">
                        {t.odontologo}
                      </Text>
                    </Table.Td>
                    <Table.Td ta="right">
                      {t.estado === 'Pendiente' && t.horaLlegada ? (
                        <Badge color="teal" variant="filled">
                          En sala desde las {t.horaLlegada}
                        </Badge>
                      ) : (
                        <EstadoTurnoBadge estado={t.estado} />
                      )}
                    </Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          )}
        </TarjetaSeccion>

        <TarjetaSeccion
          titulo="Turnos por profesional"
          icono={<IconUsers size={18} />}
          acciones={
            panel.pendientesFacturar > 0 && (
              <Button component={Link} to={RUTAS.historialTurnos} size="xs" variant="light">
                Facturar atenciones
              </Button>
            )
          }
        >
          {panel.profesionales.length === 0 ? (
            <EstadoVacio compacto mensaje="No hay turnos registrados para hoy." />
          ) : (
            <Table.ScrollContainer minWidth={420}>
              <Table verticalSpacing="xs" striped>
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th>Profesional</Table.Th>
                    <Table.Th ta="right">Total</Table.Th>
                    <Table.Th ta="right">Pendientes</Table.Th>
                    <Table.Th ta="right">En curso</Table.Th>
                    <Table.Th ta="right">Atendidos</Table.Th>
                    <Table.Th ta="right">Ausentes</Table.Th>
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {panel.profesionales.map((p) => (
                    <Table.Tr key={p.odontologoId}>
                      <Table.Td>{p.odontologo}</Table.Td>
                      <Table.Td ta="right">{p.total - p.cancelados}</Table.Td>
                      <Table.Td ta="right">{p.pendientes}</Table.Td>
                      <Table.Td ta="right">{p.enCurso}</Table.Td>
                      <Table.Td ta="right">{p.finalizados}</Table.Td>
                      <Table.Td ta="right">{p.ausentes}</Table.Td>
                    </Table.Tr>
                  ))}
                </Table.Tbody>
              </Table>
            </Table.ScrollContainer>
          )}
          {panel.cobros.porMedio.length > 0 && (
            <Text size="xs" c="dimmed" mt="sm">
              Cobros de hoy:{' '}
              {panel.cobros.porMedio
                .map((m) => `${ETIQUETA_MEDIO_PAGO[m.medio]} ${formatearPrecio(m.total)}`)
                .join(' · ')}
            </Text>
          )}
        </TarjetaSeccion>
      </SimpleGrid>
    </Stack>
  )
}
