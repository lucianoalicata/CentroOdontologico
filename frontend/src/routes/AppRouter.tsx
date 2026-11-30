import { lazy } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { LoginPage } from '../features/identidad/LoginPage'
import { RegistroPacientePage } from '../features/identidad/RegistroPacientePage'
import { LayoutPrincipal } from '../layouts/LayoutPrincipal'
import { NoEncontradoPage } from '../shared/pages/NoEncontradoPage'
import { PanelProvisorioPage } from '../shared/pages/PanelProvisorioPage'
import { ProhibidoPage } from '../shared/pages/ProhibidoPage'
import { Spinner } from '../ui/atoms/Spinner/Spinner'
import { RutaProtegida } from './RutaProtegida'
import { RUTAS, rutaInicial } from './rutas'

// Pantallas cargadas bajo demanda: cada rol descarga solo las que usa. El login, el layout
// y las páginas de error van en el paquete inicial porque se necesitan antes de cualquier ruta.
const PacientesPage = lazy(() =>
  import('../features/identidad/PacientesPage').then((m) => ({ default: m.PacientesPage })),
)
const HistoriaClinicaPage = lazy(() =>
  import('../features/historiaClinica/HistoriaClinicaPage').then((m) => ({
    default: m.HistoriaClinicaPage,
  })),
)
const PrestacionesPage = lazy(() =>
  import('../features/historiaClinica/PrestacionesPage').then((m) => ({
    default: m.PrestacionesPage,
  })),
)
const OdontogramaPacientePage = lazy(() =>
  import('../features/odontograma/OdontogramaPacientePage').then((m) => ({
    default: m.OdontogramaPacientePage,
  })),
)
const DisponibilidadPage = lazy(() =>
  import('../features/odontologos/DisponibilidadPage').then((m) => ({
    default: m.DisponibilidadPage,
  })),
)
const AgendaOdontologoPage = lazy(() =>
  import('../features/turnos/AgendaOdontologoPage').then((m) => ({
    default: m.AgendaOdontologoPage,
  })),
)
const AgendaRecepcionPage = lazy(() =>
  import('../features/turnos/AgendaRecepcionPage').then((m) => ({
    default: m.AgendaRecepcionPage,
  })),
)
const ObrasSocialesPage = lazy(() =>
  import('../features/obrasSociales/ObrasSocialesPage').then((m) => ({ default: m.ObrasSocialesPage })),
)
const PresentacionesPage = lazy(() =>
  import('../features/obrasSociales/PresentacionesPage').then((m) => ({ default: m.PresentacionesPage })),
)
const CuentaPacientePage = lazy(() =>
  import('../features/pagos/CuentaPacientePage').then((m) => ({ default: m.CuentaPacientePage })),
)
const AtencionPage = lazy(() =>
  import('../features/atencion/AtencionPage').then((m) => ({ default: m.AtencionPage })),
)

/** Redirige al usuario a su pantalla inicial según su sesión. */
function RedirigirSegunSesion() {
  const { usuario, cargando } = useAuth()

  if (cargando) return <Spinner />

  return <Navigate to={usuario ? rutaInicial(usuario.roles) : RUTAS.login} replace />
}

export function AppRouter() {
  return (
    <Routes>
      <Route path="/" element={<RedirigirSegunSesion />} />
      <Route path={RUTAS.login} element={<LoginPage />} />
      <Route path={RUTAS.registro} element={<RegistroPacientePage />} />

      {/* Zona autenticada: exige sesión y muestra el layout principal.
          Cada módulo agrega sus rutas dentro del bloque del rol que corresponda. */}
      <Route element={<RutaProtegida />}>
        <Route element={<LayoutPrincipal />}>
          <Route path={RUTAS.prohibido} element={<ProhibidoPage />} />

          <Route element={<RutaProtegida roles={['Administrador']} />}>
            <Route
              path={RUTAS.administrador}
              element={<PanelProvisorioPage titulo="Administración" />}
            />
            <Route path={RUTAS.prestaciones} element={<PrestacionesPage />} />
            <Route path={RUTAS.obrasSociales} element={<ObrasSocialesPage />} />
          </Route>

          <Route element={<RutaProtegida roles={['Secretaria']} />}>
            {/* La recepción trabaja sobre la agenda del día; se conserva la ruta anterior. */}
            <Route
              path={RUTAS.secretaria}
              element={<Navigate to={RUTAS.agendaRecepcion} replace />}
            />
            <Route path={RUTAS.agendaRecepcion} element={<AgendaRecepcionPage />} />
          </Route>

          <Route element={<RutaProtegida roles={['Odontologo']} />}>
            <Route path={RUTAS.odontologo} element={<AgendaOdontologoPage />} />
            <Route path={RUTAS.atencion} element={<AtencionPage />} />
          </Route>
          <Route element={<RutaProtegida roles={['Paciente']} />}>
            <Route
              path={RUTAS.paciente}
              element={<PanelProvisorioPage titulo="Portal del paciente" />}
            />
          </Route>

          {/* Cobros y presentaciones a obras sociales: secretaría y administrador */}
          <Route element={<RutaProtegida roles={['Secretaria', 'Administrador']} />}>
            <Route path={RUTAS.presentaciones} element={<PresentacionesPage />} />
          </Route>

          <Route element={<RutaProtegida roles={['Secretaria', 'Odontologo', 'Administrador']} />}>
            <Route path={RUTAS.pacientes} element={<PacientesPage />} />
            <Route path={RUTAS.cuentaPaciente} element={<CuentaPacientePage />} />
            <Route path={RUTAS.disponibilidad} element={<DisponibilidadPage />} />
          </Route>

          {/* La historia clínica y el odontograma son solo del odontólogo y el administrador (no de la secretaría) */}
          <Route element={<RutaProtegida roles={['Odontologo', 'Administrador']} />}>
            <Route path={RUTAS.historiaClinica} element={<HistoriaClinicaPage />} />
            <Route path={RUTAS.odontograma} element={<OdontogramaPacientePage />} />
          </Route>
        </Route>
      </Route>

      <Route path="*" element={<NoEncontradoPage />} />
    </Routes>
  )
}
