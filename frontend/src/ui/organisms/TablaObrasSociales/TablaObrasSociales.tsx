import { ActionIcon, Badge, Group, Paper, Table, Tooltip } from '@mantine/core'
import { EstadoCargando } from '../../atoms/EstadoCargando/EstadoCargando'
import { IconEdit, IconRefresh, IconTrash } from '@tabler/icons-react'
import { ETIQUETA_MODALIDAD } from '../../../domain/obrasSociales/reglas'
import type { ObraSocialDto } from '../../../domain/obrasSociales/types'
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio'

interface Props {
  obrasSociales: ObraSocialDto[]
  cargando: boolean
  onEditar: (o: ObraSocialDto) => void
  onDarDeBaja: (o: ObraSocialDto) => void
  onReactivar: (o: ObraSocialDto) => void
}

/** Organism: listado de obras sociales con su modalidad de presentación y cobertura. */
export function TablaObrasSociales({
  obrasSociales,
  cargando,
  onEditar,
  onDarDeBaja,
  onReactivar,
}: Props) {
  if (cargando) return <EstadoCargando filas={4} alto={28} />

  return (
    <Paper withBorder radius="md" p="md">
      {obrasSociales.length === 0 ? (
        <EstadoVacio mensaje="No hay obras sociales registradas." />
      ) : (
        <Table striped highlightOnHover verticalSpacing="sm">
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Código</Table.Th>
              <Table.Th>Nombre</Table.Th>
              <Table.Th>Presentación</Table.Th>
              <Table.Th ta="right">Cobertura</Table.Th>
              <Table.Th>Estado</Table.Th>
              <Table.Th ta="right">Acciones</Table.Th>
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {obrasSociales.map((o) => (
              <Table.Tr key={o.id} opacity={o.activo ? 1 : 0.6}>
                <Table.Td fw={600}>{o.codigo}</Table.Td>
                <Table.Td>{o.nombre}</Table.Td>
                <Table.Td>
                  <Badge variant="light" color={o.modalidad === 'PortalWeb' ? 'blue' : 'grape'}>
                    {ETIQUETA_MODALIDAD[o.modalidad]}
                  </Badge>
                </Table.Td>
                <Table.Td ta="right">{o.porcentajeCobertura} %</Table.Td>
                <Table.Td>
                  <Badge variant="dot" color={o.activo ? 'teal' : 'gray'}>
                    {o.activo ? 'Activa' : 'Dada de baja'}
                  </Badge>
                </Table.Td>
                <Table.Td>
                  <Group gap="xs" justify="flex-end" wrap="nowrap">
                    {o.activo ? (
                      <>
                        <Tooltip label="Editar">
                          <ActionIcon
                            variant="subtle"
                            aria-label="Editar"
                            onClick={() => onEditar(o)}
                          >
                            <IconEdit size={16} />
                          </ActionIcon>
                        </Tooltip>
                        <Tooltip label="Dar de baja">
                          <ActionIcon
                            variant="subtle"
                            color="red"
                            aria-label="Dar de baja"
                            onClick={() => onDarDeBaja(o)}
                          >
                            <IconTrash size={16} />
                          </ActionIcon>
                        </Tooltip>
                      </>
                    ) : (
                      <Tooltip label="Reactivar">
                        <ActionIcon
                          variant="subtle"
                          color="teal"
                          aria-label="Reactivar"
                          onClick={() => onReactivar(o)}
                        >
                          <IconRefresh size={16} />
                        </ActionIcon>
                      </Tooltip>
                    )}
                  </Group>
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      )}
    </Paper>
  )
}
