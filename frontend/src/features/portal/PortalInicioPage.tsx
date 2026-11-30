import { Alert, Anchor, Badge, Button, Group, SimpleGrid, Stack, Text } from '@mantine/core'
import {
  IconCalendarPlus,
  IconCalendarTime,
  IconShieldCheck,
  IconWallet,
} from '@tabler/icons-react'
import { Link } from 'react-router-dom'
import { useInicioPortal } from '../../application/portal/usePortalPaciente'
import { useAuth } from '../../auth/useAuth'
import { ETIQUETA_VERIFICACION } from '../../domain/obrasSociales/reglas'
import { resumirCuenta, saludo, separarTurnos } from '../../domain/portal/reglas'
import { RUTAS } from '../../routes/rutas'
import { formatearFechaCalendario } from '../../shared/utils/fechas'
import { formatearPrecio } from '../../shared/utils/moneda'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { TarjetaSeccion } from '../../ui/molecules/TarjetaSeccion/TarjetaSeccion'

/** Page: inicio del portal del paciente con su próximo turno, su saldo y su cobertura. */
export function PortalInicioPage() {
  const { usuario } = useAuth()
  const { turnos, cuenta, cobertura } = useInicioPortal()

  const proximo = turnos.datos ? separarTurnos(turnos.datos).proximos[0] : undefined
  const resumen = cuenta.datos ? resumirCuenta(cuenta.datos.cuenta) : null

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo={`${saludo()}, ${usuario?.nombre ?? ''}`}
        descripcion="Este es el resumen de tu atención en la clínica."
        extra={
          <Button
            component={Link}
            to={RUTAS.portalReservar}
            leftSection={<IconCalendarPlus size={18} />}
          >
            Reservar turno
          </Button>
        }
      />

      <SimpleGrid cols={{ base: 1, md: 3 }} spacing="lg">
        <TarjetaSeccion
          titulo="Próximo turno"
          icono={<IconCalendarTime size={18} />}
          acciones={
            <Anchor component={Link} to={RUTAS.portalTurnos} size="sm">
              Ver todos
            </Anchor>
          }
        >
          {turnos.cargando ? (
            <EstadoCargando filas={2} />
          ) : turnos.error ? (
            <Alert color="red" variant="light">
              {turnos.error}
            </Alert>
          ) : proximo ? (
            <Stack gap={4}>
              <Text fw={600} size="lg">
                {formatearFechaCalendario(proximo.fecha)} ·{' '}
                {proximo.horaInicio ?? 'Por orden de llegada'}
              </Text>
              <Text size="sm" c="dimmed">
                {proximo.odontologo}
                {proximo.especialidad ? ` · ${proximo.especialidad}` : ''}
              </Text>
            </Stack>
          ) : (
            <EstadoVacio compacto mensaje="No tenés turnos reservados." />
          )}
        </TarjetaSeccion>

        <TarjetaSeccion
          titulo="Saldo pendiente"
          icono={<IconWallet size={18} />}
          acciones={
            <Anchor component={Link} to={RUTAS.portalCuenta} size="sm">
              Ver cuenta
            </Anchor>
          }
        >
          {cuenta.cargando ? (
            <EstadoCargando filas={2} />
          ) : cuenta.error ? (
            <Alert color="red" variant="light">
              {cuenta.error}
            </Alert>
          ) : cuenta.datos && resumen ? (
            <Stack gap={4}>
              <Text fw={700} size="xl" c={cuenta.datos.cuenta.saldo > 0 ? 'gray.9' : 'clinica.7'}>
                {formatearPrecio(cuenta.datos.cuenta.saldo)}
              </Text>
              <Text size="sm" c="dimmed">
                {resumen.proximaCuota
                  ? `Próxima cuota: ${formatearPrecio(resumen.proximaCuota.saldo)} el ${formatearFechaCalendario(resumen.proximaCuota.vencimiento)}`
                  : cuenta.datos.cuenta.saldo > 0
                    ? `${resumen.pendientes.length} cargo(s) con saldo`
                    : 'Estás al día.'}
              </Text>
            </Stack>
          ) : null}
        </TarjetaSeccion>

        <TarjetaSeccion
          titulo="Cobertura"
          icono={<IconShieldCheck size={18} />}
          acciones={
            <Anchor component={Link} to={RUTAS.portalCuenta} size="sm">
              Detalle
            </Anchor>
          }
        >
          {cobertura.cargando ? (
            <EstadoCargando filas={2} />
          ) : cobertura.error ? (
            <Alert color="red" variant="light">
              {cobertura.error}
            </Alert>
          ) : (cobertura.datos ?? []).length === 0 ? (
            <EstadoVacio
              compacto
              mensaje="Atención particular"
              descripcion="No tenés obras sociales cargadas."
            />
          ) : (
            <Stack gap="xs">
              {(cobertura.datos ?? []).map((a) => (
                <Group key={a.id} justify="space-between" wrap="nowrap">
                  <div>
                    <Text fw={600} size="sm">
                      {a.obraSocialNombre}
                    </Text>
                    <Text size="xs" c="dimmed">
                      Afiliado {a.numeroAfiliado}
                    </Text>
                  </div>
                  <Badge color={ETIQUETA_VERIFICACION[a.estadoVerificacion].color}>
                    {ETIQUETA_VERIFICACION[a.estadoVerificacion].etiqueta}
                  </Badge>
                </Group>
              ))}
            </Stack>
          )}
        </TarjetaSeccion>
      </SimpleGrid>
    </Stack>
  )
}
