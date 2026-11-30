import { useState } from 'react';
import {
  ActionIcon,
  Badge,
  Box,
  Button,
  Group,
  Paper,
  Select,
  Stack,
  Text,
  Textarea,
} from '@mantine/core';
import { IconPlus, IconTrash } from '@tabler/icons-react';
import { carasDePieza, nombreCara } from '../../../domain/odontograma/superficies';
import {
  COLOR_ETAPA,
  CONDICIONES_DENTALES,
  condicionPorId,
  LONGITUD_MAXIMA_OBSERVACIONES,
  type CaraDental,
  type CodigoCondicion,
  type EtapaPieza,
  type MarcaOdontograma,
} from '../../../domain/odontograma/types';

const ETAPAS: EtapaPieza[] = ['Existente', 'Planificado', 'Realizado'];

export interface PanelCondicionPiezaProps {
  piezaSeleccionada: number | null;
  caraSeleccionada: CaraDental | null;
  marcasPieza: MarcaOdontograma[];
  onSeleccionarCara: (cara: CaraDental | null) => void;
  onAgregarMarca: (nueva: MarcaOdontograma) => void;
  onQuitarMarca?: (marca: MarcaOdontograma) => void;
  /** Indica qué marcas se pueden quitar (por defecto, todas). */
  puedeQuitarMarca?: (marca: MarcaOdontograma) => boolean;
}

export function PanelCondicionPieza({
  piezaSeleccionada,
  caraSeleccionada,
  marcasPieza,
  onSeleccionarCara,
  onAgregarMarca,
  onQuitarMarca,
  puedeQuitarMarca = () => true,
}: PanelCondicionPiezaProps) {
  const [condicionId, setCondicionId] = useState<CodigoCondicion>('caries');
  const [etapa, setEtapa] = useState<EtapaPieza>('Existente');
  const [observaciones, setObservaciones] = useState('');

  const definicion = condicionPorId(condicionId);

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!piezaSeleccionada) return;

    // La cara elegida debe existir en la pieza (si se cambió de pieza, se descarta).
    const cara =
      definicion.porCara &&
      caraSeleccionada &&
      carasDePieza(piezaSeleccionada).includes(caraSeleccionada)
        ? caraSeleccionada
        : null;

    onAgregarMarca({
      id: `marca-${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
      pieza: piezaSeleccionada,
      cara,
      condicion: condicionId,
      etapa,
      observaciones: observaciones.trim() || undefined,
    });

    setObservaciones('');
  };

  return (
    <Paper withBorder p="md" radius="md">
      <Stack gap="sm">
        <Group justify="space-between">
          <Text fw={700} size="sm">
            Registro clínico de pieza
          </Text>
          {piezaSeleccionada ? (
            <Badge variant="filled" color="blue">
              Pieza FDI #{piezaSeleccionada}
              {caraSeleccionada ? ` · ${nombreCara(piezaSeleccionada, caraSeleccionada)}` : ''}
            </Badge>
          ) : (
            <Badge variant="light" color="gray">
              Sin pieza seleccionada
            </Badge>
          )}
        </Group>

        {!piezaSeleccionada ? (
          <Text size="xs" c="dimmed">
            Hacé clic en una pieza o cara del odontograma para cargar condición y observaciones.
          </Text>
        ) : (
          <form onSubmit={handleSubmit}>
            <Stack gap="xs">
              <Select
                label="Condición dental"
                data={CONDICIONES_DENTALES.map((c) => ({
                  value: c.id,
                  label: `${c.signo} · ${c.nombre} (${c.porCara ? 'Por cara' : 'Pieza completa'})`,
                }))}
                value={condicionId}
                onChange={(val) => {
                  if (!val) return;
                  const next = val as CodigoCondicion;
                  setCondicionId(next);
                  if (!condicionPorId(next).porCara) {
                    onSeleccionarCara(null);
                  }
                }}
              />

              {definicion.porCara && (
                <Select
                  label="Cara / superficie"
                  placeholder="Pieza completa (sin cara específica)"
                  clearable
                  data={carasDePieza(piezaSeleccionada).map((cara) => ({
                    value: cara,
                    label: nombreCara(piezaSeleccionada, cara),
                  }))}
                  value={caraSeleccionada}
                  onChange={(val) => onSeleccionarCara((val as CaraDental | null) ?? null)}
                />
              )}

              <Select
                label="Etapa"
                data={ETAPAS.map((item) => ({ value: item, label: item }))}
                value={etapa}
                onChange={(val) => {
                  if (val) setEtapa(val as EtapaPieza);
                }}
              />

              <Textarea
                label="Observaciones"
                placeholder="Ej. Caries oclusal profunda, sensibilidad al frío..."
                minRows={2}
                maxRows={4}
                maxLength={LONGITUD_MAXIMA_OBSERVACIONES}
                description={`${observaciones.length}/${LONGITUD_MAXIMA_OBSERVACIONES}`}
                value={observaciones}
                onChange={(e) => setObservaciones(e.currentTarget.value)}
              />

              <Button type="submit" leftSection={<IconPlus size={16} />} mt="xs">
                Registrar condición
              </Button>
            </Stack>
          </form>
        )}

        {piezaSeleccionada !== null && marcasPieza.length > 0 && (
          <Stack gap={6} pt="xs" style={{ borderTop: '1px solid var(--mantine-color-gray-3)' }}>
            <Text size="xs" fw={700} c="dimmed" tt="uppercase">
              Marcas en pieza #{piezaSeleccionada}
            </Text>
            {marcasPieza.map((marca, idx) => {
              const def = condicionPorId(marca.condicion);
              return (
                <Group key={marca.id ?? idx} justify="space-between" wrap="nowrap">
                  <Group gap="xs" wrap="nowrap">
                    <Box
                      w={10}
                      h={10}
                      style={{
                        borderRadius: '50%',
                        backgroundColor: def.color,
                        flexShrink: 0,
                      }}
                    />
                    <Stack gap={0}>
                      <Group gap={6}>
                        <Text size="xs" fw={600}>
                          {def.nombre}
                          {marca.cara ? ` (${nombreCara(marca.pieza, marca.cara)})` : ''}
                        </Text>
                        <Badge
                          size="xs"
                          variant="light"
                          style={{ color: COLOR_ETAPA[marca.etapa] }}
                        >
                          {marca.etapa}
                        </Badge>
                      </Group>
                      {marca.observaciones && (
                        <Text size="xs" c="dimmed">
                          {marca.observaciones}
                        </Text>
                      )}
                    </Stack>
                  </Group>
                  {onQuitarMarca && puedeQuitarMarca(marca) && (
                    <ActionIcon
                      variant="subtle"
                      color="red"
                      size="sm"
                      aria-label="Quitar marca"
                      onClick={() => onQuitarMarca(marca)}
                    >
                      <IconTrash size={14} />
                    </ActionIcon>
                  )}
                </Group>
              );
            })}
          </Stack>
        )}
      </Stack>
    </Paper>
  );
}