import { useState } from 'react'
import {
  Button,
  Group,
  Paper,
  SimpleGrid,
  Stack,
  Text,
  ThemeIcon,
  UnstyledButton,
} from '@mantine/core'
import {
  IconBell,
  IconBuildingStore,
  IconChartBar,
  IconBuildingHospital,
  IconClock,
  IconFileInvoice,
  IconId,
  IconList,
  IconUsers,
  type TablerIcon,
} from '@tabler/icons-react'
import { Link } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'
import { notificacionesRepository } from '../../infrastructure/notificaciones/notificacionesRepository'
import { RUTAS } from '../../routes/rutas'
import { avisarError, avisarExito } from '../../shared/utils/avisos'
import { formatearFechaCalendario } from '../../shared/utils/fechas'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { TarjetaSeccion } from '../../ui/molecules/TarjetaSeccion/TarjetaSeccion'

const ACCESOS: { titulo: string; descripcion: string; ruta: string; icono: TablerIcon }[] = [
  {
    titulo: 'Indicadores del mes',
    descripcion: 'Atendidos, ausentismo, facturado y cobrado',
    ruta: RUTAS.adminIndicadores,
    icono: IconChartBar,
  },
  {
    titulo: 'Personal',
    descripcion: 'Altas, bajas y contraseñas del equipo',
    ruta: RUTAS.adminPersonal,
    icono: IconId,
  },
  {
    titulo: 'Datos de la clínica',
    descripcion: 'Nombre, contacto y CUIT para documentos',
    ruta: RUTAS.adminClinica,
    icono: IconBuildingStore,
  },
  {
    titulo: 'Prestaciones',
    descripcion: 'Catálogo de prácticas y precios',
    ruta: RUTAS.prestaciones,
    icono: IconList,
  },
  {
    titulo: 'Obras sociales',
    descripcion: 'Convenios y modalidad de presentación',
    ruta: RUTAS.obrasSociales,
    icono: IconBuildingHospital,
  },
  {
    titulo: 'Presentaciones',
    descripcion: 'Planillas y cargas mensuales',
    ruta: RUTAS.presentaciones,
    icono: IconFileInvoice,
  },
  {
    titulo: 'Pacientes',
    descripcion: 'Padrón, altas y reactivaciones',
    ruta: RUTAS.pacientes,
    icono: IconUsers,
  },
  {
    titulo: 'Horarios',
    descripcion: 'Disponibilidad de los profesionales',
    ruta: RUTAS.disponibilidad,
    icono: IconClock,
  },
]

/** Page: inicio del administrador con los accesos a la configuración y los recordatorios. */
export function AdministracionPage() {
  const { usuario } = useAuth()
  const [enviando, setEnviando] = useState(false)

  async function enviarRecordatorios() {
    setEnviando(true)
    try {
      const r = await notificacionesRepository.enviarRecordatorios()
      avisarExito(
        `${r.enviados} de ${r.turnos} turno(s) del ${formatearFechaCalendario(r.fecha)}` +
          (r.sinContacto > 0 ? `; ${r.sinContacto} sin datos de contacto.` : '.'),
        'Recordatorios enviados',
      )
    } catch (err) {
      avisarError(err)
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Administración"
        descripcion={`Hola, ${usuario?.nombre ?? ''}. Desde acá configurás el funcionamiento de la clínica.`}
      />

      <SimpleGrid cols={{ base: 1, sm: 2, lg: 3 }} spacing="md">
        {ACCESOS.map(({ titulo, descripcion, ruta, icono: Icono }) => (
          <UnstyledButton key={ruta} component={Link} to={ruta}>
            <Paper withBorder p="lg" shadow="xs" h="100%">
              <Group wrap="nowrap">
                <ThemeIcon variant="light" size={42} radius="md">
                  <Icono size={22} stroke={1.6} />
                </ThemeIcon>
                <div>
                  <Text fw={600}>{titulo}</Text>
                  <Text size="sm" c="dimmed">
                    {descripcion}
                  </Text>
                </div>
              </Group>
            </Paper>
          </UnstyledButton>
        ))}
      </SimpleGrid>

      <TarjetaSeccion
        titulo="Recordatorios de turno"
        descripcion="Avisa a los pacientes con turno mañana. Por ahora los mensajes quedan en el registro del servidor; el envío por email o WhatsApp se conecta más adelante."
        icono={<IconBell size={18} />}
      >
        <Group justify="flex-end">
          <Button
            variant="light"
            leftSection={<IconBell size={16} />}
            loading={enviando}
            onClick={() => void enviarRecordatorios()}
          >
            Enviar recordatorios de mañana
          </Button>
        </Group>
      </TarjetaSeccion>
    </Stack>
  )
}
