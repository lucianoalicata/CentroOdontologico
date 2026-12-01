import { lazy } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { LoginPage } from '../features/identidad/LoginPage'
import { RegistroPacientePage } from '../features/identidad/RegistroPacientePage'
import { LayoutDocumento } from '../layouts/LayoutDocumento'
import { LayoutPrincipal } from '../layouts/LayoutPrincipal'
import { NoEncontradoPage } from '../shared/pages/NoEncontradoPage'
import { ProhibidoPage } from '../shared/pages/ProhibidoPage'
import { Spinner } from '../ui/atoms/Spinner/Spinner'
import { RutaProtegida } from './RutaProtegida'
import { RUTAS, rutaInicial } from './rutas'

// Pantallas cargadas bajo demanda: cada rol descarga solo las que usa. El login, el layout
// y las páginas de error van en el paquete inicial porque se necesitan antes de cualquier ruta.
const PacientesPage = lazy(() =>
  import('../features/identidad/PacientesPage').then((m) => ({ default: m.PacientesPage })),
)
const FichaPacientePage = lazy(() =>
  import('../features/identidad/FichaPacientePage').then((m) => ({ default: m.FichaPacientePage })),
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
const AdministracionPage = lazy(() =>
  import('../features/administracion/AdministracionPage').then((m) => ({ default: m.AdministracionPage })),
)
const PersonalPage = lazy(() =>
  import('../features/administracion/PersonalPage').then((m) => ({ default: m.PersonalPage })),
)
const DatosClinicaPage = lazy(() =>
  import('../features/administracion/DatosClinicaPage').then((m) => ({ default: m.DatosClinicaPage })),
)
const IndicadoresPage = lazy(() =>
  import('../features/administracion/IndicadoresPage').then((m) => ({ default: m.IndicadoresPage })),
)
const PortalInicioPage = lazy(() =>
  import('../features/portal/PortalInicioPage').then((m) => ({ default: m.PortalInicioPage })),
)
const MisTurnosPage = lazy(() =>
  import('../features/portal/MisTurnosPage').then((m) => ({ default: m.MisTurnosPage })),
)
const ReservarTurnoPage = lazy(() =>
  import('../features/portal/ReservarTurnoPage').then((m) => ({ default: m.ReservarTurnoPage })),
)
const SaludBucalPage = lazy(() =>
  import('../features/portal/SaludBucalPage').then((m) => ({ default: m.SaludBucalPage })),
)
const CuentaCoberturaPage = lazy(() =>
  import('../features/portal/CuentaCoberturaPage').then((m) => ({ default: m.CuentaCoberturaPage })),
)
const MisDatosPage = lazy(() =>
  import('../features/portal/MisDatosPage').then((m) => ({ default: m.MisDatosPage })),
)
const HistorialTurnosPage = lazy(() =>
  import('../features/turnos/HistorialTurnosPage').then((m) => ({ default: m.HistorialTurnosPage })),
)
const CajaPage = lazy(() =>
  import('../features/caja/CajaPage').then((m) => ({ default: m.CajaPage })),
)
const InicioRecepcionPage = lazy(() =>
  import('../features/inicio/InicioRecepcionPage').then((m) => ({ default: m.InicioRecepcionPage })),
)
const InicioOdontologoPage = lazy(() =>
  import('../features/inicio/InicioOdontologoPage').then((m) => ({ default: m.InicioOdontologoPage })),
)
const AtencionPage = lazy(() =>
  import('../features/atencion/AtencionPage').then((m) => ({ default: m.AtencionPage })),
)

const documento = (nombre: keyof typeof import('../features/documentos/DocumentosPages')) =>
  lazy(() =>
    import('../features/documentos/DocumentosPages').then((m) => ({ default: m[nombre] })),
  )
const ComprobantePagoPage = documento('ComprobantePagoPage')
const PresupuestoImprimiblePage = documento('PresupuestoImprimiblePage')
const HistoriaClinicaImprimiblePage = documento('HistoriaClinicaImprimiblePage')
const MiHistoriaClinicaImprimiblePage = documento('MiHistoriaClinicaImprimiblePage')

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
        {/* Documentos imprimibles: sin el layout, para que la hoja salga limpia. */}
        <Route element={<LayoutDocumento />}>
          <Route element={<RutaProtegida roles={['Secretaria', 'Administrador']} />}>
            <Route path={RUTAS.imprimirComprobante} element={<ComprobantePagoPage />} />
          </Route>
          <Route element={<RutaProtegida roles={['Secretaria', 'Odontologo', 'Administrador']} />}>
            <Route path={RUTAS.imprimirPresupuesto} element={<PresupuestoImprimiblePage />} />
          </Route>
          <Route element={<RutaProtegida roles={['Odontologo', 'Administrador']} />}>
            <Route
              path={RUTAS.imprimirHistoriaClinica}
              element={<HistoriaClinicaImprimiblePage />}
            />
          </Route>
          <Route element={<RutaProtegida roles={['Paciente']} />}>
            <Route
              path={RUTAS.imprimirMiHistoriaClinica}
              element={<MiHistoriaClinicaImprimiblePage />}
            />
          </Route>
        </Route>

        <Route element={<LayoutPrincipal />}>
          <Route path={RUTAS.prohibido} element={<ProhibidoPage />} />

          <Route element={<RutaProtegida roles={['Administrador']} />}>
            <Route path={RUTAS.administrador} element={<AdministracionPage />} />
            <Route path={RUTAS.adminPersonal} element={<PersonalPage />} />
            <Route path={RUTAS.adminClinica} element={<DatosClinicaPage />} />
            <Route path={RUTAS.adminIndicadores} element={<IndicadoresPage />} />
            <Route path={RUTAS.prestaciones} element={<PrestacionesPage />} />
            <Route path={RUTAS.obrasSociales} element={<ObrasSocialesPage />} />
          </Route>

          <Route element={<RutaProtegida roles={['Secretaria']} />}>
            <Route path={RUTAS.agendaRecepcion} element={<AgendaRecepcionPage />} />
          </Route>

          <Route element={<RutaProtegida roles={['Odontologo']} />}>
            <Route path={RUTAS.odontologo} element={<AgendaOdontologoPage />} />
            <Route path={RUTAS.inicioOdontologo} element={<InicioOdontologoPage />} />
            <Route path={RUTAS.atencion} element={<AtencionPage />} />
          </Route>
          <Route element={<RutaProtegida roles={['Paciente']} />}>
            <Route path={RUTAS.paciente} element={<PortalInicioPage />} />
            <Route path={RUTAS.portalTurnos} element={<MisTurnosPage />} />
            <Route path={RUTAS.portalReservar} element={<ReservarTurnoPage />} />
            <Route path={RUTAS.portalSalud} element={<SaludBucalPage />} />
            <Route path={RUTAS.portalCuenta} element={<CuentaCoberturaPage />} />
            <Route path={RUTAS.portalMisDatos} element={<MisDatosPage />} />
          </Route>

          {/* Cobros y presentaciones a obras sociales: secretaría y administrador */}
          <Route element={<RutaProtegida roles={['Secretaria', 'Administrador']} />}>
            <Route path={RUTAS.secretaria} element={<InicioRecepcionPage />} />
            <Route path={RUTAS.presentaciones} element={<PresentacionesPage />} />
            <Route path={RUTAS.caja} element={<CajaPage />} />
          </Route>

          <Route element={<RutaProtegida roles={['Secretaria', 'Odontologo', 'Administrador']} />}>
            <Route path={RUTAS.pacientes} element={<PacientesPage />} />
            <Route path={RUTAS.fichaPaciente} element={<FichaPacientePage />} />
            <Route path={RUTAS.cuentaPaciente} element={<CuentaPacientePage />} />
            <Route path={RUTAS.disponibilidad} element={<DisponibilidadPage />} />
            <Route path={RUTAS.historialTurnos} element={<HistorialTurnosPage />} />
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
