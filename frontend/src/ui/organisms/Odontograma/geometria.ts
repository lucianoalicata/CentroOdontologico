import {
  esLadoDerecho,
  esSuperior,
  tipoPieza,
  type CaraDental,
  type TipoPieza,
} from '../../../domain/odontograma/types';

type P = { x: number; y: number };

const ANCHOS: Record<string, { w: number[]; d: number[] }> = {
  permSup: { w: [8.5, 6.6, 7.6, 7, 6.6, 10.2, 9.2, 8.6], d: [7, 6.4, 8, 9, 9, 11, 11, 10.4] },
  permInf: { w: [5.4, 5.9, 6.9, 7, 7.1, 11, 10.4, 10], d: [6, 6.2, 7.6, 7.6, 8, 10.4, 10, 9.6] },
  tempSup: { w: [6.5, 5.2, 7, 7.3, 9], d: [5, 5, 6.2, 8.2, 9.6] },
  tempInf: { w: [4.2, 4.6, 5.6, 7.8, 9.6], d: [4, 4.3, 5.3, 7.2, 8.6] },
};

interface Curva {
  p: [P, P, P, P];
  interior: P;
}

export const VIEWBOX = { ancho: 640, alto: 870, medio: 320, separacion: 435 };

const CURVAS: Record<string, Curva> = {
  permSup: { p: [{ x: 320, y: 112 }, { x: 412, y: 110 }, { x: 498, y: 188 }, { x: 516, y: 392 }], interior: { x: 320, y: 320 } },
  permInf: { p: [{ x: 320, y: 758 }, { x: 404, y: 760 }, { x: 488, y: 682 }, { x: 506, y: 478 }], interior: { x: 320, y: 550 } },
  tempSup: { p: [{ x: 320, y: 170 }, { x: 392, y: 168 }, { x: 458, y: 232 }, { x: 468, y: 382 }], interior: { x: 320, y: 340 } },
  tempInf: { p: [{ x: 320, y: 700 }, { x: 390, y: 702 }, { x: 452, y: 640 }, { x: 462, y: 488 }], interior: { x: 320, y: 530 } },
};

function bezier(p: [P, P, P, P], t: number): P {
  const u = 1 - t;
  return {
    x: u * u * u * p[0].x + 3 * u * u * t * p[1].x + 3 * u * t * t * p[2].x + t * t * t * p[3].x,
    y: u * u * u * p[0].y + 3 * u * u * t * p[1].y + 3 * u * t * t * p[2].y + t * t * t * p[3].y,
  };
}

function muestrear(p: [P, P, P, P], n = 400) {
  const pts: { pt: P; s: number }[] = [];
  let s = 0;
  let prev = bezier(p, 0);
  pts.push({ pt: prev, s: 0 });
  for (let i = 1; i <= n; i++) {
    const pt = bezier(p, i / n);
    s += Math.hypot(pt.x - prev.x, pt.y - prev.y);
    pts.push({ pt, s });
    prev = pt;
  }
  return pts;
}

function enLongitud(m: { pt: P; s: number }[], s: number) {
  let i = m.findIndex((x) => x.s >= s);
  if (i <= 0) i = 1;
  const a = m[i - 1];
  const b = m[i];
  const k = b.s === a.s ? 0 : (s - a.s) / (b.s - a.s);
  const pt = { x: a.pt.x + (b.pt.x - a.pt.x) * k, y: a.pt.y + (b.pt.y - a.pt.y) * k };
  const len = Math.hypot(b.pt.x - a.pt.x, b.pt.y - a.pt.y) || 1;
  return { pt, t: { x: (b.pt.x - a.pt.x) / len, y: (b.pt.y - a.pt.y) / len } };
}

export interface PiezaGeo {
  pieza: number;
  tipo: TipoPieza;
  cx: number;
  cy: number;
  w: number;
  d: number;
  rot: number;
  mesialSign: 1 | -1;
  etiqueta: P;
}

export interface ArcoGeo {
  piezas: PiezaGeo[];
  pathArco: string;
  pathInterior: string;
  anchoEncia: number;
}

function clave(temporal: boolean, superior: boolean) {
  return `${temporal ? 'temp' : 'perm'}${superior ? 'Sup' : 'Inf'}`;
}

export function calcularArco(
  piezasDerecha: readonly number[],
  piezasIzquierda: readonly number[],
  temporal: boolean,
  superior: boolean,
): ArcoGeo {
  const k = clave(temporal, superior);
  const curva = CURVAS[k];
  const dims = ANCHOS[k];
  const m = muestrear(curva.p);
  const L = m[m.length - 1].s;
  const gap = 0.35;
  const total = dims.w.reduce((a, b) => a + b, 0) + gap * dims.w.length;
  const escala = L / total;
  const maxDim = Math.max(...dims.d) * escala;

  const piezas: PiezaGeo[] = [];
  const colocar = (lista: readonly number[], espejo: boolean) => {
    const desdeMedio = [...lista].sort((a, b) => (a % 10) - (b % 10));
    let s = 0;
    desdeMedio.forEach((pieza, i) => {
      const w = dims.w[i] * escala;
      const d = dims.d[i] * escala;
      s += (gap * escala) / 2 + w / 2;
      const { pt, t } = enLongitud(m, s);
      s += w / 2 + (gap * escala) / 2;
      let x = pt.x;
      let tx = t.x;
      if (espejo) {
        x = 2 * VIEWBOX.medio - x;
        tx = -tx;
      }
      const ty = t.y;
      let n = { x: -ty, y: tx };
      const dx = x - curva.interior.x;
      const dy = pt.y - curva.interior.y;
      if (n.x * dx + n.y * dy < 0) n = { x: -n.x, y: -n.y };
      const theta = Math.atan2(n.x, -n.y);
      const localX = { x: Math.cos(theta), y: Math.sin(theta) };
      const haciaAfuera = localX.x * tx + localX.y * ty;
      piezas.push({
        pieza,
        tipo: tipoPieza(pieza),
        cx: x,
        cy: pt.y,
        w,
        d,
        rot: (theta * 180) / Math.PI,
        mesialSign: haciaAfuera > 0 ? -1 : 1,
        etiqueta: { x: x + n.x * (maxDim / 2 + 26), y: pt.y + n.y * (maxDim / 2 + 26) },
      });
    });
  };

  colocar(piezasIzquierda, false);
  colocar(piezasDerecha, true);

  const p = curva.p;
  const espejo = (q: P) => `${2 * VIEWBOX.medio - q.x} ${q.y}`;
  const pathArco = `M ${espejo(p[3])} C ${espejo(p[2])} ${espejo(p[1])} ${espejo(p[0])} C ${p[1].x} ${p[1].y} ${p[2].x} ${p[2].y} ${p[3].x} ${p[3].y}`;
  const desplazar = (q: P, f: number) => ({
    x: curva.interior.x + (q.x - curva.interior.x) * f,
    y: curva.interior.y + (q.y - curva.interior.y) * f,
  });
  const f = 0.86;
  const i0 = desplazar(p[0], f);
  const i1 = desplazar(p[1], f);
  const i2 = desplazar(p[2], f);
  const i3 = desplazar(p[3], f);
  const pathInterior = `M ${espejo(i3)} C ${espejo(i2)} ${espejo(i1)} ${espejo(i0)} C ${i1.x} ${i1.y} ${i2.x} ${i2.y} ${i3.x} ${i3.y} Z`;

  return { piezas, pathArco, pathInterior, anchoEncia: maxDim + 26 };
}

export function contornoPieza(tipo: TipoPieza, w: number, d: number): string {
  const hw = w / 2;
  const hd = d / 2;
  const rr = (r: number) =>
    `M ${-hw + r} ${-hd} H ${hw - r} Q ${hw} ${-hd} ${hw} ${-hd + r} V ${hd - r} Q ${hw} ${hd} ${hw - r} ${hd} H ${-hw + r} Q ${-hw} ${hd} ${-hw} ${hd - r} V ${-hd + r} Q ${-hw} ${-hd} ${-hw + r} ${-hd} Z`;
  switch (tipo) {
    case 'incisivo':
      return rr(Math.min(w, d) * 0.42);
    case 'canino':
      return `M 0 ${-hd} C ${w * 0.42} ${-hd} ${hw} ${-d * 0.12} ${hw} ${d * 0.12} C ${hw} ${d * 0.44} ${w * 0.26} ${hd} 0 ${hd} C ${-w * 0.26} ${hd} ${-hw} ${d * 0.44} ${-hw} ${d * 0.12} C ${-hw} ${-d * 0.12} ${-w * 0.42} ${-hd} 0 ${-hd} Z`;
    case 'premolar':
      return rr(Math.min(w, d) * 0.46);
    case 'molar':
    default: {
      const b = Math.min(w, d) * 0.06;
      return `M ${-hw * 0.7} ${-hd} Q ${-hw * 0.2} ${-hd - b} 0 ${-hd + b * 0.4} Q ${hw * 0.2} ${-hd - b} ${hw * 0.7} ${-hd} Q ${hw} ${-hd} ${hw} ${-hd * 0.6} Q ${hw + b} 0 ${hw} ${hd * 0.6} Q ${hw} ${hd} ${hw * 0.7} ${hd} Q ${hw * 0.2} ${hd + b} 0 ${hd - b * 0.4} Q ${-hw * 0.2} ${hd + b} ${-hw * 0.7} ${hd} Q ${-hw} ${hd} ${-hw} ${hd * 0.6} Q ${-hw - b} 0 ${-hw} ${-hd * 0.6} Q ${-hw} ${-hd} ${-hw * 0.7} ${-hd} Z`;
    }
  }
}

export function fisuras(tipo: TipoPieza, w: number, d: number): string {
  switch (tipo) {
    case 'molar':
      return `M ${-w * 0.3} ${-d * 0.16} L ${-w * 0.06} 0 L ${w * 0.06} 0 L ${w * 0.3} ${d * 0.16} M ${-w * 0.06} 0 L ${-w * 0.2} ${d * 0.26} M ${w * 0.06} 0 L ${w * 0.2} ${-d * 0.26}`;
    case 'premolar':
      return `M ${-w * 0.3} 0 Q 0 ${d * 0.1} ${w * 0.3} 0`;
    case 'canino':
      return `M 0 ${-d * 0.18} L 0 ${d * 0.16}`;
    default:
      return `M ${-w * 0.34} ${-d * 0.14} L ${w * 0.34} ${-d * 0.14}`;
  }
}

export function regionesCaras(p: {
  pieza: number;
  w: number;
  d: number;
  mesialSign: 1 | -1;
}): { cara: CaraDental; path: string }[] {
  const hw = p.w / 2;
  const hd = p.d / 2;
  const iw = p.w * 0.21;
  const id = p.d * 0.21;
  const arriba = `M ${-hw} ${-hd} L ${hw} ${-hd} L ${iw} ${-id} L ${-iw} ${-id} Z`;
  const abajo = `M ${-hw} ${hd} L ${hw} ${hd} L ${iw} ${id} L ${-iw} ${id} Z`;
  const derecha = `M ${hw} ${-hd} L ${hw} ${hd} L ${iw} ${id} L ${iw} ${-id} Z`;
  const izquierda = `M ${-hw} ${-hd} L ${-hw} ${hd} L ${-iw} ${id} L ${-iw} ${-id} Z`;
  const centro = `M ${-iw} ${-id} H ${iw} V ${id} H ${-iw} Z`;
  const interna: CaraDental = esSuperior(p.pieza) ? 'P' : 'L';
  return [
    { cara: 'V', path: arriba },
    { cara: interna, path: abajo },
    { cara: p.mesialSign === 1 ? 'M' : 'D', path: derecha },
    { cara: p.mesialSign === 1 ? 'D' : 'M', path: izquierda },
    { cara: 'O', path: centro },
  ];
}

export function carasFicha(pieza: number): {
  arriba: CaraDental;
  abajo: CaraDental;
  izquierda: CaraDental;
  derecha: CaraDental;
} {
  const sup = esSuperior(pieza);
  const der = esLadoDerecho(pieza);
  return {
    arriba: sup ? 'V' : 'L',
    abajo: sup ? 'P' : 'V',
    izquierda: der ? 'D' : 'M',
    derecha: der ? 'M' : 'D',
  };
}