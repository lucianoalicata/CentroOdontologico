import { useState } from 'react'
import {
  ActionIcon,
  Badge,
  Button,
  Checkbox,
  Group,
  Modal,
  NumberInput,
  Paper,
  Select,
  Stack,
  Table,
  Text,
  TextInput,
  Textarea,
} from '@mantine/core'
import { IconPlus, IconPrinter, IconTrash } from '@tabler/icons-react'
import { usePrestacionesActivas } from '../../../application/prestaciones/usePrestacionesActivas'
import type { AfiliacionDto } from '../../../domain/obrasSociales/types'
import type { ItemPresupuestoPedidoDto, PresupuestoDto } from '../../../domain/pagos/types'
import { fechaLocalIso, formatearFechaCalendario } from '../../../shared/utils/fechas'
import { formatearPrecio } from '../../../shared/utils/moneda'
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio'
import { SelectorCobertura } from '../CuentaCorriente/ModalesCobro'

interface Props {
  presupuestos: PresupuestoDto[]
  afiliaciones: AfiliacionDto[]
  puedeCrear: boolean
  onCrear: (items: ItemPresupuestoPedidoDto[], observaciones: string | null) => Promise<boolean>
  onAceptar: (
    id: number,
    afiliacionId: number | null,
    cuotas: number | null,
    primerVencimiento: string | null,
  ) => Promise<boolean>
  onRechazar: (id: number) => Promise<boolean>
  /** Dirección del presupuesto imprimible. */
  urlImprimir?: (presupuestoId: number) => string
}

const COLOR = { Pendiente: 'blue', Aceptado: 'teal', Rechazado: 'gray' } as const

/** Organism: presupuestos del paciente. El odontólogo los arma; el personal registra la respuesta. */
export function PanelPresupuestos({
  presupuestos,
  afiliaciones,
  puedeCrear,
  onCrear,
  onAceptar,
  onRechazar,
  urlImprimir,
}: Props) {
  const [nuevoAbierto, setNuevoAbierto] = useState(false)
  const [aceptando, setAceptando] = useState<PresupuestoDto | null>(null)

  return (
    <Stack>
      {puedeCrear && (
        <Group justify="flex-end">
          <Button leftSection={<IconPlus size={16} />} onClick={() => setNuevoAbierto(true)}>
            Nuevo presupuesto
          </Button>
        </Group>
      )}

      {presupuestos.length === 0 ? (
        <Paper withBorder radius="md">
          <EstadoVacio mensaje="El paciente no tiene presupuestos." />
        </Paper>
      ) : (
        presupuestos.map((p) => (
          <Paper key={p.id} withBorder radius="md" p="md">
            <Group justify="space-between" mb="xs">
              <div>
                <Text fw={600}>
                  Presupuesto N.º {p.id} · {formatearPrecio(p.total)}
                </Text>
                <Text size="xs" c="dimmed">
                  {formatearFechaCalendario(p.fecha)} · vence el{' '}
                  {formatearFechaCalendario(p.vencimiento)}
                  {p.observaciones ? ` · ${p.observaciones}` : ''}
                </Text>
              </div>
              <Group gap="xs">
                <Badge color={p.vencido ? 'orange' : COLOR[p.estado]} variant="light">
                  {p.vencido ? 'Vencido' : p.estado}
                </Badge>
                {urlImprimir && (
                  <Button
                    component="a"
                    href={urlImprimir(p.id)}
                    target="_blank"
                    rel="noopener"
                    size="xs"
                    variant="default"
                    leftSection={<IconPrinter size={14} />}
                  >
                    Imprimir
                  </Button>
                )}
                {p.estado === 'Pendiente' && !p.vencido && (
                  <>
                    <Button size="xs" onClick={() => setAceptando(p)}>
                      Aceptar
                    </Button>
                    <Button size="xs" variant="default" onClick={() => void onRechazar(p.id)}>
                      Rechazar
                    </Button>
                  </>
                )}
              </Group>
            </Group>
            <Text size="sm">
              {p.items
                .map(
                  (i) =>
                    `${i.codigo} ${i.titulo}${i.piezaDental ? ` (pieza ${i.piezaDental})` : ''}`,
                )
                .join(' · ')}
            </Text>
          </Paper>
        ))
      )}

      {nuevoAbierto && (
        <ModalNuevoPresupuesto onCerrar={() => setNuevoAbierto(false)} onCrear={onCrear} />
      )}
      {aceptando && (
        <ModalAceptarPresupuesto
          presupuesto={aceptando}
          afiliaciones={afiliaciones}
          onCerrar={() => setAceptando(null)}
          onAceptar={onAceptar}
        />
      )}
    </Stack>
  )
}

interface Linea extends ItemPresupuestoPedidoDto {
  clave: number
}

function ModalNuevoPresupuesto({
  onCerrar,
  onCrear,
}: {
  onCerrar: () => void
  onCrear: (items: ItemPresupuestoPedidoDto[], observaciones: string | null) => Promise<boolean>
}) {
  const { prestaciones } = usePrestacionesActivas(true)
  const [lineas, setLineas] = useState<Linea[]>([])
  const [seleccion, setSeleccion] = useState<string | null>(null)
  const [observaciones, setObservaciones] = useState('')
  const [guardando, setGuardando] = useState(false)

  const precio = (id: number) => prestaciones.find((p) => p.id === id)?.precioParticular ?? 0
  const total = lineas.reduce((suma, l) => suma + precio(l.prestacionId) * l.cantidad, 0)

  function agregar() {
    if (!seleccion) return
    setLineas((actual) => [
      ...actual,
      { clave: Date.now(), prestacionId: Number(seleccion), cantidad: 1, piezaDental: null },
    ])
    setSeleccion(null)
  }

  function cambiar(clave: number, cambios: Partial<Linea>) {
    setLineas((actual) => actual.map((l) => (l.clave === clave ? { ...l, ...cambios } : l)))
  }

  async function guardar() {
    setGuardando(true)
    const ok = await onCrear(
      lineas.map(({ prestacionId, cantidad, piezaDental }) => ({
        prestacionId,
        cantidad,
        piezaDental,
      })),
      observaciones.trim() || null,
    )
    setGuardando(false)
    if (ok) onCerrar()
  }

  return (
    <Modal opened onClose={onCerrar} title="Nuevo presupuesto" size="lg" centered>
      <Stack>
        <Group align="flex-end">
          <Select
            label="Prestación del catálogo"
            searchable
            data={prestaciones.map((p) => ({
              value: String(p.id),
              label: `${p.codigo} · ${p.titulo} · ${formatearPrecio(p.precioParticular)}`,
            }))}
            value={seleccion}
            onChange={setSeleccion}
            style={{ flex: 1 }}
          />
          <Button variant="light" onClick={agregar} disabled={!seleccion}>
            Agregar
          </Button>
        </Group>

        {lineas.length > 0 && (
          <Table>
            <Table.Tbody>
              {lineas.map((l) => {
                const p = prestaciones.find((x) => x.id === l.prestacionId)
                return (
                  <Table.Tr key={l.clave}>
                    <Table.Td>{p ? `${p.codigo} · ${p.titulo}` : l.prestacionId}</Table.Td>
                    <Table.Td w={90}>
                      <NumberInput
                        size="xs"
                        min={1}
                        max={99}
                        value={l.cantidad}
                        onChange={(v) => cambiar(l.clave, { cantidad: Number(v) || 1 })}
                      />
                    </Table.Td>
                    <Table.Td w={90}>
                      <TextInput
                        size="xs"
                        placeholder="Pieza"
                        value={l.piezaDental ?? ''}
                        onChange={(e) =>
                          cambiar(l.clave, { piezaDental: Number(e.currentTarget.value) || null })
                        }
                      />
                    </Table.Td>
                    <Table.Td ta="right">
                      {formatearPrecio(precio(l.prestacionId) * l.cantidad)}
                    </Table.Td>
                    <Table.Td w={40}>
                      <ActionIcon
                        variant="subtle"
                        color="red"
                        aria-label="Quitar"
                        onClick={() => setLineas((a) => a.filter((x) => x.clave !== l.clave))}
                      >
                        <IconTrash size={14} />
                      </ActionIcon>
                    </Table.Td>
                  </Table.Tr>
                )
              })}
            </Table.Tbody>
          </Table>
        )}

        <Textarea
          label="Observaciones"
          autosize
          minRows={2}
          maxLength={500}
          value={observaciones}
          onChange={(e) => setObservaciones(e.currentTarget.value)}
        />
        <Group justify="space-between">
          <Text fw={600}>Total {formatearPrecio(total)}</Text>
          <Group>
            <Button variant="default" onClick={onCerrar} disabled={guardando}>
              Cancelar
            </Button>
            <Button
              onClick={() => void guardar()}
              loading={guardando}
              disabled={lineas.length === 0}
            >
              Guardar presupuesto
            </Button>
          </Group>
        </Group>
        <Text size="xs" c="dimmed">
          Los precios se toman del catálogo y quedan fijos. El presupuesto vale 30 días.
        </Text>
      </Stack>
    </Modal>
  )
}

function ModalAceptarPresupuesto({
  presupuesto,
  afiliaciones,
  onCerrar,
  onAceptar,
}: {
  presupuesto: PresupuestoDto
  afiliaciones: AfiliacionDto[]
  onCerrar: () => void
  onAceptar: (
    id: number,
    afiliacionId: number | null,
    cuotas: number | null,
    primerVencimiento: string | null,
  ) => Promise<boolean>
}) {
  const [cobertura, setCobertura] = useState('')
  const [financiar, setFinanciar] = useState(false)
  const [cuotas, setCuotas] = useState<number | string>(3)
  const [vencimiento, setVencimiento] = useState(fechaLocalIso(30))
  const [enviando, setEnviando] = useState(false)

  async function aceptar() {
    setEnviando(true)
    const ok = await onAceptar(
      presupuesto.id,
      cobertura ? Number(cobertura) : null,
      financiar ? Number(cuotas) : null,
      financiar ? vencimiento : null,
    )
    setEnviando(false)
    if (ok) onCerrar()
  }

  return (
    <Modal opened onClose={onCerrar} title={`Aceptar presupuesto N.º ${presupuesto.id}`} centered>
      <Stack>
        <SelectorCobertura
          afiliaciones={afiliaciones}
          valor={cobertura}
          onCambiar={setCobertura}
          total={presupuesto.total}
        />
        <Checkbox
          label="Financiar en cuotas"
          checked={financiar}
          onChange={(e) => setFinanciar(e.currentTarget.checked)}
        />
        {financiar && (
          <Group grow>
            <NumberInput label="Cuotas" min={2} max={24} value={cuotas} onChange={setCuotas} />
            <TextInput
              label="Primer vencimiento"
              type="date"
              min={fechaLocalIso()}
              value={vencimiento}
              onChange={(e) => setVencimiento(e.currentTarget.value)}
            />
          </Group>
        )}
        <Group justify="flex-end">
          <Button variant="default" onClick={onCerrar} disabled={enviando}>
            Cancelar
          </Button>
          <Button onClick={() => void aceptar()} loading={enviando}>
            Aceptar y generar cargo
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}
