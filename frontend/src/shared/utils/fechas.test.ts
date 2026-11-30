import { describe, expect, it } from 'vitest';
import {
  edadEnAnios,
  fechaLocalIso,
  fechaLocalDeUtc,
  formatearDiaCalendario,
  formatearFecha,
  formatearFechaCalendario,
} from './fechas';

describe('formatearFechaCalendario', () => {
  it('formatearFechaCalendario_CuandoRecibeFechaSinHora_EntoncesNoCorreElDia', () => {
    expect(formatearFechaCalendario('2000-05-10')).toBe('10/05/2000');
  });

  it('formatearFechaCalendario_CuandoRecibeFechaConHora_EntoncesUsaSoloLaParteDeCalendario', () => {
    expect(formatearFechaCalendario('2000-05-10T00:00:00')).toBe('10/05/2000');
  });

  it('formatearFechaCalendario_CuandoRecibeVacioOInvalido_EntoncesDevuelveGuion', () => {
    expect(formatearFechaCalendario(null)).toBe('-');
    expect(formatearFechaCalendario(undefined)).toBe('-');
    expect(formatearFechaCalendario('no-es-fecha')).toBe('-');
  });
});

describe('formatearFecha', () => {
  it('formatearFecha_CuandoRecibeMarcaUtc_EntoncesLaMuestraEnHoraLocal', () => {
    // 02:00 UTC del 11/05 son las 23:00 del 10/05 en Argentina (UTC-3).
    expect(formatearFecha('2000-05-11T02:00:00Z')).toBe('10/05/2000');
  });
});

describe('fechaLocalIso', () => {
  it('fechaLocalIso_CuandoSumaDiasQueCruzanElMes_EntoncesDevuelveLaFechaLocal', () => {
    expect(fechaLocalIso(3, new Date(2026, 10, 29, 23, 30))).toBe('2026-12-02');
  });
});

describe('edadEnAnios', () => {
  const hoy = new Date(2026, 10, 30); // 30/11/2026

  it('edadEnAnios_CuandoYaCumplioEsteAnio_EntoncesCuentaElAnioActual', () => {
    expect(edadEnAnios('2020-11-30', hoy)).toBe(6);
    expect(edadEnAnios('1990-01-15', hoy)).toBe(36);
  });

  it('edadEnAnios_CuandoTodaviaNoCumplio_EntoncesRestaUnAnio', () => {
    expect(edadEnAnios('2020-12-01', hoy)).toBe(5);
  });

  it('edadEnAnios_CuandoLaFechaNoEsValida_EntoncesDevuelveNull', () => {
    expect(edadEnAnios(null, hoy)).toBeNull();
    expect(edadEnAnios('sin-fecha', hoy)).toBeNull();
    expect(edadEnAnios('2027-01-01', hoy)).toBeNull();
  });
});

describe('formatearDiaCalendario', () => {
  it('formatearDiaCalendario_CuandoRecibeUnaFecha_EntoncesNombraElDiaSinCorrerlo', () => {
    expect(formatearDiaCalendario('2026-12-01')).toBe('Martes, 1 de diciembre');
    expect(formatearDiaCalendario('2026-12-01', 'corto')).toMatch(/^Mar,? 1 dic$/);
  });

  it('formatearDiaCalendario_CuandoNoEsUnaFecha_EntoncesDevuelveGuion', () => {
    expect(formatearDiaCalendario(null)).toBe('-');
  });
});

describe('fechaLocalDeUtc', () => {
  it('fechaLocalDeUtc_CuandoEnUtcYaEsElDiaSiguiente_EntoncesDevuelveElDiaDeLaClinica', () => {
    // 02:30 UTC del 11/11 son las 23:30 del 10/11 en Argentina.
    expect(fechaLocalDeUtc('2026-11-11T02:30:00Z')).toBe('2026-11-10');
    expect(fechaLocalDeUtc(null)).toBeNull();
  });
});
