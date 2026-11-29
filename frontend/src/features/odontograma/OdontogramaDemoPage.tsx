import { useState } from 'react';
import { Container, Group, SegmentedControl, Stack, Text, Title } from '@mantine/core';
import { MARCAS_ODONTOGRAMA_PRUEBA } from '../../domain/odontograma/datosPrueba';
import { OdontogramaVisor } from '../../ui/organisms/Odontograma/OdontogramaVisor';

export function OdontogramaDemoPage() {
  const [soloLectura, setSoloLectura] = useState(false);

  return (
    <Container size="lg" py="md">
      <Stack gap="md">
        <Group justify="space-between" align="flex-end" wrap="wrap">
          <div>
            <Title order={2}>Odontograma interactivo</Title>
            <Text size="sm" c="dimmed">
              Seleccioná una pieza o cara, cargá condición, etapa y observaciones, o alterná a solo lectura.
            </Text>
          </div>

          <SegmentedControl
            value={soloLectura ? 'lectura' : 'edicion'}
            onChange={(val) => setSoloLectura(val === 'lectura')}
            data={[
              { label: 'Modo edición', value: 'edicion' },
              { label: 'Solo lectura', value: 'lectura' },
            ]}
          />
        </Group>

        <OdontogramaVisor
          marcasIniciales={MARCAS_ODONTOGRAMA_PRUEBA}
          soloLectura={soloLectura}
        />
      </Stack>
    </Container>
  );
}