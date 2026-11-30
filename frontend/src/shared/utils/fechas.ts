import dayjs from 'dayjs';
import utc from 'dayjs/plugin/utc';

dayjs.extend(utc);

type FechaEntrada = string | Date | null | undefined;

function parsearUtc(fechaUtc: FechaEntrada) {
  if (!fechaUtc) return null;
  const parsed = dayjs.utc(fechaUtc);
  return parsed.isValid() ? parsed.local() : null;
}

// Convierte una fecha UTC a formato local DD/MM/YYYY (ej. "25/11/2026").
export function formatearFecha(fechaUtc: FechaEntrada): string {
  return parsearUtc(fechaUtc)?.format('DD/MM/YYYY') ?? '-';
}

//Convierte una fecha y hora UTC a formato local DD/MM/YYYY HH:mm (ej. "25/11/2026 11:30").
export function formatearFechaHora(fechaUtc: FechaEntrada): string {
  return parsearUtc(fechaUtc)?.format('DD/MM/YYYY HH:mm') ?? '-';
}

//Extrae la hora local HH:mm de una marca temporal UTC (ej. "11:30").
export function formatearHora(fechaUtc: FechaEntrada): string {
  return parsearUtc(fechaUtc)?.format('HH:mm') ?? '-';
}

// Formatea una fecha de calendario sin hora (ej. nacimiento, "YYYY-MM-DD") como DD/MM/YYYY.
// No convierte zonas horarias: el día informado es el que se muestra.
export function formatearFechaCalendario(fecha: string | null | undefined): string {
  const coincidencia = fecha?.match(/^(\d{4})-(\d{2})-(\d{2})/);
  if (!coincidencia) return '-';
  const [, anio, mes, dia] = coincidencia;
  return dayjs(`${anio}-${mes}-${dia}`).isValid() ? `${dia}/${mes}/${anio}` : '-';
}

// Fecha local de hoy (o a unos días) como YYYY-MM-DD, para los campos de tipo fecha.
export function fechaLocalIso(diasDesdeHoy = 0, hoy: Date = new Date()): string {
  const fecha = new Date(hoy.getFullYear(), hoy.getMonth(), hoy.getDate() + diasDesdeHoy)
  const mes = String(fecha.getMonth() + 1).padStart(2, '0')
  const dia = String(fecha.getDate()).padStart(2, '0')
  return `${fecha.getFullYear()}-${mes}-${dia}`
}

// Edad en años cumplidos para una fecha de nacimiento YYYY-MM-DD (null si no es una fecha).
export function edadEnAnios(fechaNacimiento: string | null | undefined, hoy: Date = new Date()): number | null {
  const coincidencia = fechaNacimiento?.match(/^(\d{4})-(\d{2})-(\d{2})/)
  if (!coincidencia) return null
  const [anio, mes, dia] = coincidencia.slice(1).map(Number)
  const cumplioEsteAnio =
    hoy.getMonth() + 1 > mes || (hoy.getMonth() + 1 === mes && hoy.getDate() >= dia)
  const edad = hoy.getFullYear() - anio - (cumplioEsteAnio ? 0 : 1)
  return edad >= 0 ? edad : null
}

const DIA_LARGO = new Intl.DateTimeFormat('es-AR', { weekday: 'long', day: 'numeric', month: 'long' })
const DIA_CORTO = new Intl.DateTimeFormat('es-AR', { weekday: 'short', day: 'numeric', month: 'short' })

// Nombre del día de una fecha de calendario YYYY-MM-DD ("martes, 1 de diciembre" o "mar, 1 dic").
// Arma la fecha en hora local para que no se corra el día por la zona horaria.
export function formatearDiaCalendario(
  fecha: string | null | undefined,
  estilo: 'largo' | 'corto' = 'largo',
): string {
  const coincidencia = fecha?.match(/^(\d{4})-(\d{2})-(\d{2})/)
  if (!coincidencia) return '-'
  const [anio, mes, dia] = coincidencia.slice(1).map(Number)
  const local = new Date(anio, mes - 1, dia)
  const texto = (estilo === 'largo' ? DIA_LARGO : DIA_CORTO).format(local).replace(/\./g, '')
  return texto.charAt(0).toUpperCase() + texto.slice(1)
}

// Día local (YYYY-MM-DD) de una marca temporal UTC, por ejemplo para consultar el estado de ese día.
export function fechaLocalDeUtc(fechaUtc: FechaEntrada): string | null {
  return parsearUtc(fechaUtc)?.format('YYYY-MM-DD') ?? null
}
