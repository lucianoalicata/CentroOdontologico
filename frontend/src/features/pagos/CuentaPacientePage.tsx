import { useState } from 'react'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { Link, useParams } from 'react-router-dom'
import { Anchor, Badge, Button, Group, Stack, Tabs, Text } from '@mantine/core'
import {
  IconArrowLeft,
  IconFileInvoice,
  IconPlus,
  IconReceipt2,
  IconShieldCheck,
} from '@tabler/icons-react'
import { useAfiliaciones } from '../../application/obrasSociales/useAfiliaciones'
import { usePaciente } from '../../application/pacientes/usePaciente'
import { useCuentaCorriente } from '../../application/pagos/useCuentaCorriente'
import { usePresupuestos } from '../../application/pagos/usePresupuestos'
import { useAuth } from '../../auth/useAuth'
import type { AtencionPendienteDto, CargoDto } from '../../domain/pagos/types'
import type { AfiliacionDto } from '../../domain/obrasSociales/types'
import { RUTAS, rutaImprimirComprobante, rutaImprimirPresupuesto } from '../../routes/rutas'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { ModalConfirmacion } from '../../ui/molecules/ModalConfirmacion/ModalConfirmacion'
import { AtencionesPendientes } from '../../ui/organisms/CuentaCorriente/AtencionesPendientes'
import { ListaCargos } from '../../ui/organisms/CuentaCorriente/ListaCargos'
import {
  ModalAnularCargo,
  ModalCargoManual,
  ModalFacturarAtencion,
  ModalFinanciar,
  ModalRegistrarPago,
} from '../../ui/organisms/CuentaCorriente/ModalesCobro'
import { ResumenCuenta } from '../../ui/organisms/CuentaCorriente/ResumenCuenta'
import { PanelAfiliaciones } from '../../ui/organisms/PanelAfiliaciones/PanelAfiliaciones'
import { PanelPresupuestos } from '../../ui/organisms/Presupuestos/PanelPresupuestos'

type Accion =
  | { tipo: 'facturar'; atencion: AtencionPendienteDto }
  | { tipo: 'pagar' | 'financiar' | 'anular'; cargo: CargoDto }
  | { tipo: 'manual' }
  | null

/** Page: cobertura, cuenta corriente y presupuestos de un paciente. */
export function CuentaPacientePage() {
  const { pacienteId: parametro } = useParams()
  const pacienteId = Number(parametro)
  if (!Number.isInteger(pacienteId) || pacienteId <= 0)
    return <EstadoVacio mensaje="El paciente indicado no es válido." />
  return <CuentaPacienteContenido pacienteId={pacienteId} />
}

export type SeccionCuenta = 'cuenta' | 'cobertura' | 'presupuestos'

interface ContenidoProps {
  pacienteId: number
  /** Secciones a mostrar; con una sola no se muestran pestañas internas. */
  secciones?: SeccionCuenta[]
  /** Dentro de la ficha del paciente: sin encabezado ni enlace de regreso. */
  embebido?: boolean
}

/** Cobertura, cuenta corriente y presupuestos; se usa en esta pantalla y en la ficha del paciente. */
export function CuentaPacienteContenido({
  pacienteId,
  secciones = ['cuenta', 'cobertura', 'presupuestos'],
  embebido = false,
}: ContenidoProps) {
  const { tieneRol } = useAuth()
  const puedeCobrar = tieneRol('Secretaria', 'Administrador')
  const esOdontologo = tieneRol('Odontologo')

  const { paciente } = usePaciente(pacienteId)
  const coberturas = useAfiliaciones(pacienteId)
  const cuenta = useCuentaCorriente(pacienteId)
  const presupuestos = usePresupuestos(pacienteId, cuenta.recargar)
  const [accion, setAccion] = useState<Accion>(null)
  const [afiliacionABaja, setAfiliacionABaja] = useState<AfiliacionDto | null>(null)
  const cerrar = () => setAccion(null)

  return (
    <Stack>
      {!embebido && (
        <>
          <Anchor component={Link} to={RUTAS.pacientes} size="sm">
            <Group gap={4}>
              <IconArrowLeft size={14} />
              Volver a pacientes
            </Group>
          </Anchor>

          <CabeceraPagina
            titulo={`Cuenta: ${paciente ? `${paciente.apellido}, ${paciente.nombre}` : `paciente #${pacienteId}`}`}
            descripcion={paciente ? `DNI ${paciente.dni}` : undefined}
          />
        </>
      )}
      <Tabs defaultValue={secciones[0]} keepMounted={false}>
        <Tabs.List display={secciones.length > 1 ? undefined : 'none'}>
          {secciones.includes('cuenta') && (
            <Tabs.Tab value="cuenta" leftSection={<IconReceipt2 size={16} />}>
              Cuenta corriente
              {cuenta.cuenta && cuenta.cuenta.saldo > 0 && (
                <Badge size="xs" color="red" ml={6}>
                  Debe
                </Badge>
              )}
            </Tabs.Tab>
          )}
          {secciones.includes('cobertura') && (
            <Tabs.Tab value="cobertura" leftSection={<IconShieldCheck size={16} />}>
              Cobertura
            </Tabs.Tab>
          )}
          {secciones.includes('presupuestos') && (
            <Tabs.Tab value="presupuestos" leftSection={<IconFileInvoice size={16} />}>
              Presupuestos
            </Tabs.Tab>
          )}
        </Tabs.List>

        <Tabs.Panel value="cuenta" pt={secciones.length > 1 ? 'md' : 0}>
          {cuenta.cargando && !cuenta.cuenta ? (
            <EstadoCargando filas={4} alto={28} />
          ) : cuenta.cuenta ? (
            <Stack>
              <ResumenCuenta cuenta={cuenta.cuenta} />
              <AtencionesPendientes
                atenciones={cuenta.pendientes}
                onFacturar={(a) => setAccion({ tipo: 'facturar', atencion: a })}
              />
              {puedeCobrar && (
                <Group justify="flex-end">
                  <Button
                    variant="light"
                    size="xs"
                    leftSection={<IconPlus size={14} />}
                    onClick={() => setAccion({ tipo: 'manual' })}
                  >
                    Cargo manual
                  </Button>
                </Group>
              )}
              <ListaCargos
                cargos={cuenta.cuenta.cargos}
                puedeCobrar={puedeCobrar}
                onPagar={(c) => setAccion({ tipo: 'pagar', cargo: c })}
                onFinanciar={(c) => setAccion({ tipo: 'financiar', cargo: c })}
                onAnular={(c) => setAccion({ tipo: 'anular', cargo: c })}
                urlComprobante={
                  puedeCobrar ? (pagoId) => rutaImprimirComprobante(pacienteId, pagoId) : undefined
                }
              />
              {!puedeCobrar && (
                <Text size="xs" c="dimmed">
                  Los pagos y las cuotas los registra la secretaría.
                </Text>
              )}
            </Stack>
          ) : null}
        </Tabs.Panel>

        <Tabs.Panel value="cobertura" pt={secciones.length > 1 ? 'md' : 0}>
          {coberturas.cargando ? (
            <EstadoCargando filas={4} alto={28} />
          ) : (
            <PanelAfiliaciones
              afiliaciones={coberturas.afiliaciones}
              disponibles={coberturas.disponibles}
              procesandoId={coberturas.procesandoId}
              onRegistrar={coberturas.registrar}
              onVerificar={(a) => void coberturas.verificar(a)}
              onDarDeBaja={setAfiliacionABaja}
            />
          )}
        </Tabs.Panel>

        <Tabs.Panel value="presupuestos" pt={secciones.length > 1 ? 'md' : 0}>
          {presupuestos.cargando ? (
            <EstadoCargando filas={4} alto={28} />
          ) : (
            <PanelPresupuestos
              presupuestos={presupuestos.presupuestos}
              afiliaciones={coberturas.afiliaciones}
              puedeCrear={esOdontologo}
              onCrear={presupuestos.crear}
              onAceptar={presupuestos.aceptar}
              onRechazar={presupuestos.rechazar}
              urlImprimir={(id) => rutaImprimirPresupuesto(pacienteId, id)}
            />
          )}
        </Tabs.Panel>
      </Tabs>

      <ModalConfirmacion
        abierto={afiliacionABaja !== null}
        titulo="Dar de baja la afiliación"
        mensaje={
          afiliacionABaja ? `¿Das de baja la afiliación a ${afiliacionABaja.obraSocialNombre}?` : ''
        }
        detalle="Los cargos ya generados con esa cobertura no cambian. Se puede volver a registrar más adelante."
        etiquetaConfirmar="Dar de baja"
        onConfirmar={() => {
          if (afiliacionABaja) void coberturas.darDeBaja(afiliacionABaja)
          setAfiliacionABaja(null)
        }}
        onCerrar={() => setAfiliacionABaja(null)}
      />

      {accion?.tipo === 'facturar' && (
        <ModalFacturarAtencion
          abierto
          onCerrar={cerrar}
          total={accion.atencion.total}
          afiliaciones={coberturas.afiliaciones}
          onConfirmar={(afiliacionId) =>
            cuenta.facturarAtencion(accion.atencion.entradaId, afiliacionId)
          }
        />
      )}
      {accion?.tipo === 'pagar' && (
        <ModalRegistrarPago
          abierto
          onCerrar={cerrar}
          saldo={accion.cargo.saldo}
          onConfirmar={(monto, medio) => cuenta.registrarPago(accion.cargo.id, monto, medio)}
        />
      )}
      {accion?.tipo === 'financiar' && (
        <ModalFinanciar
          abierto
          onCerrar={cerrar}
          monto={accion.cargo.montoPaciente}
          onConfirmar={(cantidad, vencimiento) =>
            cuenta.financiar(accion.cargo.id, cantidad, vencimiento)
          }
        />
      )}
      {accion?.tipo === 'anular' && (
        <ModalAnularCargo
          abierto
          onCerrar={cerrar}
          onConfirmar={(motivo) => cuenta.anular(accion.cargo.id, motivo)}
        />
      )}
      {accion?.tipo === 'manual' && (
        <ModalCargoManual abierto onCerrar={cerrar} onConfirmar={cuenta.crearManual} />
      )}
    </Stack>
  )
}
