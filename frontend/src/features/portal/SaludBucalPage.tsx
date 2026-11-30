import { useMemo, useState } from 'react'
import {
  Alert,
  Button,
  Group,
  Paper,
  SegmentedControl,
  Select,
  Stack,
  Tabs,
  Text,
} from '@mantine/core'
import { IconCalendarEvent, IconDental, IconNotes, IconPrinter } from '@tabler/icons-react'
import { RUTAS } from '../../routes/rutas'
import {
  useAtencionesPaciente,
  useCambiosPorAtencion,
  useHistorialPiezaPaciente,
  useOdontogramaPaciente,
} from '../../application/portal/usePortalPaciente'
import {
  cambiosPorEntrada,
  fechasDeAtenciones,
  historialHasta,
} from '../../domain/odontograma/detallePieza'
import type { TipoOdontogramaApi } from '../../domain/odontograma/types'
import {
  fechaLocalDeUtc,
  formatearDiaCalendario,
  formatearFechaCalendario,
} from '../../shared/utils/fechas'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { CambiosOdontograma } from '../../ui/molecules/CambiosOdontograma/CambiosOdontograma'
import { LineaAtenciones } from '../../ui/organisms/LineaAtenciones/LineaAtenciones'
import { DetallePiezaPanel } from '../../ui/organisms/Odontograma/DetallePiezaPanel'
import { OdontogramaVisor } from '../../ui/organisms/Odontograma/OdontogramaVisor'

/** Valor del selector "Ver como estaba" para el estado de hoy. */
const ESTADO_ACTUAL = 'actual'

/**
 * Page: atenciones anteriores y odontograma del paciente, en modo lectura. Permite ver el
 * odontograma como estaba el día de cada atención y lo que cambió en cada una. Todo se consulta
 * sobre el paciente de la sesión.
 */
export function SaludBucalPage() {
  const [pestana, setPestana] = useState<string | null>('atenciones')
  const atenciones = useAtencionesPaciente()
  const cambios = useCambiosPorAtencion()

  const [tipo, setTipo] = useState<TipoOdontogramaApi>('Evolutivo')
  const [fecha, setFecha] = useState<string | null>(null)
  const [pieza, setPieza] = useState<number | null>(null)
  const odontograma = useOdontogramaPaciente(tipo, fecha)
  const historial = useHistorialPiezaPaciente(pieza)

  const fechas = useMemo(
    () => fechasDeAtenciones(atenciones.atenciones.map((a) => fechaLocalDeUtc(a.fechaCreacion))),
    [atenciones.atenciones],
  )
  const cambiosDe = useMemo(() => cambiosPorEntrada(cambios.grupos), [cambios.grupos])
  const marcas = odontograma.odontograma?.marcas ?? []

  function verComoEstaba(dia: string | null) {
    setFecha(dia)
    setPestana('odontograma')
  }

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Mi salud bucal"
        descripcion="Tus atenciones en la clínica y el estado de tus piezas dentales."
        extra={
          <Button
            component="a"
            href={RUTAS.imprimirMiHistoriaClinica}
            target="_blank"
            rel="noopener"
            variant="default"
            leftSection={<IconPrinter size={16} />}
          >
            Imprimir mi historia clínica
          </Button>
        }
      />

      <Tabs value={pestana} onChange={setPestana}>
        <Tabs.List>
          <Tabs.Tab value="atenciones" leftSection={<IconNotes size={16} />}>
            Atenciones
          </Tabs.Tab>
          <Tabs.Tab value="odontograma" leftSection={<IconDental size={16} />}>
            Odontograma
          </Tabs.Tab>
        </Tabs.List>

        <Tabs.Panel value="atenciones" pt="lg">
          <Paper withBorder p="lg" shadow="xs">
            {atenciones.cargando && atenciones.atenciones.length === 0 ? (
              <EstadoCargando filas={5} />
            ) : atenciones.error ? (
              <Alert color="red" variant="light">
                {atenciones.error}
              </Alert>
            ) : atenciones.atenciones.length === 0 ? (
              <EstadoVacio
                icono={<IconNotes size={24} stroke={1.6} />}
                mensaje="Todavía no hay atenciones registradas."
                descripcion="Después de cada consulta vas a ver acá lo que se realizó."
              />
            ) : (
              <Stack>
                {cambios.error && (
                  <Alert color="yellow" variant="light">
                    No se pudieron cargar los cambios del odontograma: {cambios.error}
                  </Alert>
                )}
                <LineaAtenciones
                  atenciones={atenciones.atenciones}
                  accion={(a) => (
                    <Button
                      size="xs"
                      variant="subtle"
                      leftSection={<IconDental size={14} />}
                      onClick={() => verComoEstaba(fechaLocalDeUtc(a.fechaCreacion))}
                    >
                      Ver odontograma de ese día
                    </Button>
                  )}
                  detalle={(a) => <CambiosOdontograma cambios={cambiosDe.get(a.id) ?? []} />}
                />
              </Stack>
            )}
          </Paper>
        </Tabs.Panel>

        <Tabs.Panel value="odontograma" pt="lg">
          <Paper withBorder p="lg" shadow="xs">
            <Stack>
              <Group justify="space-between" align="flex-end" wrap="wrap">
                <SegmentedControl
                  value={tipo}
                  onChange={(v) => setTipo(v as TipoOdontogramaApi)}
                  data={[
                    { label: 'Evolutivo', value: 'Evolutivo' },
                    { label: 'Inicial', value: 'Inicial' },
                  ]}
                />
                <Select
                  label="Ver como estaba"
                  leftSection={<IconCalendarEvent size={16} />}
                  w={280}
                  allowDeselect={false}
                  disabled={atenciones.cargando && fechas.length === 0}
                  value={fecha ?? ESTADO_ACTUAL}
                  onChange={(v) => setFecha(!v || v === ESTADO_ACTUAL ? null : v)}
                  data={[
                    { value: ESTADO_ACTUAL, label: 'Hoy (estado actual)' },
                    ...fechas.map((f) => ({
                      value: f.fecha,
                      label: `${formatearFechaCalendario(f.fecha)} · ${
                        f.cantidad === 1 ? '1 atención' : `${f.cantidad} atenciones`
                      }`,
                    })),
                  ]}
                />
              </Group>

              <Text size="sm" c="dimmed">
                El inicial muestra cómo llegaste a la clínica; el evolutivo, ese punto de partida
                con los tratamientos posteriores. Elegí una pieza para ver sus observaciones e
                historial.
              </Text>

              {fecha && (
                <Alert color="clinica" variant="light" icon={<IconCalendarEvent size={18} />}>
                  <Group justify="space-between" wrap="wrap" gap="xs">
                    <Text size="sm">
                      Estás viendo tu odontograma como quedó al final del{' '}
                      {formatearDiaCalendario(fecha).toLowerCase()}. Los cambios posteriores no
                      aparecen.
                    </Text>
                    <Button size="xs" variant="white" onClick={() => setFecha(null)}>
                      Ver el estado actual
                    </Button>
                  </Group>
                </Alert>
              )}

              {odontograma.cargando ? (
                <EstadoCargando filas={6} alto={28} />
              ) : odontograma.error ? (
                <Alert color="red" variant="light">
                  {odontograma.error}
                </Alert>
              ) : !odontograma.odontograma ? (
                <EstadoVacio
                  icono={<IconDental size={24} stroke={1.6} />}
                  mensaje={
                    tipo === 'Inicial'
                      ? 'Tu odontograma inicial todavía no se cargó.'
                      : 'Todavía no hay registros de evolución.'
                  }
                  descripcion={
                    tipo === 'Inicial'
                      ? 'Lo completa tu odontólogo durante la primera consulta.'
                      : 'La evolución se registra después de completar el odontograma inicial.'
                  }
                  accion={
                    tipo === 'Evolutivo' && (
                      <Button size="xs" variant="light" onClick={() => setTipo('Inicial')}>
                        Ver el odontograma inicial
                      </Button>
                    )
                  }
                />
              ) : fecha && marcas.length === 0 ? (
                <EstadoVacio
                  icono={<IconDental size={24} stroke={1.6} />}
                  mensaje="No había registros en este odontograma hasta ese día."
                  descripcion="Probá con otra fecha o con el otro odontograma."
                />
              ) : (
                <OdontogramaVisor
                  marcas={marcas}
                  soloLectura
                  piezaSeleccionada={pieza}
                  onSeleccionarPiezaChange={setPieza}
                  panelPieza={
                    <DetallePiezaPanel
                      pieza={pieza}
                      marcas={marcas.filter((m) => m.pieza === pieza)}
                      historial={historialHasta(historial.historial, fecha, fechaLocalDeUtc)}
                      cargandoHistorial={historial.cargando}
                      errorHistorial={historial.error}
                      notaHistorial={
                        fecha ? `Registros hasta el ${formatearFechaCalendario(fecha)}.` : undefined
                      }
                    />
                  }
                />
              )}
            </Stack>
          </Paper>
        </Tabs.Panel>
      </Tabs>
    </Stack>
  )
}
