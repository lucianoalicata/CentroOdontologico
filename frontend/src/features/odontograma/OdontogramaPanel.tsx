import { useState, type ReactNode } from 'react'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import {
  Alert,
  Badge,
  Button,
  Group,
  Modal,
  SegmentedControl,
  Stack,
  Text,
  Tooltip,
} from '@mantine/core'
import { IconDeviceFloppy, IconHistory, IconLock } from '@tabler/icons-react'
import { useOdontograma } from '../../application/odontograma/useOdontograma'
import { useAuth } from '../../auth/useAuth'
import {
  condicionPorId,
  type MarcaOdontograma,
  type TipoOdontogramaApi,
} from '../../domain/odontograma/types'
import { DetallePiezaPanel } from '../../ui/organisms/Odontograma/DetallePiezaPanel'
import { OdontogramaVisor } from '../../ui/organisms/Odontograma/OdontogramaVisor'

interface OdontogramaPanelProps {
  pacienteId: number
  /** Encabezado del panel (el nombre del paciente o el de la sección que lo contiene). */
  titulo: ReactNode
  /** Entrada de historia clínica a la que se vinculan los estados que se guarden. */
  entradaHistoriaClinicaId?: number | null
  /** Edad del paciente, para mostrar primero la dentición que corresponde. */
  edadPaciente?: number | null
}

/**
 * Odontograma inicial y evolutivo de un paciente, con su historial por pieza.
 * Solo el odontólogo registra estados; el resto lo consulta en modo lectura. Si el odontograma
 * admite registros lo informa la API (reglas del dominio); el panel solo muestra el motivo.
 */
export function OdontogramaPanel({
  pacienteId,
  titulo,
  entradaHistoriaClinicaId = null,
  edadPaciente = null,
}: OdontogramaPanelProps) {
  const { tieneRol } = useAuth()
  const esOdontologo = tieneRol('Odontologo')
  const [piezaSeleccionada, setPiezaSeleccionada] = useState<number | null>(null)
  const [confirmarCierre, setConfirmarCierre] = useState(false)

  const {
    tipo,
    setTipo,
    estaCerrado,
    admiteRegistros,
    motivoSoloLectura,
    marcasGuardadas,
    marcasVisibles,
    marcasPendientes,
    setMarcasPendientes,
    cargando,
    guardando,
    error,
    mensajeExito,
    guardarEstadosPendientes,
    quitarMarcaGuardada,
    cerrarInicial,
    piezaHistorial,
    historial,
    cargandoHistorial,
    errorHistorial,
    consultarHistorialPieza,
  } = useOdontograma(pacienteId, entradaHistoriaClinicaId)

  const puedeEditar = esOdontologo && admiteRegistros
  const hayPendientes = marcasPendientes.length > 0
  const esPendiente = (marca: MarcaOdontograma) => marcasPendientes.includes(marca)

  const handleChangeMarcas = (siguienteTotal: MarcaOdontograma[]) => {
    const guardadas = new Set(marcasGuardadas)
    setMarcasPendientes(siguienteTotal.filter((m) => !guardadas.has(m)))
  }

  const handleQuitarMarca = (marca: MarcaOdontograma) => {
    if (esPendiente(marca)) {
      setMarcasPendientes(marcasPendientes.filter((m) => m !== marca))
      return
    }
    void quitarMarcaGuardada(marca)
  }

  const handleSeleccionarPieza = (pieza: number | null) => {
    setPiezaSeleccionada(pieza)
    if (pieza !== null) {
      void consultarHistorialPieza(pieza)
    }
  }

  async function handleCerrarInicial() {
    const cerrado = await cerrarInicial()
    if (cerrado) setConfirmarCierre(false)
  }

  if (cargando) {
    return <EstadoCargando filas={5} alto={24} />
  }

  // Observaciones vigentes e historial de la pieza elegida; al editar se muestra debajo del dibujo.
  const detallePieza = (
    <DetallePiezaPanel
      pieza={piezaHistorial}
      marcas={
        piezaHistorial === null ? [] : marcasVisibles.filter((m) => m.pieza === piezaHistorial)
      }
      historial={historial}
      cargandoHistorial={cargandoHistorial}
      errorHistorial={errorHistorial}
      accion={
        piezaHistorial !== null && (
          <Button
            size="xs"
            variant="subtle"
            leftSection={<IconHistory size={14} />}
            onClick={() => void consultarHistorialPieza(piezaHistorial)}
            loading={cargandoHistorial}
          >
            Actualizar
          </Button>
        )
      }
    />
  )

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
            El inicial registra el estado con el que llega el paciente; al cerrarlo, la evolución se
            registra en el evolutivo.
          </Text>
        </div>

        <Group gap="sm" wrap="wrap">
          <Tooltip
            label="Guardá o descartá las marcas pendientes antes de cambiar"
            disabled={!hayPendientes}
          >
            <SegmentedControl
              value={tipo}
              onChange={(val) => setTipo(val as TipoOdontogramaApi)}
              disabled={hayPendientes || guardando}
              data={[
                { label: 'Inicial', value: 'Inicial' },
                { label: 'Evolutivo', value: 'Evolutivo' },
              ]}
            />
          </Tooltip>

          {puedeEditar && (
            <Button
              leftSection={<IconDeviceFloppy size={16} />}
              disabled={!hayPendientes}
              loading={guardando}
              onClick={() => void guardarEstadosPendientes()}
            >
              Guardar ({marcasPendientes.length})
            </Button>
          )}

          {esOdontologo && tipo === 'Inicial' && !estaCerrado && admiteRegistros && (
            <Button
              variant="light"
              color="gray"
              leftSection={<IconLock size={16} />}
              disabled={hayPendientes || guardando}
              onClick={() => setConfirmarCierre(true)}
            >
              Cerrar inicial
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

      {esOdontologo && !admiteRegistros && motivoSoloLectura && !error && (
        <Alert color="blue" variant="light">
          {motivoSoloLectura}
        </Alert>
      )}

      <OdontogramaVisor
        // La dentición inicial se elige por edad: se vuelve a montar cuando llega el dato.
        key={edadPaciente === null ? 'sin-edad' : 'con-edad'}
        marcas={marcasVisibles}
        onChangeMarcas={handleChangeMarcas}
        soloLectura={!puedeEditar}
        edadPaciente={edadPaciente}
        piezaSeleccionada={piezaSeleccionada}
        onSeleccionarPiezaChange={handleSeleccionarPieza}
        onQuitarMarca={handleQuitarMarca}
        // En el evolutivo los registros guardados no se quitan: se registra el estado nuevo.
        puedeQuitarMarca={(marca) => esPendiente(marca) || tipo === 'Inicial'}
        panelPieza={puedeEditar ? undefined : detallePieza}
      />

      {puedeEditar && detallePieza}

      <Modal
        opened={confirmarCierre}
        onClose={() => setConfirmarCierre(false)}
        title="Cerrar odontograma inicial"
        centered
      >
        <Stack>
          <Text size="sm">
            El odontograma inicial queda inmutable y ya no se puede corregir. A partir de ese
            momento la evolución del paciente se registra en el odontograma evolutivo.
          </Text>
          <Text size="sm" c="dimmed">
            Registros cargados: {marcasGuardadas.length}
            {marcasGuardadas.length > 0 &&
              ` (${[...new Set(marcasGuardadas.map((m) => condicionPorId(m.condicion).nombre))].join(', ')})`}
          </Text>
          <Group justify="flex-end">
            <Button
              variant="default"
              onClick={() => setConfirmarCierre(false)}
              disabled={guardando}
            >
              Cancelar
            </Button>
            <Button color="dark" loading={guardando} onClick={() => void handleCerrarInicial()}>
              Cerrar inicial
            </Button>
          </Group>
        </Stack>
      </Modal>
    </Stack>
  )
}
