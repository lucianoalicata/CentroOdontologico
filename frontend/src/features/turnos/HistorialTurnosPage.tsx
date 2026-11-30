import { useState } from 'react'
import {
  ActionIcon,
  Alert,
  Badge,
  Button,
  Group,
  Pagination,
  Paper,
  Select,
  SimpleGrid,
  Stack,
  Table,
  Text,
  TextInput,
  Tooltip,
} from '@mantine/core'
import {
  IconEye,
  IconFilterOff,
  IconReceipt2,
  IconSearch,
  IconStethoscope,
} from '@tabler/icons-react'
import { Link } from 'react-router-dom'
import { useHistorialTurnos } from '../../application/turnos/useHistorialTurnos'
import { useOdontologos } from '../../application/odontologos/useOdontologos'
import { useConsulta } from '../../application/comun/useConsulta'
import { useAuth } from '../../auth/useAuth'
import { obrasSocialesRepository } from '../../infrastructure/obrasSociales/obrasSocialesRepository'
import {
  accionesTurnoHistorial,
  facturacionTurno,
  type FiltroCobertura,
} from '../../domain/turnos/historial'
import { ETIQUETA_ESTADO } from '../../domain/turnos/reglas'
import type { EstadoTurno } from '../../domain/turnos/types'
import { rutaAtencion, rutaCuentaPaciente } from '../../routes/rutas'
import { formatearFechaCalendario } from '../../shared/utils/fechas'
import { formatearPrecio } from '../../shared/utils/moneda'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { DetalleTurnoAdministrativo } from '../../ui/organisms/DetalleTurnoAdministrativo/DetalleTurnoAdministrativo'

const TODOS = '__todos__'

const ESTADOS: { value: string; label: string }[] = [
  { value: TODOS, label: 'Todos los estados' },
  ...(['Finalizado', 'Ausente', 'Cancelado', 'Pendiente', 'EnCurso'] as EstadoTurno[]).map((e) => ({
    value: e,
    label: ETIQUETA_ESTADO[e].etiqueta,
  })),
]

const COBERTURAS: { value: string; label: string }[] = [
  { value: TODOS, label: 'Toda cobertura' },
  { value: 'SinFacturar', label: 'Sin facturar' },
  { value: 'Particular', label: 'Particular' },
  { value: 'ObraSocial', label: 'Obra social' },
]

/**
 * Page: historial de turnos del personal con filtros. El odontólogo ve sus turnos y abre la
 * atención; la secretaría y el administrador ven todos, el detalle administrativo y la cuenta.
 */
export function HistorialTurnosPage() {
  const { usuario, tieneRol } = useAuth()
  const esOdontologo = tieneRol('Odontologo') && Boolean(usuario?.odontologoId)
  const gestionaCobros = tieneRol('Secretaria', 'Administrador')
  const veTodos = gestionaCobros

  const { filtro, cambiar, limpiar, resultado, cargando, error, recargar } = useHistorialTurnos()
  const { odontologos } = useOdontologos(veTodos)
  const obras = useConsulta(
    () =>
      filtro.cobertura === 'ObraSocial'
        ? obrasSocialesRepository.listarActivas()
        : Promise.resolve([]),
    [filtro.cobertura],
  )
  const [detalleId, setDetalleId] = useState<number | null>(null)

  const filas = resultado?.items ?? []

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Turnos atendidos"
        descripcion={
          veTodos
            ? 'Buscá turnos por fecha, profesional, paciente, estado o cobertura. Con "Sin facturar" ves lo que falta cobrar.'
            : 'Tus turnos anteriores. Abrí cada atención en modo consulta.'
        }
      />

      <Paper withBorder p="md" shadow="xs">
        <Stack gap="sm">
          <SimpleGrid cols={{ base: 1, sm: 2, lg: veTodos ? 4 : 3 }} spacing="sm">
            <TextInput
              label="Desde"
              type="date"
              value={filtro.desde}
              max={filtro.hasta}
              onChange={(e) => e.currentTarget.value && cambiar('desde', e.currentTarget.value)}
            />
            <TextInput
              label="Hasta"
              type="date"
              value={filtro.hasta}
              min={filtro.desde}
              onChange={(e) => e.currentTarget.value && cambiar('hasta', e.currentTarget.value)}
            />
            {veTodos && (
              <Select
                label="Profesional"
                data={[
                  { value: TODOS, label: 'Todos los profesionales' },
                  ...odontologos.map((o) => ({
                    value: String(o.id),
                    label: `${o.apellido}, ${o.nombre}`,
                  })),
                ]}
                value={filtro.odontologoId ? String(filtro.odontologoId) : TODOS}
                onChange={(v) => cambiar('odontologoId', !v || v === TODOS ? null : Number(v))}
                allowDeselect={false}
              />
            )}
            <TextInput
              label="Paciente"
              placeholder="Apellido, nombre o DNI"
              leftSection={<IconSearch size={16} />}
              value={filtro.paciente}
              onChange={(e) => cambiar('paciente', e.currentTarget.value)}
            />
          </SimpleGrid>
          <Group align="flex-end" gap="sm" wrap="wrap">
            <Select
              label="Estado"
              w={200}
              data={ESTADOS}
              value={filtro.estado ?? TODOS}
              onChange={(v) => cambiar('estado', !v || v === TODOS ? null : (v as EstadoTurno))}
              allowDeselect={false}
            />
            <Select
              label="Cobertura"
              w={200}
              data={COBERTURAS}
              value={filtro.cobertura ?? TODOS}
              onChange={(v) => {
                cambiar('cobertura', !v || v === TODOS ? null : (v as FiltroCobertura))
                cambiar('obraSocialId', null)
              }}
              allowDeselect={false}
            />
            {filtro.cobertura === 'ObraSocial' && (
              <Select
                label="Obra social"
                w={220}
                placeholder="Todas"
                clearable
                data={(obras.datos ?? []).map((o) => ({ value: String(o.id), label: o.nombre }))}
                value={filtro.obraSocialId ? String(filtro.obraSocialId) : null}
                onChange={(v) => cambiar('obraSocialId', v ? Number(v) : null)}
              />
            )}
            <Button
              variant="subtle"
              color="gray"
              leftSection={<IconFilterOff size={16} />}
              onClick={limpiar}
            >
              Limpiar filtros
            </Button>
          </Group>
        </Stack>
      </Paper>

      <Paper withBorder p="md" shadow="xs">
        {cargando && !resultado ? (
          <EstadoCargando filas={6} alto={30} />
        ) : error ? (
          <Alert color="red" variant="light" title="No se pudo buscar">
            <Group justify="space-between">
              {error}
              <Button size="xs" variant="light" color="red" onClick={recargar}>
                Reintentar
              </Button>
            </Group>
          </Alert>
        ) : filas.length === 0 ? (
          <EstadoVacio
            mensaje="No hay turnos con esos filtros."
            descripcion="Probá con otro rango de fechas o quitá algún filtro."
          />
        ) : (
          <Stack gap="sm">
            <Text size="sm" c="dimmed">
              {resultado?.totalItems} turno(s) encontrados
            </Text>
            <Table.ScrollContainer minWidth={900}>
              <Table striped opacity={cargando ? 0.6 : 1}>
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th>Fecha</Table.Th>
                    <Table.Th>Paciente</Table.Th>
                    {veTodos && <Table.Th>Profesional</Table.Th>}
                    <Table.Th>Estado</Table.Th>
                    <Table.Th>Facturación</Table.Th>
                    <Table.Th ta="right">A cargo / saldo</Table.Th>
                    <Table.Th ta="right">Acciones</Table.Th>
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {filas.map((t) => {
                    const acciones = accionesTurnoHistorial(t, { esOdontologo, gestionaCobros })
                    const facturacion = facturacionTurno(t)
                    return (
                      <Table.Tr key={t.turnoId}>
                        <Table.Td>
                          <Text size="sm" fw={500}>
                            {formatearFechaCalendario(t.fecha)}
                          </Text>
                          <Text size="xs" c="dimmed">
                            {t.horaInicio ?? 'Entre-turno'}
                          </Text>
                        </Table.Td>
                        <Table.Td>
                          <Text size="sm" fw={500}>
                            {t.paciente}
                          </Text>
                          <Text size="xs" c="dimmed">
                            {t.dni ? `DNI ${t.dni}` : 'Sin ficha'}
                          </Text>
                        </Table.Td>
                        {veTodos && <Table.Td>{t.odontologo}</Table.Td>}
                        <Table.Td>
                          <Badge color={ETIQUETA_ESTADO[t.estado].color}>
                            {ETIQUETA_ESTADO[t.estado].etiqueta}
                          </Badge>
                        </Table.Td>
                        <Table.Td>
                          <Badge color={facturacion.color} variant="light">
                            {facturacion.etiqueta}
                          </Badge>
                        </Table.Td>
                        <Table.Td ta="right">
                          {t.facturado ? (
                            <>
                              <Text size="sm">{formatearPrecio(t.montoPaciente)}</Text>
                              <Text size="xs" c={t.saldo > 0 ? 'orange.8' : 'dimmed'}>
                                saldo {formatearPrecio(t.saldo)}
                              </Text>
                            </>
                          ) : (
                            <Text size="sm" c="dimmed">
                              —
                            </Text>
                          )}
                        </Table.Td>
                        <Table.Td>
                          <Group gap={4} justify="flex-end" wrap="nowrap">
                            {acciones.verAtencion && (
                              <Tooltip label="Ver atención">
                                <ActionIcon
                                  component={Link}
                                  to={rutaAtencion(t.turnoId)}
                                  variant="subtle"
                                  aria-label="Ver atención"
                                >
                                  <IconStethoscope size={16} />
                                </ActionIcon>
                              </Tooltip>
                            )}
                            <Tooltip label="Detalle administrativo">
                              <ActionIcon
                                variant="subtle"
                                color="gray"
                                aria-label="Detalle administrativo"
                                onClick={() => setDetalleId(t.turnoId)}
                              >
                                <IconEye size={16} />
                              </ActionIcon>
                            </Tooltip>
                            {acciones.irACuenta && t.pacienteId && (
                              <Tooltip
                                label={
                                  t.facturado ? 'Cobrar en la cuenta' : 'Facturar en la cuenta'
                                }
                              >
                                <ActionIcon
                                  component={Link}
                                  to={rutaCuentaPaciente(t.pacienteId)}
                                  variant="subtle"
                                  color="orange"
                                  aria-label="Cuenta del paciente"
                                >
                                  <IconReceipt2 size={16} />
                                </ActionIcon>
                              </Tooltip>
                            )}
                          </Group>
                        </Table.Td>
                      </Table.Tr>
                    )
                  })}
                </Table.Tbody>
              </Table>
            </Table.ScrollContainer>
            {(resultado?.totalPages ?? 1) > 1 && (
              <Group justify="center">
                <Pagination
                  value={filtro.pageIndex}
                  total={resultado?.totalPages ?? 1}
                  onChange={(p) => cambiar('pageIndex', p)}
                />
              </Group>
            )}
          </Stack>
        )}
      </Paper>

      <DetalleTurnoAdministrativo turnoId={detalleId} onCerrar={() => setDetalleId(null)} />
    </Stack>
  )
}
