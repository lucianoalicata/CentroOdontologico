import { useState } from 'react'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { Badge, Button, Group, Paper, Select, Stack, Table, Text } from '@mantine/core'
import { IconRefresh } from '@tabler/icons-react'
import { usePresentaciones } from '../../application/obrasSociales/usePresentaciones'
import {
  ETIQUETA_ESTADO_PRESENTACION,
  nombrePeriodo,
  periodosRecientes,
} from '../../domain/obrasSociales/reglas'
import { formatearPrecio } from '../../shared/utils/moneda'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { useDatosClinica } from '../../application/clinica/useDatosClinica'
import { DetallePresentacion } from '../../ui/organisms/Presentaciones/DetallePresentacion'

/** Page: presentaciones mensuales a obras sociales (planilla para el Círculo o carga en portal). */
export function PresentacionesPage() {
  const clinica = useDatosClinica()
  const p = usePresentaciones()
  const periodos = periodosRecientes(new Date())
  const [obraSocialId, setObraSocialId] = useState<string | null>(null)
  const [periodo, setPeriodo] = useState(`${periodos[0].anio}-${periodos[0].mes}`)

  async function armar() {
    if (!obraSocialId) return
    const [anio, mes] = periodo.split('-').map(Number)
    await p.armar(Number(obraSocialId), anio, mes)
  }

  return (
    <Stack>
      <div>
        <Stack>
          <CabeceraPagina
            titulo="Presentaciones a obras sociales"
            descripcion="Reuní las prestaciones cubiertas del mes, presentalas y registrá qué aceptó o rechazó cada obra social."
          />

          <Paper withBorder radius="md" p="md">
            <Group align="flex-end" wrap="wrap">
              <Select
                label="Obra social"
                placeholder="Elegir"
                data={p.obrasSociales.map((o) => ({ value: String(o.id), label: o.nombre }))}
                value={obraSocialId}
                onChange={setObraSocialId}
                w={240}
              />
              <Select
                label="Mes"
                allowDeselect={false}
                data={periodos.map((x) => ({
                  value: `${x.anio}-${x.mes}`,
                  label: nombrePeriodo(x.anio, x.mes),
                }))}
                value={periodo}
                onChange={(v) => v && setPeriodo(v)}
                w={200}
              />
              <Button
                leftSection={<IconRefresh size={16} />}
                onClick={() => void armar()}
                disabled={!obraSocialId}
                loading={p.procesando}
              >
                Armar o actualizar
              </Button>
            </Group>
          </Paper>

          {p.cargando ? (
            <EstadoCargando filas={4} alto={28} />
          ) : p.presentaciones.length === 0 ? (
            <Paper withBorder radius="md">
              <EstadoVacio mensaje="Todavía no hay presentaciones." />
            </Paper>
          ) : (
            <Paper withBorder radius="md" p="md">
              <Table highlightOnHover verticalSpacing="xs">
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th>Obra social</Table.Th>
                    <Table.Th>Mes</Table.Th>
                    <Table.Th>Estado</Table.Th>
                    <Table.Th ta="right">Presentado</Table.Th>
                    <Table.Th ta="right">Aceptado</Table.Th>
                    <Table.Th ta="right">Rechazado</Table.Th>
                    <Table.Th ta="right">Sin resultado</Table.Th>
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {p.presentaciones.map((x) => {
                    const estado = ETIQUETA_ESTADO_PRESENTACION[x.estado]
                    return (
                      <Table.Tr
                        key={x.id}
                        style={{ cursor: 'pointer' }}
                        bg={p.seleccionada?.id === x.id ? 'blue.0' : undefined}
                        onClick={() => p.seleccionar(x)}
                      >
                        <Table.Td fw={500}>{x.obraSocialNombre}</Table.Td>
                        <Table.Td>{nombrePeriodo(x.anio, x.mes)}</Table.Td>
                        <Table.Td>
                          <Badge color={estado.color} variant="light">
                            {estado.etiqueta}
                          </Badge>
                        </Table.Td>
                        <Table.Td ta="right">{formatearPrecio(x.totalPresentado)}</Table.Td>
                        <Table.Td ta="right">{formatearPrecio(x.totalAceptado)}</Table.Td>
                        <Table.Td ta="right">{formatearPrecio(x.totalRechazado)}</Table.Td>
                        <Table.Td ta="right">{x.pendientes}</Table.Td>
                      </Table.Tr>
                    )
                  })}
                </Table.Tbody>
              </Table>
              <Text size="xs" c="dimmed" mt="xs">
                Elegí una presentación para ver sus prestaciones.
              </Text>
            </Paper>
          )}
        </Stack>
      </div>

      {p.seleccionada && (
        <DetallePresentacion
          presentacion={p.seleccionada}
          clinica={clinica}
          procesando={p.procesando}
          onMarcarCargado={(item, codigo) => p.marcarCargado(p.seleccionada!.id, item, codigo)}
          onPresentar={() => p.presentar(p.seleccionada!.id)}
          onRegistrarResultado={(item, aceptado, motivo) =>
            p.registrarResultado(p.seleccionada!.id, item, aceptado, motivo)
          }
        />
      )}
    </Stack>
  )
}
