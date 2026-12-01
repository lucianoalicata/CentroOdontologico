import { useState } from 'react'
import { Alert, Paper, SimpleGrid, Stack, Table, Text, TextInput } from '@mantine/core'
import { IconCalendarCheck, IconCash, IconFileInvoice, IconUserOff } from '@tabler/icons-react'
import { useIndicadores } from '../../application/paneles/usePaneles'
import { leerPeriodo, periodoDe } from '../../domain/paneles/types'
import { ETIQUETA_MEDIO_PAGO } from '../../domain/pagos/reglas'
import { formatearPrecio } from '../../shared/utils/moneda'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { IndicadorPanel } from '../../ui/molecules/IndicadorPanel/IndicadorPanel'
import { TarjetaSeccion } from '../../ui/molecules/TarjetaSeccion/TarjetaSeccion'

/** Page: indicadores del mes (atendidos, ausentismo, facturado y cobrado). Solo administrador. */
export function IndicadoresPage() {
  const [periodo, setPeriodo] = useState(periodoDe())
  const { anio, mes } = leerPeriodo(periodo) ?? leerPeriodo(periodoDe())!
  const { indicadores, cargando, error } = useIndicadores(anio, mes)

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Indicadores del mes"
        descripcion="Turnos atendidos, ausentismo, facturación y cobranza."
        extra={
          <TextInput
            type="month"
            aria-label="Mes"
            max={periodoDe()}
            value={periodo}
            onChange={(e) => setPeriodo(e.currentTarget.value || periodoDe())}
          />
        }
      />

      {cargando && !indicadores ? (
        <EstadoCargando filas={5} alto={32} />
      ) : error ? (
        <Alert color="red" variant="light">
          {error}
        </Alert>
      ) : indicadores ? (
        <>
          <SimpleGrid cols={{ base: 1, sm: 2, lg: 4 }}>
            <IndicadorPanel
              etiqueta="Turnos atendidos"
              valor={indicadores.atendidos}
              detalle={`${indicadores.cancelados} cancelados`}
              icono={<IconCalendarCheck size={20} />}
            />
            <IndicadorPanel
              etiqueta="Ausentismo"
              valor={`${indicadores.porcentajeAusentismo}%`}
              detalle={`${indicadores.ausentes} ausentes`}
              icono={<IconUserOff size={20} />}
              color={indicadores.porcentajeAusentismo >= 15 ? 'red' : 'teal'}
            />
            <IndicadorPanel
              etiqueta="Facturado"
              valor={formatearPrecio(indicadores.facturado.total)}
              detalle={`Obras sociales ${formatearPrecio(indicadores.facturado.obrasSociales)}`}
              icono={<IconFileInvoice size={20} />}
              color="blue"
            />
            <IndicadorPanel
              etiqueta="Cobrado"
              valor={formatearPrecio(indicadores.cobrado)}
              detalle={`A cargo de pacientes ${formatearPrecio(indicadores.facturado.pacientes)}`}
              icono={<IconCash size={20} />}
              color="teal"
            />
          </SimpleGrid>

          <SimpleGrid cols={{ base: 1, lg: 2 }}>
            <TarjetaSeccion titulo="Por profesional" icono={<IconCalendarCheck size={18} />}>
              {indicadores.porProfesional.length === 0 ? (
                <EstadoVacio compacto mensaje="No hubo turnos en el mes." />
              ) : (
                <Table striped verticalSpacing="xs">
                  <Table.Thead>
                    <Table.Tr>
                      <Table.Th>Profesional</Table.Th>
                      <Table.Th ta="right">Atendidos</Table.Th>
                      <Table.Th ta="right">Ausentes</Table.Th>
                      <Table.Th ta="right">Ausentismo</Table.Th>
                    </Table.Tr>
                  </Table.Thead>
                  <Table.Tbody>
                    {indicadores.porProfesional.map((p) => (
                      <Table.Tr key={p.odontologoId}>
                        <Table.Td>{p.odontologo}</Table.Td>
                        <Table.Td ta="right">{p.atendidos}</Table.Td>
                        <Table.Td ta="right">{p.ausentes}</Table.Td>
                        <Table.Td ta="right">{p.porcentajeAusentismo}%</Table.Td>
                      </Table.Tr>
                    ))}
                  </Table.Tbody>
                </Table>
              )}
            </TarjetaSeccion>

            <TarjetaSeccion titulo="Cobrado por medio de pago" icono={<IconCash size={18} />}>
              {indicadores.cobradoPorMedio.length === 0 ? (
                <EstadoVacio compacto mensaje="No hubo cobros en el mes." />
              ) : (
                <Paper>
                  <Table verticalSpacing="xs">
                    <Table.Tbody>
                      {indicadores.cobradoPorMedio.map((m) => (
                        <Table.Tr key={m.medio}>
                          <Table.Td>{ETIQUETA_MEDIO_PAGO[m.medio]}</Table.Td>
                          <Table.Td ta="right">{m.cantidad} pagos</Table.Td>
                          <Table.Td ta="right">{formatearPrecio(m.total)}</Table.Td>
                        </Table.Tr>
                      ))}
                    </Table.Tbody>
                  </Table>
                </Paper>
              )}
              <Text size="xs" c="dimmed" mt="sm">
                Lo cobrado incluye pagos de cargos de meses anteriores; lo facturado son los cargos
                vigentes con fecha en el mes.
              </Text>
            </TarjetaSeccion>
          </SimpleGrid>
        </>
      ) : null}
    </Stack>
  )
}
