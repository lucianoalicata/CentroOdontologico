import { useState } from 'react'
import { IconPlus } from '@tabler/icons-react'
import { Button, Group, Modal, SegmentedControl, Stack, Text } from '@mantine/core'
import { useAuth } from '../../auth/useAuth'
import { usePacientes } from '../../application/pacientes/usePacientes'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { TablaPacientes } from '../../ui/organisms/TablaPacientes/TablaPacientes'
import { PacienteFormModal } from '../../ui/organisms/PacienteFormModal/PacienteFormModal'
import { nombreCompleto } from '../../domain/pacientes/reglas'
import type { PacienteDto, VistaPadron } from '../../domain/pacientes/types'

/**
 * Page: padrón de pacientes (activos y dados de baja).
 * Responsabilidad única: componer organisms y conectar con el hook de caso de uso.
 * No contiene lógica de negocio ni llamadas HTTP directas.
 */
export function PacientesPage() {
  const {
    pacientes,
    cargando,
    error,
    filtro,
    vista,
    pagina,
    totalPaginas,
    totalItems,
    accionandoId,
    cambiarFiltro,
    cambiarVista,
    cambiarPagina,
    forzarRecarga,
    darDeBaja,
    reactivar,
  } = usePacientes()

  const { tieneRol } = useAuth()
  const [modalAbierto, setModalAbierto] = useState(false)
  const [pacienteEditar, setPacienteEditar] = useState<PacienteDto | null>(null)
  const [pacienteABaja, setPacienteABaja] = useState<PacienteDto | null>(null)

  function abrirNuevo() {
    setPacienteEditar(null)
    setModalAbierto(true)
  }

  function abrirEditar(paciente: PacienteDto) {
    setPacienteEditar(paciente)
    setModalAbierto(true)
  }

  async function confirmarBaja() {
    if (!pacienteABaja) return
    const ok = await darDeBaja(pacienteABaja)
    if (ok) setPacienteABaja(null)
  }

  const descripcion =
    vista === 'activos'
      ? `Pacientes activos (${totalItems} en total)`
      : `Pacientes dados de baja (${totalItems} en total). Se pueden reactivar.`

  return (
    <Stack>
      <CabeceraPagina
        titulo="Pacientes"
        descripcion={descripcion}
        etiquetaAccion="Nuevo paciente"
        iconoAccion={<IconPlus size={16} />}
        onAccion={abrirNuevo}
      />

      <Group>
        <SegmentedControl
          value={vista}
          onChange={(valor) => cambiarVista(valor as VistaPadron)}
          data={[
            { label: 'Activos', value: 'activos' },
            { label: 'Dados de baja', value: 'inactivos' },
          ]}
        />
      </Group>

      <TablaPacientes
        pacientes={pacientes}
        cargando={cargando}
        error={error}
        onReintentar={forzarRecarga}
        vista={vista}
        filtro={filtro}
        pagina={pagina}
        totalPaginas={totalPaginas}
        onCambiarFiltro={cambiarFiltro}
        onCambiarPagina={cambiarPagina}
        onEditar={abrirEditar}
        onDarDeBaja={setPacienteABaja}
        onReactivar={(p) => void reactivar(p)}
        accionandoId={accionandoId}
        mostrarHistoriaClinica={tieneRol('Odontologo', 'Administrador')}
      />

      <PacienteFormModal
        abierto={modalAbierto}
        onCerrar={() => setModalAbierto(false)}
        onGuardado={forzarRecarga}
        pacienteEditar={pacienteEditar}
      />

      <Modal
        opened={pacienteABaja !== null}
        onClose={() => setPacienteABaja(null)}
        title="Dar de baja al paciente"
        centered
      >
        {pacienteABaja && (
          <Stack>
            <Text size="sm">
              ¿Confirma la baja de {nombreCompleto(pacienteABaja)} (DNI {pacienteABaja.dni})?
            </Text>
            <Text size="sm" c="dimmed">
              Su historia clínica, su odontograma y su cuenta corriente se conservan, y se lo puede
              reactivar desde la vista "Dados de baja". Si tiene turnos pendientes, primero hay que
              cancelarlos.
            </Text>
            <Group justify="flex-end">
              <Button
                variant="default"
                onClick={() => setPacienteABaja(null)}
                disabled={accionandoId === pacienteABaja.id}
              >
                Cancelar
              </Button>
              <Button
                color="red"
                loading={accionandoId === pacienteABaja.id}
                onClick={() => void confirmarBaja()}
              >
                Dar de baja
              </Button>
            </Group>
          </Stack>
        )}
      </Modal>
    </Stack>
  )
}
