import { useState, type ReactNode } from 'react'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { Link, useNavigate, useParams } from 'react-router-dom'
import {
  Alert,
  Anchor,
  Badge,
  Button,
  Group,
  Modal,
  Paper,
  Stack,
  Tabs,
  Text,
  Title,
} from '@mantine/core'
import {
  IconArrowLeft,
  IconCheck,
  IconDental,
  IconFileText,
  IconHistory,
  IconNotes,
  IconPlus,
} from '@tabler/icons-react'
import { useAtencion } from '../../application/atencion/useAtencion'
import { useHistoriaClinica } from '../../application/historiaClinica/useHistoriaClinica'
import { horarioTexto } from '../../domain/turnos/reglas'
import type { EstadoTurno } from '../../domain/turnos/types'
import { RUTAS } from '../../routes/rutas'
import { EstadoTurnoBadge } from '../../ui/atoms/EstadoTurnoBadge/EstadoTurnoBadge'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { AlertasMedicasPanel } from '../../ui/organisms/AlertasMedicasPanel/AlertasMedicasPanel'
import { EvolucionHistoriaClinica } from '../../ui/organisms/EvolucionHistoriaClinica/EvolucionHistoriaClinica'
import { RegistrarEntradaModal } from '../../ui/organisms/RegistrarEntradaModal/RegistrarEntradaModal'
import { OdontogramaEnFechaModal } from '../../ui/organisms/Odontograma/OdontogramaEnFechaModal'
import type { EntradaHistoriaClinicaDto } from '../../domain/historiaClinica/types'
import { edadEnAnios, fechaLocalDeUtc } from '../../shared/utils/fechas'
import { OdontogramaPanel } from '../odontograma/OdontogramaPanel'

/**
 * Page: atención de un turno en curso. Reúne las alertas médicas, el registro de la
 * atención (entradas vinculadas al turno), el odontograma y la historia del paciente,
 * y permite finalizar el turno.
 */
export function AtencionPage() {
  const { turnoId: parametro } = useParams()
  const turnoId = Number(parametro)
  const navigate = useNavigate()
  const { item, cargando, error, finalizando, finalizar } = useAtencion(turnoId)

  const volver = (
    <Anchor component={Link} to={RUTAS.odontologo} size="sm">
      <Group gap={4}>
        <IconArrowLeft size={14} />
        Volver a mi agenda
      </Group>
    </Anchor>
  )

  if (cargando) {
    return <EstadoCargando filas={5} alto={24} />
  }

  if (error || !item) {
    return (
      <Stack>
        {volver}
        <Alert color="red" variant="light">
          {error ?? 'No se pudo cargar el turno.'}
        </Alert>
      </Stack>
    )
  }

  if (!item.turno.pacienteId) {
    return (
      <Stack>
        {volver}
        <Alert color="orange" variant="light">
          El turno no tiene una ficha de paciente vinculada. Vinculala desde la agenda para iniciar
          la atención.
        </Alert>
      </Stack>
    )
  }

  return (
    <AtencionDelPaciente
      volver={volver}
      turnoId={turnoId}
      pacienteId={item.turno.pacienteId}
      nombrePaciente={item.nombrePaciente}
      horario={horarioTexto(item.turno)}
      motivo={item.turno.motivo}
      estado={item.turno.estado}
      finalizando={finalizando}
      onFinalizar={async () => {
        if (await finalizar()) navigate(RUTAS.odontologo)
      }}
    />
  )
}

interface AtencionDelPacienteProps {
  volver: ReactNode
  turnoId: number
  pacienteId: number
  nombrePaciente: string
  horario: string
  motivo: string | null
  estado: EstadoTurno
  finalizando: boolean
  onFinalizar: () => Promise<void>
}

function AtencionDelPaciente({
  volver,
  turnoId,
  pacienteId,
  nombrePaciente,
  horario,
  motivo,
  estado,
  finalizando,
  onFinalizar,
}: AtencionDelPacienteProps) {
  const {
    paciente,
    historia,
    entradas,
    cargando,
    guardandoAlertas,
    guardarAlertas,
    nombreOdontologo,
    forzarRecarga,
  } = useHistoriaClinica(pacienteId)
  const [registrarAbierto, setRegistrarAbierto] = useState(false)
  const [confirmarAbierto, setConfirmarAbierto] = useState(false)
  const [corrigeEntrada, setCorrigeEntrada] = useState<EntradaHistoriaClinicaDto | null>(null)
  const [fechaOdontograma, setFechaOdontograma] = useState<string | null>(null)

  const enCurso = estado === 'EnCurso'
  // Entradas de esta atención: las vinculadas al turno (la evolución viene de la más reciente a la más antigua).
  const entradasDelTurno = entradas.filter((e) => e.turnoId === turnoId)
  const ultimaEntradaDelTurno = entradasDelTurno[0] ?? null
  // Atenciones anteriores: todo lo registrado fuera de este turno (incluidas las correcciones).
  const anteriores = entradas.filter((e) => e.turnoId !== turnoId)

  function solicitarFinalizar() {
    if (entradasDelTurno.length === 0) setConfirmarAbierto(true)
    else void onFinalizar()
  }

  // Solo la primera carga reemplaza la pantalla: las recargas (al registrar una entrada) conservan la pestaña.
  if (cargando && !historia) {
    return <EstadoCargando filas={5} alto={24} />
  }

  return (
    <Stack gap="md">
      {volver}

      <Group justify="space-between" align="flex-end" wrap="wrap">
        <div>
          <Group gap="xs">
            <Title order={2}>
              Atención: {paciente ? `${paciente.apellido}, ${paciente.nombre}` : nombrePaciente}
            </Title>
            <EstadoTurnoBadge estado={estado} />
          </Group>
          <Text size="sm" c="dimmed">
            {horario}
            {paciente ? ` · DNI ${paciente.dni}` : ''}
            {motivo ? ` · Motivo: ${motivo}` : ''}
          </Text>
        </div>

        {enCurso && (
          <Button
            color="green"
            leftSection={<IconCheck size={16} />}
            loading={finalizando}
            onClick={solicitarFinalizar}
          >
            Finalizar atención
          </Button>
        )}
      </Group>

      {!enCurso && (
        <Alert color="gray" variant="light">
          Este turno no está en curso. La atención se muestra en modo consulta.
        </Alert>
      )}

      {historia && (
        <AlertasMedicasPanel
          alertas={historia.alertasMedicas}
          puedeEditar={enCurso}
          guardando={guardandoAlertas}
          onGuardar={guardarAlertas}
        />
      )}

      <Tabs defaultValue="registro" keepMounted={false}>
        <Tabs.List>
          <Tabs.Tab value="registro" leftSection={<IconNotes size={16} />}>
            Registro de la atención
            {entradasDelTurno.length > 0 && (
              <Badge size="xs" ml={6} variant="filled">
                {entradasDelTurno.length}
              </Badge>
            )}
          </Tabs.Tab>
          <Tabs.Tab value="odontograma" leftSection={<IconDental size={16} />}>
            Odontograma
          </Tabs.Tab>
          <Tabs.Tab value="historia" leftSection={<IconFileText size={16} />}>
            Atenciones anteriores
            {anteriores.length > 0 && (
              <Badge size="xs" ml={6} variant="light">
                {anteriores.length}
              </Badge>
            )}
          </Tabs.Tab>
        </Tabs.List>

        <Tabs.Panel value="registro" pt="md">
          <Stack>
            <Group justify="space-between">
              <Text size="sm" c="dimmed">
                Prestaciones realizadas y comentarios de esta atención. Quedan en la historia
                clínica del paciente.
              </Text>
              {enCurso && (
                <Button
                  leftSection={<IconPlus size={16} />}
                  onClick={() => setRegistrarAbierto(true)}
                >
                  Registrar entrada
                </Button>
              )}
            </Group>
            {entradasDelTurno.length === 0 ? (
              <Paper withBorder radius="md">
                <EstadoVacio mensaje="Todavía no se registró ninguna entrada en esta atención." />
              </Paper>
            ) : (
              <EvolucionHistoriaClinica
                entradas={entradasDelTurno}
                nombreOdontologo={nombreOdontologo}
                puedeCorregir={false}
                onCorregir={() => undefined}
              />
            )}
          </Stack>
        </Tabs.Panel>

        <Tabs.Panel value="odontograma" pt="md">
          <Stack>
            {enCurso && (
              <Alert color={ultimaEntradaDelTurno ? 'blue' : 'yellow'} variant="light">
                {ultimaEntradaDelTurno
                  ? 'Los estados que guardes quedan vinculados a la última entrada de esta atención.'
                  : 'Registrá primero una entrada para que los estados del odontograma queden vinculados a esta atención.'}
              </Alert>
            )}
            <OdontogramaPanel
              pacienteId={pacienteId}
              edadPaciente={edadEnAnios(paciente?.fechaNacimiento)}
              entradaHistoriaClinicaId={ultimaEntradaDelTurno?.id ?? null}
              titulo={<Title order={4}>Odontograma</Title>}
            />
          </Stack>
        </Tabs.Panel>

        <Tabs.Panel value="historia" pt="md">
          <Stack gap="sm">
            <Text size="sm" c="dimmed">
              Lo registrado en consultas anteriores. Las entradas no se modifican: si hay un error
              en una tuya, registrá una corrección que la referencie.
            </Text>
            <EvolucionHistoriaClinica
              entradas={anteriores}
              nombreOdontologo={nombreOdontologo}
              puedeCorregir
              onCorregir={setCorrigeEntrada}
              mensajeVacio="Es la primera atención registrada del paciente."
              renderAcciones={(entrada) => (
                <Button
                  size="xs"
                  variant="subtle"
                  leftSection={<IconHistory size={14} />}
                  onClick={() => setFechaOdontograma(fechaLocalDeUtc(entrada.fechaCreacion))}
                >
                  Odontograma de ese día
                </Button>
              )}
            />
          </Stack>
        </Tabs.Panel>
      </Tabs>

      {enCurso && (
        <RegistrarEntradaModal
          abierto={registrarAbierto}
          pacienteId={pacienteId}
          turnoId={turnoId}
          onCerrar={() => setRegistrarAbierto(false)}
          onRegistrada={forzarRecarga}
        />
      )}

      {corrigeEntrada && (
        <RegistrarEntradaModal
          abierto
          pacienteId={pacienteId}
          corrigeEntrada={corrigeEntrada}
          onCerrar={() => setCorrigeEntrada(null)}
          onRegistrada={forzarRecarga}
        />
      )}

      <OdontogramaEnFechaModal
        pacienteId={pacienteId}
        fecha={fechaOdontograma}
        onCerrar={() => setFechaOdontograma(null)}
      />

      <Modal
        opened={confirmarAbierto}
        onClose={() => setConfirmarAbierto(false)}
        title="Finalizar sin registro"
        centered
      >
        <Stack>
          <Text size="sm">
            No registraste ninguna entrada en esta atención. Si finalizás, el turno queda cerrado
            sin prestaciones ni comentarios en la historia clínica.
          </Text>
          <Group justify="flex-end">
            <Button variant="default" onClick={() => setConfirmarAbierto(false)}>
              Volver
            </Button>
            <Button
              color="green"
              loading={finalizando}
              onClick={() => {
                setConfirmarAbierto(false)
                void onFinalizar()
              }}
            >
              Finalizar igual
            </Button>
          </Group>
        </Stack>
      </Modal>
    </Stack>
  )
}
