import { useState, type ReactNode } from 'react'
import {
  Alert,
  Badge,
  Button,
  Center,
  Group,
  Loader,
  Paper,
  SegmentedControl,
  Stack,
  Table,
  Text,
} from '@mantine/core'
import { IconDeviceFloppy, IconHistory } from '@tabler/icons-react'
import { useOdontograma } from '../../application/odontograma/useOdontograma'
import { useAuth } from '../../auth/useAuth'
import { formatearFechaHora } from '../../shared/utils/fechas'
import {
  NOMBRE_CARA,
  type MarcaOdontograma,
  type TipoOdontogramaApi,
} from '../../domain/odontograma/types'
import { OdontogramaVisor } from '../../ui/organisms/Odontograma/OdontogramaVisor'

interface OdontogramaPanelProps {
  pacienteId: number
  /** Encabezado del panel (el nombre del paciente o el de la sección que lo contiene). */
  titulo: ReactNode
  /** Entrada de historia clínica a la que se vinculan los estados que se guarden. */
  entradaHistoriaClinicaId?: number | null
}

/**
 * Odontograma inicial y evolutivo de un paciente, con su historial por pieza.
 * Solo el odontólogo registra estados; el resto lo consulta en modo lectura.
 */
export function OdontogramaPanel({
  pacienteId,
  titulo,
  entradaHistoriaClinicaId = null,
}: OdontogramaPanelProps) {
  const { tieneRol } = useAuth()
  const puedeEditar = tieneRol('Odontologo')
  const [piezaSeleccionada, setPiezaSeleccionada] = useState<number | null>(null)

  const {
    tipo,
    setTipo,
    estaCerrado,
    marcasVisibles,
    marcasPendientes,
    setMarcasPendientes,
    cargando,
    guardando,
    error,
    mensajeExito,
    guardarEstadosPendientes,
    piezaHistorial,
    historial,
    cargandoHistorial,
    errorHistorial,
    consultarHistorialPieza,
  } = useOdontograma(pacienteId, entradaHistoriaClinicaId)

  const handleChangeMarcas = (siguienteTotal: MarcaOdontograma[]) => {
    const idsGuardados = new Set(
      marcasVisibles.slice(0, marcasVisibles.length - marcasPendientes.length).map((m) => m.id),
    )
    const nuevasPendientes = siguienteTotal.filter((m) => !m.id || !idsGuardados.has(m.id))
    setMarcasPendientes(nuevasPendientes)
  }

  const handleSeleccionarPieza = (pieza: number | null) => {
    setPiezaSeleccionada(pieza)
    if (pieza !== null) {
      void consultarHistorialPieza(pieza)
    }
  }

  if (cargando) {
    return (
      <Center py="xl">
        <Loader />
      </Center>
    )
  }

  return (
    <Stack gap="md">
      <Group justify="space-between" align="flex-end" wrap="wrap">
        <div>
          <Group gap="xs">
            {titulo}
            {estaCerrado && (
              <Badge color="gray" variant="light">
                Cerrado (solo lectura)
              </Badge>
            )}
          </Group>
          <Text size="sm" c="dimmed">
            Alterná entre odontograma inicial y evolutivo, cargá estados y consultá el historial por
            pieza.
          </Text>
        </div>

        <Group gap="sm" wrap="wrap">
          <SegmentedControl
            value={tipo}
            onChange={(val) => setTipo(val as TipoOdontogramaApi)}
            data={[
              { label: 'Inicial', value: 'Inicial' },
              { label: 'Evolutivo', value: 'Evolutivo' },
            ]}
          />

          {puedeEditar && (
            <Button
              leftSection={<IconDeviceFloppy size={16} />}
              disabled={estaCerrado || marcasPendientes.length === 0}
              loading={guardando}
              onClick={() => void guardarEstadosPendientes()}
            >
              Guardar ({marcasPendientes.length})
            </Button>
          )}
        </Group>
      </Group>

      {error && (
        <Alert color="red" variant="light">
          {error}
        </Alert>
      )}

      {mensajeExito && (
        <Alert color="teal" variant="light">
          {mensajeExito}
        </Alert>
      )}

      <OdontogramaVisor
        marcas={marcasVisibles}
        onChangeMarcas={handleChangeMarcas}
        soloLectura={estaCerrado || !puedeEditar}
        piezaSeleccionada={piezaSeleccionada}
        onSeleccionarPiezaChange={handleSeleccionarPieza}
      />

      <Paper withBorder p="md" radius="md">
        <Group justify="space-between" mb="sm">
          <Group gap="xs">
            <IconHistory size={18} />
            <Text fw={700} size="sm">
              Historial de pieza{piezaHistorial ? ` FDI #${piezaHistorial}` : ''}
            </Text>
          </Group>
          {piezaHistorial && (
            <Button
              size="xs"
              variant="subtle"
              onClick={() => void consultarHistorialPieza(piezaHistorial)}
              loading={cargandoHistorial}
            >
              Actualizar historial
            </Button>
          )}
        </Group>

        {!piezaHistorial ? (
          <Text size="xs" c="dimmed">
            Seleccioná una pieza dental en el odontograma para ver su historial cronológico.
          </Text>
        ) : cargandoHistorial ? (
          <Loader size="sm" />
        ) : errorHistorial ? (
          <Alert color="red" variant="light">
            {errorHistorial}
          </Alert>
        ) : historial.length === 0 ? (
          <Text size="xs" c="dimmed">
            No hay registros históricos para la pieza #{piezaHistorial}.
          </Text>
        ) : (
          <Table striped highlightOnHover withTableBorder>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Tipo</Table.Th>
                <Table.Th>Condición</Table.Th>
                <Table.Th>Superficie</Table.Th>
                <Table.Th>Etapa</Table.Th>
                <Table.Th>Observaciones</Table.Th>
                <Table.Th>Fecha</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {historial.map((item) => (
                <Table.Tr key={item.estadoPiezaId}>
                  <Table.Td>{item.tipoOdontograma}</Table.Td>
                  <Table.Td>
                    {item.condicionCodigo} — {item.condicionNombre}
                  </Table.Td>
                  <Table.Td>
                    {item.superficie
                      ? `${item.superficie} (${NOMBRE_CARA[item.superficie]})`
                      : 'Completa'}
                  </Table.Td>
                  <Table.Td>{item.etapa}</Table.Td>
                  <Table.Td>{item.observaciones ?? '—'}</Table.Td>
                  <Table.Td>{formatearFechaHora(item.fechaRegistro)}</Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        )}
      </Paper>
    </Stack>
  )
}
