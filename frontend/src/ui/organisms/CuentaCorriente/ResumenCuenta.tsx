import { Paper, SimpleGrid, Text } from '@mantine/core'
import type { CuentaCorrienteDto } from '../../../domain/pagos/types'
import { formatearPrecio } from '../../../shared/utils/moneda'

interface Props {
  cuenta: CuentaCorrienteDto
}

function Indicador({ titulo, valor, color }: { titulo: string; valor: string; color?: string }) {
  return (
    <Paper withBorder radius="md" p="md">
      <Text size="xs" c="dimmed" tt="uppercase" fw={600}>
        {titulo}
      </Text>
      <Text size="xl" fw={700} c={color}>
        {valor}
      </Text>
    </Paper>
  )
}

/** Organism: lo facturado al paciente, lo pagado, lo que debe y las cuotas vencidas. */
export function ResumenCuenta({ cuenta }: Props) {
  return (
    <SimpleGrid cols={{ base: 2, sm: 4 }}>
      <Indicador titulo="Facturado al paciente" valor={formatearPrecio(cuenta.totalFacturado)} />
      <Indicador titulo="Pagado" valor={formatearPrecio(cuenta.totalPagado)} color="teal" />
      <Indicador
        titulo="Saldo"
        valor={formatearPrecio(cuenta.saldo)}
        color={cuenta.saldo > 0 ? 'red' : 'teal'}
      />
      <Indicador
        titulo="Cuotas vencidas"
        valor={String(cuenta.cuotasVencidas)}
        color={cuenta.cuotasVencidas > 0 ? 'orange' : undefined}
      />
    </SimpleGrid>
  )
}
