import { useState } from 'react'
import { Alert, Group, Paper, SegmentedControl, Stack, Tabs, Text } from '@mantine/core'
import { IconDental, IconNotes } from '@tabler/icons-react'
import {
  useAtencionesPaciente,
  useOdontogramaPaciente,
} from '../../application/portal/usePortalPaciente'
import type { TipoOdontogramaApi } from '../../domain/odontograma/types'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { LineaAtenciones } from '../../ui/organisms/LineaAtenciones/LineaAtenciones'
import { OdontogramaVisor } from '../../ui/organisms/Odontograma/OdontogramaVisor'

/** Page: atenciones anteriores y odontograma del paciente, en modo lectura. */
export function SaludBucalPage() {
  const atenciones = useAtencionesPaciente()
  const [tipo, setTipo] = useState<TipoOdontogramaApi>('Inicial')
  const odontograma = useOdontogramaPaciente(tipo)

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Mi salud bucal"
        descripcion="Tus atenciones en la clínica y el estado de tus piezas dentales."
      />

      <Tabs defaultValue="atenciones" keepMounted={false}>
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
              <LineaAtenciones atenciones={atenciones.atenciones} />
            )}
          </Paper>
        </Tabs.Panel>

        <Tabs.Panel value="odontograma" pt="lg">
          <Paper withBorder p="lg" shadow="xs">
            <Stack>
              <Group justify="space-between" wrap="wrap">
                <Text size="sm" c="dimmed" maw={560}>
                  El inicial muestra cómo llegaste a la clínica; el evolutivo, los tratamientos
                  posteriores.
                </Text>
                <SegmentedControl
                  value={tipo}
                  onChange={(v) => setTipo(v as TipoOdontogramaApi)}
                  data={[
                    { label: 'Inicial', value: 'Inicial' },
                    { label: 'Evolutivo', value: 'Evolutivo' },
                  ]}
                />
              </Group>
              {odontograma.cargando ? (
                <EstadoCargando filas={6} alto={28} />
              ) : odontograma.error ? (
                <Alert color="red" variant="light">
                  {odontograma.error}
                </Alert>
              ) : !odontograma.odontograma ? (
                <EstadoVacio
                  icono={<IconDental size={24} stroke={1.6} />}
                  mensaje={`Tu odontograma ${tipo === 'Inicial' ? 'inicial' : 'evolutivo'} todavía no se cargó.`}
                  descripcion="Lo completa tu odontólogo durante la consulta."
                />
              ) : (
                <OdontogramaVisor marcas={odontograma.odontograma.marcas} soloLectura />
              )}
            </Stack>
          </Paper>
        </Tabs.Panel>
      </Tabs>
    </Stack>
  )
}
