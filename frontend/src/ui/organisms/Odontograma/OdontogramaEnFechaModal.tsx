import { useState } from 'react'
import { Alert, Group, Modal, SegmentedControl, Stack, Text } from '@mantine/core'
import {
  useHistorialPieza,
  useOdontogramaEnFecha,
} from '../../../application/odontograma/useOdontogramaEnFecha'
import { historialHasta } from '../../../domain/odontograma/detallePieza'
import type { TipoOdontogramaApi } from '../../../domain/odontograma/types'
import { fechaLocalDeUtc, formatearDiaCalendario } from '../../../shared/utils/fechas'
import { EstadoCargando } from '../../atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio'
import { DetallePiezaPanel } from './DetallePiezaPanel'
import { OdontogramaVisor } from './OdontogramaVisor'

interface Props {
  pacienteId: number
  /** Día a consultar (YYYY-MM-DD); null cierra el modal. */
  fecha: string | null
  onCerrar: () => void
}

/** Organism: odontograma en modo lectura tal como estaba al final de un día pasado. */
export function OdontogramaEnFechaModal({ pacienteId, fecha, onCerrar }: Props) {
  const [tipo, setTipo] = useState<TipoOdontogramaApi>('Evolutivo')
  const { odontograma, cargando, error } = useOdontogramaEnFecha(pacienteId, tipo, fecha)
  const [pieza, setPieza] = useState<number | null>(null)
  const historial = useHistorialPieza(pacienteId, pieza)

  return (
    <Modal
      opened={fecha !== null}
      onClose={onCerrar}
      size="xl"
      title={`Odontograma al ${formatearDiaCalendario(fecha)}`}
    >
      <Stack>
        <Group justify="space-between" wrap="wrap">
          <Text size="sm" c="dimmed" maw={520}>
            Muestra lo registrado hasta ese día. Los cambios posteriores no aparecen.
          </Text>
          <SegmentedControl
            value={tipo}
            onChange={(v) => setTipo(v as TipoOdontogramaApi)}
            data={[
              { label: 'Evolutivo', value: 'Evolutivo' },
              { label: 'Inicial', value: 'Inicial' },
            ]}
          />
        </Group>
        {cargando ? (
          <EstadoCargando filas={6} alto={26} />
        ) : error ? (
          <Alert color="red" variant="light">
            {error}
          </Alert>
        ) : !odontograma || odontograma.marcas.length === 0 ? (
          <EstadoVacio mensaje="No había registros en el odontograma hasta ese día." />
        ) : (
          <OdontogramaVisor
            marcas={odontograma.marcas}
            soloLectura
            piezaSeleccionada={pieza}
            onSeleccionarPiezaChange={setPieza}
            panelPieza={
              <DetallePiezaPanel
                pieza={pieza}
                marcas={odontograma.marcas.filter((m) => m.pieza === pieza)}
                historial={historialHasta(historial.historial, fecha, fechaLocalDeUtc)}
                cargandoHistorial={historial.cargando}
                errorHistorial={historial.error}
                notaHistorial="Registros hasta ese día."
              />
            }
          />
        )}
      </Stack>
    </Modal>
  )
}
