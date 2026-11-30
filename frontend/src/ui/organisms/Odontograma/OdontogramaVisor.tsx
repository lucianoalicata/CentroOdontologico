import { useState, type ReactNode } from 'react';
import {
  Badge,
  Box,
  Group,
  Paper,
  SegmentedControl,
  SimpleGrid,
  Stack,
  Text,
} from '@mantine/core';
import { nombreCara } from '../../../domain/odontograma/superficies';
import {
  COLOR_ETAPA,
  condicionPorId,
  denticionSugerida,
  type CaraDental,
  type Denticion,
  type MarcaOdontograma,
} from '../../../domain/odontograma/types';
import { BocaOdontogramaSvg } from './BocaOdontogramaSvg';
import { LeyendaOdontograma } from './LeyendaOdontograma';
import { PanelCondicionPieza } from './PanelCondicionPieza';

export interface OdontogramaVisorProps {
  marcas?: MarcaOdontograma[];
  marcasIniciales?: MarcaOdontograma[];
  onChangeMarcas?: (marcas: MarcaOdontograma[]) => void;
  denticion?: Denticion;
  onDenticionChange?: (denticion: Denticion) => void;
  edadPaciente?: number | null;
  soloLectura?: boolean;
  modoCara?: boolean;
  piezaSeleccionada?: number | null;
  onSeleccionarPiezaChange?: (pieza: number | null) => void;
  onCaraClick?: (pieza: number, cara: CaraDental) => void;
  onPiezaClick?: (pieza: number) => void;
  /** Si se indica, quitar una marca lo resuelve quien usa el visor (por ejemplo, contra la API). */
  onQuitarMarca?: (marca: MarcaOdontograma) => void;
  puedeQuitarMarca?: (marca: MarcaOdontograma) => boolean;
  /**
   * En modo lectura, panel que reemplaza al resumen de la pieza seleccionada y se muestra al lado
   * del dibujo (por ejemplo, DetallePiezaPanel con observaciones e historial).
   */
  panelPieza?: ReactNode;
}

/** Piezas temporales: cuadrantes 5 a 8 en notación FDI. */
function esTemporal(pieza: number): boolean {
  return Math.floor(pieza / 10) >= 5;
}

export function OdontogramaVisor({
  marcas: marcasControladas,
  marcasIniciales = [],
  onChangeMarcas,
  denticion: denticionControlada,
  onDenticionChange,
  edadPaciente = null,
  soloLectura = true,
  modoCara = true,
  piezaSeleccionada: piezaControlada,
  onSeleccionarPiezaChange,
  onCaraClick,
  onPiezaClick,
  onQuitarMarca,
  puedeQuitarMarca,
  panelPieza,
}: OdontogramaVisorProps) {
  const sugerida = denticionSugerida(edadPaciente);
  const [denticionInterna, setDenticionInterna] = useState<Denticion>(
    sugerida === 'temporal' ? 'temporal' : 'permanente',
  );
  const [marcasInternas, setMarcasInternas] = useState<MarcaOdontograma[]>(marcasIniciales);
  const [piezaInterna, setPiezaInterna] = useState<number | null>(null);
  const [caraSeleccionada, setCaraSeleccionada] = useState<CaraDental | null>(null);

  const denticionActual = denticionControlada ?? denticionInterna;
  const marcasActuales = marcasControladas ?? marcasInternas;
  const piezaActual = piezaControlada !== undefined ? piezaControlada : piezaInterna;

  const cambiarDenticion = (siguiente: Denticion) => {
    if (!denticionControlada) {
      setDenticionInterna(siguiente);
    }
    onDenticionChange?.(siguiente);
  };

  const actualizarMarcas = (siguiente: MarcaOdontograma[]) => {
    if (!marcasControladas) {
      setMarcasInternas(siguiente);
    }
    onChangeMarcas?.(siguiente);
  };

  const seleccionarPieza = (pieza: number | null) => {
    if (piezaControlada === undefined) {
      setPiezaInterna(pieza);
    }
    onSeleccionarPiezaChange?.(pieza);
  };

  const handlePiezaClick = (pieza: number) => {
    seleccionarPieza(pieza);
    setCaraSeleccionada(null);
    onPiezaClick?.(pieza);
  };

  const handleCaraClick = (pieza: number, cara: CaraDental) => {
    seleccionarPieza(pieza);
    setCaraSeleccionada(cara);
    onCaraClick?.(pieza, cara);
  };

  const handleAgregarMarca = (nueva: MarcaOdontograma) => {
    if (soloLectura) return;
    actualizarMarcas([...marcasActuales, nueva]);
  };

  const handleQuitarMarca = (objetivo: MarcaOdontograma) => {
    if (soloLectura) return;
    if (onQuitarMarca) {
      onQuitarMarca(objetivo);
      return;
    }
    const filtradas = marcasActuales.filter((item) => {
      if (objetivo.id && item.id) return item.id !== objetivo.id;
      return item !== objetivo;
    });
    actualizarMarcas(filtradas);
  };

  const registrosTemporales = marcasActuales.filter((m) => esTemporal(m.pieza)).length;
  const registrosPermanentes = marcasActuales.length - registrosTemporales;
  const conConteo = (texto: string, cantidad: number) =>
    cantidad > 0 ? `${texto} · ${cantidad}` : texto;

  const marcasPiezaSeleccionada =
    piezaActual !== null ? marcasActuales.filter((m) => m.pieza === piezaActual) : [];

  return (
    <Stack gap="md">
      <Group justify="space-between" align="center" wrap="wrap">
        <Group gap="xs">
          <Text size="xs" fw={700} c="dimmed" tt="uppercase">
            Dentición
          </Text>
          {sugerida === 'mixta' && edadPaciente !== null && (
            <Badge size="xs" color="yellow" variant="light">
              Dentición mixta ({edadPaciente} años)
            </Badge>
          )}
        </Group>

        <SegmentedControl
          size="xs"
          value={denticionActual}
          onChange={(val) => cambiarDenticion(val as Denticion)}
          data={[
            { label: conConteo('Permanente (11–48)', registrosPermanentes), value: 'permanente' },
            { label: conConteo('Temporal (51–85)', registrosTemporales), value: 'temporal' },
          ]}
        />
      </Group>

      <SimpleGrid cols={{ base: 1, md: soloLectura && !panelPieza ? 1 : 2 }} spacing="md">
        <Paper withBorder p="md" radius="md" bg="gray.0">
          <Box maw={540} mx="auto">
            <BocaOdontogramaSvg
              marcas={marcasActuales}
              denticion={denticionActual}
              piezaSeleccionada={piezaActual}
              caraSeleccionada={caraSeleccionada}
              soloLectura={soloLectura}
              modoCara={modoCara}
              onCaraClick={handleCaraClick}
              onPiezaClick={handlePiezaClick}
            />
          </Box>
        </Paper>

        {soloLectura && panelPieza}

        {!soloLectura && (
          <PanelCondicionPieza
            piezaSeleccionada={piezaActual}
            caraSeleccionada={caraSeleccionada}
            marcasPieza={marcasPiezaSeleccionada}
            onSeleccionarCara={setCaraSeleccionada}
            onAgregarMarca={handleAgregarMarca}
            onQuitarMarca={handleQuitarMarca}
            puedeQuitarMarca={puedeQuitarMarca}
          />
        )}
      </SimpleGrid>

      {soloLectura && !panelPieza && piezaActual !== null && (
        <Paper withBorder p="sm" radius="md">
          <Group justify="space-between" mb={marcasPiezaSeleccionada.length > 0 ? 'xs' : 0}>
            <Text size="sm" fw={700}>
              Pieza FDI #{piezaActual}
            </Text>
            <Text size="xs" c="dimmed">
              {marcasPiezaSeleccionada.length} registro(s)
            </Text>
          </Group>
          {marcasPiezaSeleccionada.length === 0 ? (
            <Text size="xs" c="dimmed">
              Sin condiciones registradas en esta pieza.
            </Text>
          ) : (
            <Group gap="xs" wrap="wrap">
              {marcasPiezaSeleccionada.map((m, idx) => {
                const def = condicionPorId(m.condicion);
                return (
                  <Badge
                    key={m.id ?? `${m.pieza}-${idx}`}
                    size="sm"
                    variant="outline"
                    style={{ borderColor: def.color, color: def.color }}
                    rightSection={
                      <Box
                        w={7}
                        h={7}
                        style={{ borderRadius: '50%', backgroundColor: COLOR_ETAPA[m.etapa] }}
                      />
                    }
                  >
                    {def.nombre}
                    {m.cara ? ` (${nombreCara(m.pieza, m.cara)})` : ''} · {m.etapa}
                  </Badge>
                );
              })}
            </Group>
          )}
        </Paper>
      )}

      <LeyendaOdontograma />
    </Stack>
  );
}