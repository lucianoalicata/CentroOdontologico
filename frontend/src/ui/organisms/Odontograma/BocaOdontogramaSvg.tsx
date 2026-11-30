import { useMemo, useState } from 'react';
import { nombreCara } from '../../../domain/odontograma/superficies';
import {
  condicionPorId,
  CUADRANTES_PERMANENTE,
  CUADRANTES_TEMPORAL,
  type CaraDental,
  type Denticion,
  type MarcaOdontograma,
  type TipoPieza,
} from '../../../domain/odontograma/types';
import {
  calcularArco,
  contornoPieza,
  fisuras,
  regionesCaras,
  VIEWBOX,
  type PiezaGeo,
} from './geometria';
import { SimbolosPiezaCompleta } from './SimboloPieza';

const COLOR_NUMERO_PIEZA: Record<TipoPieza, string> = {
  incisivo: '#1864ab',
  canino: '#2b8a3e',
  premolar: '#d9480f',
  molar: '#5f3dc4',
};

export interface BocaOdontogramaSvgProps {
  marcas: MarcaOdontograma[];
  denticion?: Denticion;
  piezaSeleccionada?: number | null;
  caraSeleccionada?: CaraDental | null;
  soloLectura?: boolean;
  modoCara?: boolean;
  onCaraClick?: (pieza: number, cara: CaraDental) => void;
  onPiezaClick?: (pieza: number) => void;
}

export function BocaOdontogramaSvg({
  marcas,
  denticion = 'permanente',
  piezaSeleccionada = null,
  caraSeleccionada = null,
  soloLectura = true,
  modoCara = false,
  onCaraClick,
  onPiezaClick,
}: BocaOdontogramaSvgProps) {
  const temporal = denticion === 'temporal';
  const arcos = useMemo(() => {
    const c = temporal ? CUADRANTES_TEMPORAL : CUADRANTES_PERMANENTE;
    return {
      sup: calcularArco(c.superiorDerecho, c.superiorIzquierdo, temporal, true),
      inf: calcularArco(c.inferiorDerecho, c.inferiorIzquierdo, temporal, false),
    };
  }, [temporal]);

  const [hover, setHover] = useState<number | null>(null);
  const q = temporal ? [5, 6, 8, 7] : [1, 2, 4, 3];

  return (
    <svg
      viewBox={`0 0 ${VIEWBOX.ancho} ${VIEWBOX.alto}`}
      style={{ width: '100%', height: 'auto', display: 'block', userSelect: 'none' }}
      role="img"
      aria-label={`Odontograma ${denticion}`}
    >
      <defs>
        <radialGradient id="g-esmalte" cx="40%" cy="35%" r="70%">
          <stop offset="0%" stopColor="#ffffff" />
          <stop offset="60%" stopColor="#f8f9fa" />
          <stop offset="100%" stopColor="#dee2e6" />
        </radialGradient>
        <radialGradient id="g-paladar" cx="50%" cy="40%" r="65%">
          <stop offset="0%" stopColor="#fff5f5" />
          <stop offset="100%" stopColor="#ffe3e3" />
        </radialGradient>
      </defs>

      <text x={16} y={24} fontSize={12} fontWeight={700} fill="#868e96" letterSpacing={2}>
        DERECHA
      </text>
      <text
        x={VIEWBOX.ancho - 16}
        y={24}
        textAnchor="end"
        fontSize={12}
        fontWeight={700}
        fill="#868e96"
        letterSpacing={2}
      >
        IZQUIERDA
      </text>
      <text
        x={VIEWBOX.ancho / 2}
        y={24}
        textAnchor="middle"
        fontSize={11}
        fontWeight={700}
        fill="#868e96"
        letterSpacing={3}
      >
        MAXILAR SUPERIOR
      </text>
      <text
        x={VIEWBOX.ancho / 2}
        y={VIEWBOX.alto - 12}
        textAnchor="middle"
        fontSize={11}
        fontWeight={700}
        fill="#868e96"
        letterSpacing={3}
      >
        MAXILAR INFERIOR
      </text>

      {[arcos.sup, arcos.inf].map((arco, i) => (
        <g key={i}>
          <path d={arco.pathInterior} fill="url(#g-paladar)" opacity={0.9} />
          <path
            d={arco.pathArco}
            fill="none"
            stroke="#ffc9c9"
            strokeWidth={arco.anchoEncia}
            strokeLinecap="round"
          />
          <path
            d={arco.pathArco}
            fill="none"
            stroke="#ffa8a8"
            strokeWidth={arco.anchoEncia - 18}
            strokeLinecap="round"
            opacity={0.35}
          />
        </g>
      ))}

      <line
        x1={VIEWBOX.medio}
        y1={40}
        x2={VIEWBOX.medio}
        y2={VIEWBOX.alto - 36}
        stroke="#adb5bd"
        strokeWidth={1.5}
      />
      <line
        x1={60}
        y1={VIEWBOX.separacion}
        x2={VIEWBOX.ancho - 60}
        y2={VIEWBOX.separacion}
        stroke="#adb5bd"
        strokeWidth={1.5}
      />

      {[
        { x: VIEWBOX.medio - 70, y: 270, n: q[0] },
        { x: VIEWBOX.medio + 70, y: 270, n: q[1] },
        { x: VIEWBOX.medio - 70, y: 610, n: q[2] },
        { x: VIEWBOX.medio + 70, y: 610, n: q[3] },
      ].map((c) => (
        <g key={c.n} fill="#868e96" textAnchor="middle">
          <text x={c.x} y={c.y} fontSize={12} fontWeight={600}>
            Cuadrante
          </text>
          <text x={c.x} y={c.y + 26} fontSize={24} fontWeight={700}>
            {c.n}
          </text>
        </g>
      ))}

      {[...arcos.sup.piezas, ...arcos.inf.piezas].map((p) => (
        <PiezaSvg
          key={p.pieza}
          geo={p}
          marcas={marcas}
          piezaSeleccionada={piezaSeleccionada}
          caraSeleccionada={piezaSeleccionada === p.pieza ? caraSeleccionada : null}
          soloLectura={soloLectura}
          modoCara={modoCara}
          onCaraClick={onCaraClick}
          onPiezaClick={onPiezaClick}
          hover={hover === p.pieza}
          setHover={setHover}
        />
      ))}
    </svg>
  );
}

function PiezaSvg({
  geo,
  marcas,
  piezaSeleccionada,
  caraSeleccionada,
  soloLectura,
  modoCara,
  onCaraClick,
  onPiezaClick,
  hover,
  setHover,
}: BocaOdontogramaSvgProps & {
  geo: PiezaGeo;
  hover: boolean;
  setHover: (n: number | null) => void;
}) {
  const propias = marcas.filter((m) => m.pieza === geo.pieza);
  const ausente = propias.some((m) => m.condicion === 'ausente');
  const contorno = contornoPieza(geo.tipo, geo.w, geo.d);
  const regiones = regionesCaras(geo);
  const seleccionada = piezaSeleccionada === geo.pieza;
  const clipId = `clip-pieza-${geo.pieza}`;
  const interactivo = Boolean(onCaraClick || onPiezaClick);

  return (
    <g>
      <g
        transform={`translate(${geo.cx} ${geo.cy})`}
        onMouseEnter={() => setHover(geo.pieza)}
        onMouseLeave={() => setHover(null)}
        style={{ cursor: interactivo ? 'pointer' : 'default' }}
      >
        <g transform={`rotate(${geo.rot})`}>
          <clipPath id={clipId}>
            <path d={contorno} />
          </clipPath>
          <path d={contorno} fill="#adb5bd" opacity={0.35} transform="translate(1.5 2.5)" />
          <path
            d={contorno}
            fill="url(#g-esmalte)"
            stroke={seleccionada || hover ? '#1971c2' : '#868e96'}
            strokeWidth={seleccionada ? 3 : hover ? 2.2 : 1.2}
            opacity={ausente ? 0.35 : 1}
            strokeDasharray={ausente ? '4 3' : undefined}
            onClick={() => (!modoCara || soloLectura) && onPiezaClick?.(geo.pieza)}
          />
          {!ausente && (
            <path
              d={fisuras(geo.tipo, geo.w, geo.d)}
              fill="none"
              stroke="#adb5bd"
              strokeWidth={1.3}
              strokeLinecap="round"
              pointerEvents="none"
            />
          )}
          <g clipPath={`url(#${clipId})`}>
            {regiones.map((r) => {
              const marca = propias.find((m) => m.cara === r.cara);
              const color = marca ? condicionPorId(marca.condicion).color : 'transparent';
              const caraActiva = caraSeleccionada === r.cara;
              return (
                <path
                  key={r.cara}
                  d={r.path}
                  fill={color}
                  fillOpacity={marca ? 0.85 : 0}
                  stroke={caraActiva ? '#1864ab' : hover ? '#1971c2' : '#ced4da'}
                  strokeOpacity={caraActiva ? 1 : 0.55}
                  strokeWidth={caraActiva ? 1.8 : 0.8}
                  pointerEvents="all"
                  onClick={() => {
                    onPiezaClick?.(geo.pieza);
                    if (onCaraClick) {
                      onCaraClick(geo.pieza, r.cara);
                    }
                  }}
                >
                  <title>{`Pieza ${geo.pieza} · cara ${nombreCara(geo.pieza, r.cara)}${marca ? ` · ${condicionPorId(marca.condicion).nombre}` : ''}`}</title>
                </path>
              );
            })}
          </g>
        </g>
        <SimbolosPiezaCompleta marcas={propias} w={geo.w} d={geo.d} rot={geo.rot} />
      </g>
      <text
        x={geo.etiqueta.x}
        y={geo.etiqueta.y}
        textAnchor="middle"
        dominantBaseline="central"
        fontSize={seleccionada ? 16 : 14}
        fontWeight={800}
        fill={seleccionada ? '#1971c2' : COLOR_NUMERO_PIEZA[geo.tipo]}
        style={{ cursor: interactivo ? 'pointer' : 'default' }}
        onClick={() => onPiezaClick?.(geo.pieza)}
      >
        {geo.pieza}
      </text>
    </g>
  );
}