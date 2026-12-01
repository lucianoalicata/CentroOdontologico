import {
  IconBuildingHospital,
  IconCalendarEvent,
  IconCalendarPlus,
  IconCalendarTime,
  IconCash,
  IconChartBar,
  IconClock,
  IconDoorEnter,
  IconFileInvoice,
  IconHeartbeat,
  IconHistory,
  IconHome,
  IconId,
  IconLayoutDashboard,
  IconList,
  IconUserCircle,
  IconUsers,
  IconWallet,
  type TablerIcon,
} from '@tabler/icons-react'
import type { Rol } from '../auth/tipos'
import { RUTAS } from '../routes/rutas'

export interface ItemMenu {
  etiqueta: string
  ruta: string
  icono: TablerIcon
}

// Cada módulo agrega acá sus pantallas, en la sección del rol que corresponda.
const MENU_POR_ROL: Record<Rol, ItemMenu[]> = {
  Odontologo: [
    { etiqueta: 'Inicio', ruta: RUTAS.inicioOdontologo, icono: IconHome },
    { etiqueta: 'Mi agenda', ruta: RUTAS.odontologo, icono: IconCalendarTime },
    { etiqueta: 'Turnos atendidos', ruta: RUTAS.historialTurnos, icono: IconHistory },
    { etiqueta: 'Pacientes', ruta: RUTAS.pacientes, icono: IconUsers },
    { etiqueta: 'Horarios', ruta: RUTAS.disponibilidad, icono: IconClock },
  ],
  Secretaria: [
    { etiqueta: 'Inicio', ruta: RUTAS.secretaria, icono: IconHome },
    { etiqueta: 'Agenda del día', ruta: RUTAS.agendaRecepcion, icono: IconCalendarEvent },
    { etiqueta: 'Turnos atendidos', ruta: RUTAS.historialTurnos, icono: IconHistory },
    { etiqueta: 'Pacientes', ruta: RUTAS.pacientes, icono: IconUsers },
    { etiqueta: 'Caja y saldos', ruta: RUTAS.caja, icono: IconCash },
    { etiqueta: 'Presentaciones', ruta: RUTAS.presentaciones, icono: IconFileInvoice },
    { etiqueta: 'Horarios', ruta: RUTAS.disponibilidad, icono: IconClock },
  ],
  Administrador: [
    { etiqueta: 'Administración', ruta: RUTAS.administrador, icono: IconLayoutDashboard },
    { etiqueta: 'Indicadores', ruta: RUTAS.adminIndicadores, icono: IconChartBar },
    { etiqueta: 'Personal', ruta: RUTAS.adminPersonal, icono: IconId },
    { etiqueta: 'Recepción', ruta: RUTAS.secretaria, icono: IconDoorEnter },
    { etiqueta: 'Prestaciones', ruta: RUTAS.prestaciones, icono: IconList },
    { etiqueta: 'Obras sociales', ruta: RUTAS.obrasSociales, icono: IconBuildingHospital },
    { etiqueta: 'Presentaciones', ruta: RUTAS.presentaciones, icono: IconFileInvoice },
    { etiqueta: 'Caja y saldos', ruta: RUTAS.caja, icono: IconCash },
    { etiqueta: 'Pacientes', ruta: RUTAS.pacientes, icono: IconUsers },
    { etiqueta: 'Turnos atendidos', ruta: RUTAS.historialTurnos, icono: IconHistory },
    { etiqueta: 'Horarios', ruta: RUTAS.disponibilidad, icono: IconClock },
  ],
  Paciente: [
    { etiqueta: 'Inicio', ruta: RUTAS.paciente, icono: IconHome },
    { etiqueta: 'Mis turnos', ruta: RUTAS.portalTurnos, icono: IconCalendarEvent },
    { etiqueta: 'Reservar turno', ruta: RUTAS.portalReservar, icono: IconCalendarPlus },
    { etiqueta: 'Mi salud bucal', ruta: RUTAS.portalSalud, icono: IconHeartbeat },
    { etiqueta: 'Cuenta y cobertura', ruta: RUTAS.portalCuenta, icono: IconWallet },
    { etiqueta: 'Mis datos', ruta: RUTAS.portalMisDatos, icono: IconUserCircle },
  ],
}

// El menú de un usuario une los de todos sus roles, sin repetir pantallas.
export function menuParaRoles(roles: Rol[]): ItemMenu[] {
  const items = roles.flatMap((rol) => MENU_POR_ROL[rol])
  return items.filter((item, i) => items.findIndex((otro) => otro.ruta === item.ruta) === i)
}

/** Opción activa: la de ruta más específica que coincide con la dirección actual. */
export function itemActivo(items: ItemMenu[], pathname: string): ItemMenu | undefined {
  return items
    .filter((item) => pathname === item.ruta || pathname.startsWith(`${item.ruta}/`))
    .sort((a, b) => b.ruta.length - a.ruta.length)[0]
}
