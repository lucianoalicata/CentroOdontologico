import { EstadoCargando } from '../../atoms/EstadoCargando/EstadoCargando'
import {
  ActionIcon,
  Alert,
  Anchor,
  Button,
  Group,
  Paper,
  Stack,
  Table,
  Tooltip,
} from '@mantine/core'
import { IconDental, IconFileText, IconReceipt2, IconRestore } from '@tabler/icons-react'
import { Link } from 'react-router-dom'
import { rutaFichaPaciente } from '../../../routes/rutas'
import { formatearFecha, formatearFechaCalendario } from '../../../shared/utils/fechas'
import { mensajeListaVacia } from '../../../domain/pacientes/reglas'
import { AccionesTabla } from '../../molecules/AccionesTabla/AccionesTabla'
import { BuscadorTexto } from '../../molecules/BuscadorTexto/BuscadorTexto'
import { PaginadorTabla } from '../../molecules/PaginadorTabla/PaginadorTabla'
import { EstadoPortalBadge } from '../../atoms/EstadoPortalBadge/EstadoPortalBadge'
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio'
import type { PacienteDto, VistaPadron } from '../../../domain/pacientes/types'

interface Props {
  pacientes: PacienteDto[]
  cargando: boolean
  /** Error al cargar la lista; se muestra con la opción de reintentar. */
  error?: string | null
  onReintentar?: () => void
  vista?: VistaPadron
  filtro: string
  pagina: number
  totalPaginas: number
  onCambiarFiltro: (valor: string) => void
  onCambiarPagina: (pagina: number) => void
  onEditar: (paciente: PacienteDto) => void
  onDarDeBaja: (paciente: PacienteDto) => void
  onReactivar?: (paciente: PacienteDto) => void
  /** Paciente sobre el que hay una acción en curso (deshabilita sus botones). */
  accionandoId?: number | null
  /** Muestra el acceso a la historia clínica y al odontograma (odontólogo y administrador). */
  mostrarHistoriaClinica?: boolean
}

/**
 * Organism: tabla completa de pacientes con buscador y paginación.
 * Recibe datos y callbacks como props; no llama al repositorio directamente.
 */
export function TablaPacientes({
  pacientes,
  cargando,
  error = null,
  onReintentar,
  vista = 'activos',
  filtro,
  pagina,
  totalPaginas,
  onCambiarFiltro,
  onCambiarPagina,
  onEditar,
  onDarDeBaja,
  onReactivar,
  accionandoId = null,
  mostrarHistoriaClinica = false,
}: Props) {
  const esVistaInactivos = vista === 'inactivos'

  return (
    <Paper withBorder p="md" radius="md">
      <Stack>
        <BuscadorTexto
          value={filtro}
          onChange={onCambiarFiltro}
          placeholder="Buscar por apellido y nombre, DNI o teléfono..."
        />

        {cargando ? (
          <EstadoCargando filas={5} alto={24} />
        ) : error ? (
          <Alert color="red" variant="light" title="No se pudo cargar el padrón">
            <Stack gap="xs" align="flex-start">
              {error}
              {onReintentar && (
                <Button size="xs" variant="light" color="red" onClick={onReintentar}>
                  Reintentar
                </Button>
              )}
            </Stack>
          </Alert>
        ) : pacientes.length === 0 ? (
          <EstadoVacio mensaje={mensajeListaVacia(vista, filtro)} />
        ) : (
          <Table.ScrollContainer minWidth={700}>
            <Table striped highlightOnHover verticalSpacing="sm">
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>Apellido y Nombre</Table.Th>
                  <Table.Th>DNI</Table.Th>
                  <Table.Th>Teléfono</Table.Th>
                  <Table.Th>Nacimiento</Table.Th>
                  <Table.Th>Domicilio</Table.Th>
                  <Table.Th>{esVistaInactivos ? 'Baja' : 'Portal'}</Table.Th>
                  <Table.Th ta="right">Acciones</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {pacientes.map((p) => (
                  <Table.Tr key={p.id}>
                    <Table.Td fw={500}>
                      {esVistaInactivos ? (
                        `${p.apellido}, ${p.nombre}`
                      ) : (
                        <Anchor component={Link} to={rutaFichaPaciente(p.id)} fw={500} size="sm">
                          {p.apellido}, {p.nombre}
                        </Anchor>
                      )}
                    </Table.Td>
                    <Table.Td>{p.dni}</Table.Td>
                    <Table.Td>{p.telefono}</Table.Td>
                    <Table.Td>{formatearFechaCalendario(p.fechaNacimiento)}</Table.Td>
                    <Table.Td>{p.domicilio ?? '—'}</Table.Td>
                    <Table.Td>
                      {esVistaInactivos ? (
                        formatearFecha(p.fechaBaja)
                      ) : (
                        <EstadoPortalBadge activo={p.tieneCuentaWeb} />
                      )}
                    </Table.Td>
                    <Table.Td>
                      {esVistaInactivos ? (
                        <Group justify="flex-end">
                          <Button
                            size="xs"
                            variant="light"
                            leftSection={<IconRestore size={14} />}
                            loading={accionandoId === p.id}
                            disabled={!onReactivar}
                            onClick={() => onReactivar?.(p)}
                          >
                            Reactivar
                          </Button>
                        </Group>
                      ) : (
                        <Group gap="xs" justify="flex-end" wrap="nowrap">
                          {mostrarHistoriaClinica && (
                            <Tooltip label="Historia clínica">
                              <ActionIcon
                                component={Link}
                                to={rutaFichaPaciente(p.id, 'historia')}
                                variant="subtle"
                                color="teal"
                                aria-label="Historia clínica"
                              >
                                <IconFileText size={16} />
                              </ActionIcon>
                            </Tooltip>
                          )}
                          {mostrarHistoriaClinica && (
                            <Tooltip label="Odontograma">
                              <ActionIcon
                                component={Link}
                                to={rutaFichaPaciente(p.id, 'odontograma')}
                                variant="subtle"
                                color="grape"
                                aria-label="Odontograma"
                              >
                                <IconDental size={16} />
                              </ActionIcon>
                            </Tooltip>
                          )}
                          <Tooltip label="Cuenta y cobertura">
                            <ActionIcon
                              component={Link}
                              to={rutaFichaPaciente(p.id, 'cuenta')}
                              variant="subtle"
                              color="orange"
                              aria-label="Cuenta y cobertura"
                            >
                              <IconReceipt2 size={16} />
                            </ActionIcon>
                          </Tooltip>
                          <AccionesTabla
                            onEditar={() => onEditar(p)}
                            onEliminar={() => onDarDeBaja(p)}
                            etiquetaEditar="Editar paciente"
                            etiquetaEliminar="Dar de baja"
                            deshabilitado={accionandoId === p.id}
                          />
                        </Group>
                      )}
                    </Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          </Table.ScrollContainer>
        )}

        <PaginadorTabla pagina={pagina} totalPaginas={totalPaginas} onChange={onCambiarPagina} />
      </Stack>
    </Paper>
  )
}
