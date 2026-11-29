import { Container, Stack, Text, Title } from '@mantine/core';
import { MARCAS_ODONTOGRAMA_PRUEBA } from '../../domain/odontograma/datosPrueba';
import { OdontogramaVisor } from '../../ui/organisms/Odontograma/OdontogramaVisor';

export function OdontogramaDemoPage() {
  return (
    <Container size="md" py="md">
      <Stack gap="md">
        <div>
          <Title order={2}>Odontograma (vista previa)</Title>
          <Text size="sm" c="dimmed">
            32 piezas permanentes con 5 caras en SVG, colores por condición y datos de prueba.
          </Text>
        </div>

        <OdontogramaVisor marcas={MARCAS_ODONTOGRAMA_PRUEBA} />
      </Stack>
    </Container>
  );
}