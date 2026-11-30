import { Alert, Anchor, Button, Group, SimpleGrid, Stack, Table, Text } from '@mantine/core'
import {
  IconAlertTriangle,
  IconCalendarTime,
  IconRefresh,
  IconStethoscope,
  IconUsers,
} from '@tabler/icons-react'
import { Link } from 'react-router-dom'
import { usePanelOdontologo } from '../../application/paneles/usePaneles'
import { pendientesDeAtender } from '../../domain/paneles/types'
import { RUTAS, rutaFichaPaciente } from '../../routes/rutas'
import { formatearDiaCalendario, formatearFechaCalendario } from '../../shared/utils/fechas'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoTurnoBadge } from '../../ui/atoms/EstadoTurnoBadge/EstadoTurnoBadge'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { IndicadorPanel } from '../../ui/molecules/IndicadorPanel/IndicadorPanel'
import { TarjetaSeccion } from '../../ui/molecules/TarjetaSeccion/TarjetaSeccion'

/** Page: panel de inicio del odontólogo: agenda del día, alertas médicas y pacientes recientes. */
export function InicioOdontologoPage() {
  const { panel, cargando, error, recargar } = usePanelOdontologo()

  if (cargando && !panel) return <EstadoCargando filas={6} alto={32} />
  if (!panel)
    return (
      <Alert color="red" variant="light">
        {error ?? 'No se pudo cargar el panel.'}
      </Alert>
    )

  const porAtender = pendientesDeAtender(panel.agenda)
  const activos = panel.agenda.filter((t) => t.estado !== 'Cancelado')

  return (
    <Stack gap="lg">
      <Group justify="space-between" align="flex-end">
        <CabeceraPagina titulo="Inicio" descripcion={formatearDiaCalendario(panel.fecha)} />
        <Button
          variant="default"
          size="xs"
          leftSection={<IconRefresh size={14} />}
          loading={cargando}
          onClick={recargar}
        >
          Actualizar
        </Button>
      </Group>

      {error && (
        <Alert color="red" variant="light">
          {error}
        </Alert>
      )}

      {panel.alertas.length > 0 && (
        <Alert
          color="red"
          variant="light"
          icon={<IconAlertTriangle size={18} />}
          title="Alertas médicas de tus pacientes de hoy"
        >
          <Stack gap={6}>
            {panel.alertas.map((a) => (
              <Text size="sm" key={a.pacienteId}>
                <Anchor component={Link} to={rutaFichaPaciente(a.pacienteId, 'historia')} fw={600}>
                  {a.paciente}
                </Anchor>
                {a.horaInicio ? ` (${a.horaInicio})` : ''}: {a.alertas}
              </Text>
            ))}
          </Stack>
        </Alert>
      )}

      <SimpleGrid cols={{ base: 1, sm: 3 }}>
        <IndicadorPanel
          etiqueta="Turnos de hoy"
          valor={activos.length}
          icono={<IconCalendarTime size={20} />}
        />
        <IndicadorPanel
          etiqueta="Por atender"
          valor={porAtender}
          icono={<IconStethoscope size={20} />}
          color="blue"
        />
        <IndicadorPanel
          etiqueta="Con alertas médicas"
          valor={panel.alertas.length}
          icono={<IconAlertTriangle size={20} />}
          color={panel.alertas.length > 0 ? 'red' : 'teal'}
        />
      </SimpleGrid>

      <SimpleGrid cols={{ base: 1, lg: 2 }}>
        <TarjetaSeccion
          titulo="Agenda de hoy"
          icono={<IconCalendarTime size={18} />}
          acciones={
            <Button component={Link} to={RUTAS.odontologo} size="xs" variant="light">
              Abrir mi agenda
            </Button>
          }
        >
          {panel.agenda.length === 0 ? (
            <EstadoVacio compacto mensaje="No tenés turnos para hoy." />
          ) : (
            <Table verticalSpacing="xs">
              <Table.Tbody>
                {panel.agenda.map((t) => (
                  <Table.Tr key={t.turnoId}>
                    <Table.Td w={70} fw={600}>
                      {t.horaInicio ?? 'Entre-turno'}
                    </Table.Td>
                    <Table.Td>
                      <Text size="sm">{t.paciente}</Text>
                      {t.motivo && (
                        <Text size="xs" c="dimmed">
                          {t.motivo}
                        </Text>
                      )}
                    </Table.Td>
                    <Table.Td ta="right">
                      <EstadoTurnoBadge estado={t.estado} />
                    </Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          )}
        </TarjetaSeccion>

        <TarjetaSeccion
          titulo="Pacientes recientes"
          descripcion="Los últimos que atendiste"
          icono={<IconUsers size={18} />}
        >
          {panel.pacientesRecientes.length === 0 ? (
            <EstadoVacio compacto mensaje="Todavía no registraste atenciones." />
          ) : (
            <Stack gap={8}>
              {panel.pacientesRecientes.map((p) => (
                <Group key={p.pacienteId} justify="space-between" wrap="nowrap">
                  <Anchor component={Link} to={rutaFichaPaciente(p.pacienteId)} size="sm">
                    {p.paciente}
                  </Anchor>
                  <Text size="xs" c="dimmed">
                    {formatearFechaCalendario(p.ultimaAtencion)}
                  </Text>
                </Group>
              ))}
            </Stack>
          )}
        </TarjetaSeccion>
      </SimpleGrid>
    </Stack>
  )
}
