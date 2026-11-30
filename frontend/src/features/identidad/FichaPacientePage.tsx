import { useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { Alert, Anchor, Button, Group, Paper, Stack, Tabs } from '@mantine/core'
import {
  IconArrowLeft,
  IconCalendarEvent,
  IconDental,
  IconEdit,
  IconFileInvoice,
  IconFileText,
  IconReceipt2,
  IconUser,
} from '@tabler/icons-react'
import { useFichaPaciente, useTurnosPaciente } from '../../application/pacientes/useFichaPaciente'
import { useAuth } from '../../auth/useAuth'
import {
  ETIQUETA_PESTANA,
  pestanaInicial,
  pestanasFicha,
  type PestanaFicha,
} from '../../domain/pacientes/ficha'
import { RUTAS } from '../../routes/rutas'
import { edadEnAnios } from '../../shared/utils/fechas'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { DatosPaciente } from '../../ui/organisms/DatosPaciente/DatosPaciente'
import { PacienteFormModal } from '../../ui/organisms/PacienteFormModal/PacienteFormModal'
import { TurnosPaciente } from '../../ui/organisms/TurnosPaciente/TurnosPaciente'
import { HistoriaClinicaContenido } from '../historiaClinica/HistoriaClinicaPage'
import { OdontogramaPanel } from '../odontograma/OdontogramaPanel'
import { CuentaPacienteContenido } from '../pagos/CuentaPacientePage'

const ICONO: Record<PestanaFicha, React.ReactNode> = {
  datos: <IconUser size={16} />,
  turnos: <IconCalendarEvent size={16} />,
  historia: <IconFileText size={16} />,
  odontograma: <IconDental size={16} />,
  cuenta: <IconReceipt2 size={16} />,
  presupuestos: <IconFileInvoice size={16} />,
}

/** Page: ficha unificada del paciente, con pestañas según el rol. */
export function FichaPacientePage() {
  const { pacienteId: parametro } = useParams()
  const pacienteId = Number(parametro)
  if (!Number.isInteger(pacienteId) || pacienteId <= 0)
    return <EstadoVacio mensaje="El paciente indicado no es válido." />
  return <FichaPaciente pacienteId={pacienteId} />
}

function TurnosDeLaFicha({ pacienteId }: { pacienteId: number }) {
  const { turnos, cargando, error } = useTurnosPaciente(pacienteId)
  if (cargando && turnos.length === 0) return <EstadoCargando filas={4} alto={28} />
  if (error)
    return (
      <Alert color="red" variant="light">
        {error}
      </Alert>
    )
  return <TurnosPaciente turnos={turnos} />
}

function FichaPaciente({ pacienteId }: { pacienteId: number }) {
  const { usuario } = useAuth()
  const permitidas = pestanasFicha(usuario?.roles ?? [])
  const [parametros, setParametros] = useSearchParams()
  const pestana = pestanaInicial(parametros.get('pestana'), permitidas)
  const { paciente, cargando, error, recargar } = useFichaPaciente(pacienteId)
  const [editando, setEditando] = useState(false)

  const volver = (
    <Anchor component={Link} to={RUTAS.pacientes} size="sm">
      <Group gap={4}>
        <IconArrowLeft size={14} />
        Volver a pacientes
      </Group>
    </Anchor>
  )

  if (cargando && !paciente) return <EstadoCargando filas={5} alto={24} />
  if (!paciente)
    return (
      <Stack>
        {volver}
        <EstadoVacio mensaje={error ?? 'No se encontró el paciente.'} />
      </Stack>
    )

  return (
    <Stack>
      {volver}
      <CabeceraPagina
        titulo={`${paciente.apellido}, ${paciente.nombre}`}
        descripcion={`DNI ${paciente.dni} · Tel. ${paciente.telefono}`}
      />

      <Tabs
        value={pestana}
        onChange={(valor) => setParametros(valor ? { pestana: valor } : {}, { replace: true })}
        keepMounted={false}
      >
        <Tabs.List>
          {permitidas.map((p) => (
            <Tabs.Tab key={p} value={p} leftSection={ICONO[p]}>
              {ETIQUETA_PESTANA[p]}
            </Tabs.Tab>
          ))}
        </Tabs.List>

        <Tabs.Panel value="datos" pt="lg">
          <Paper withBorder p="lg">
            <Stack>
              <Group justify="flex-end">
                <Button
                  size="xs"
                  variant="light"
                  leftSection={<IconEdit size={14} />}
                  onClick={() => setEditando(true)}
                >
                  Editar datos
                </Button>
              </Group>
              <DatosPaciente paciente={paciente} />
            </Stack>
          </Paper>
        </Tabs.Panel>

        <Tabs.Panel value="turnos" pt="lg">
          <Paper withBorder p="lg">
            <TurnosDeLaFicha pacienteId={pacienteId} />
          </Paper>
        </Tabs.Panel>

        {permitidas.includes('historia') && (
          <Tabs.Panel value="historia" pt="lg">
            <HistoriaClinicaContenido pacienteId={pacienteId} embebido />
          </Tabs.Panel>
        )}

        {permitidas.includes('odontograma') && (
          <Tabs.Panel value="odontograma" pt="lg">
            <OdontogramaPanel
              pacienteId={pacienteId}
              edadPaciente={edadEnAnios(paciente.fechaNacimiento)}
              titulo={null}
            />
          </Tabs.Panel>
        )}

        <Tabs.Panel value="cuenta" pt="lg">
          <CuentaPacienteContenido
            pacienteId={pacienteId}
            secciones={['cuenta', 'cobertura']}
            embebido
          />
        </Tabs.Panel>

        <Tabs.Panel value="presupuestos" pt="lg">
          <CuentaPacienteContenido pacienteId={pacienteId} secciones={['presupuestos']} embebido />
        </Tabs.Panel>
      </Tabs>

      <PacienteFormModal
        abierto={editando}
        onCerrar={() => setEditando(false)}
        onGuardado={recargar}
        pacienteEditar={paciente}
      />
    </Stack>
  )
}
