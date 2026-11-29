import {
  condicionPorId,
  type MarcaOdontograma,
} from '../../../domain/odontograma/types';

export function SimbolosPiezaCompleta({
  marcas,
  w,
  d,
  rot = 0,
}: {
  marcas: MarcaOdontograma[];
  w: number;
  d: number;
  rot?: number;
}) {
  const completas = marcas.filter((m) => !m.cara);
  const siglas = completas.filter(
    (m) =>
      !['ausente', 'extraccion', 'corona', 'protesis_fija', 'protesis_removible'].includes(
        m.condicion,
      ),
  );
  const hw = w / 2;
  const hd = d / 2;

  return (
    <g pointerEvents="none">
      <g transform={`rotate(${rot})`}>
        {completas.map((m, i) => {
          const c = condicionPorId(m.condicion).color;
          switch (m.condicion) {
            case 'ausente':
              return (
                <g key={i} stroke={c} strokeWidth={3} strokeLinecap="round">
                  <line x1={-hw} y1={-hd} x2={hw} y2={hd} />
                  <line x1={hw} y1={-hd} x2={-hw} y2={hd} />
                </g>
              );
            case 'extraccion':
              return (
                <g key={i} stroke={c} strokeWidth={3} strokeLinecap="round">
                  <line x1={-hw - 3} y1={-d * 0.12} x2={hw + 3} y2={-d * 0.12} />
                  <line x1={-hw - 3} y1={d * 0.12} x2={hw + 3} y2={d * 0.12} />
                </g>
              );
            case 'corona':
              return (
                <ellipse
                  key={i}
                  rx={hw + 4}
                  ry={hd + 4}
                  fill="none"
                  stroke={c}
                  strokeWidth={3}
                />
              );
            case 'protesis_fija':
              return (
                <rect
                  key={i}
                  x={-hw - 4}
                  y={-hd - 4}
                  width={w + 8}
                  height={d + 8}
                  rx={2}
                  fill="none"
                  stroke={c}
                  strokeWidth={3}
                />
              );
            case 'protesis_removible':
              return (
                <path
                  key={i}
                  d={`M ${-hw - 4} ${hd + 2} V ${-hd - 4} H ${hw + 4} V ${hd + 2}`}
                  fill="none"
                  stroke={c}
                  strokeWidth={3}
                />
              );
            default:
              return null;
          }
        })}
      </g>
      {siglas.map((m, i) => {
        const def = condicionPorId(m.condicion);
        const y = (i - (siglas.length - 1) / 2) * 15;
        return (
          <g key={`s${i}`} transform={`translate(0 ${y})`}>
            <rect
              x={-13}
              y={-7.5}
              width={26}
              height={15}
              rx={7.5}
              fill="#ffffff"
              stroke={def.color}
              strokeWidth={1.5}
            />
            <text
              textAnchor="middle"
              dominantBaseline="central"
              fontSize={9}
              fontWeight={800}
              fill={def.color}
            >
              {def.signo}
            </text>
          </g>
        );
      })}
    </g>
  );
}