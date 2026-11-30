import { useState } from 'react'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { Link, useParams } from 'react-router-dom'
import { Anchor, Button, Group, Stack, Text } from '@mantine/core'
import { IconArrowLeft, IconDental, IconHistory, IconPlus, IconPrinter } from '@tabler/icons-react'
import { useAuth } from '../../auth/useAuth'
import { useHistoriaClinica } from '../../application/historiaClinica/useHistoriaClinica'
import { RUTAS, rutaImprimirHistoriaClinica, rutaOdontograma } from '../../routes/rutas'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { AdjuntosEntrada } from '../../ui/organisms/AdjuntosEntrada/AdjuntosEntrada'
import { AlertasMedicasPanel } from '../../ui/organisms/AlertasMedicasPanel/AlertasMedicasPanel'
import { EvolucionHistoriaClinica } from '../../ui/organisms/EvolucionHistoriaClinica/EvolucionHistoriaClinica'
import { RegistrarEntradaModal } from '../../ui/organisms/RegistrarEntradaModal/RegistrarEntradaModal'
import { OdontogramaEnFechaModal } from '../../ui/organisms/Odontograma/OdontogramaEnFechaModal'
import { fechaLocalDeUtc } from '../../shared/utils/fechas'
import type { EntradaHistoriaClinicaDto } from '../../domain/historiaClinica/types'

/**
 * Page: historia clínica de un paciente (ruta con el id del paciente).
 * La ven el odontólogo y el administrador; solo el odontólogo registra entradas y edita alertas.
 */
export function HistoriaClinicaPage() {
  const { pacienteId: parametro } = useParams()
  return <HistoriaClinicaContenido pacienteId={Number(parametro)} />
}

interface ContenidoProps {
  pacienteId: number
  /** Dentro de la ficha del paciente: sin encabezado ni enlaces de navegación. */
  embebido?: boolean
}

/** Alertas médicas y evolución; se usa en esta pantalla y en la ficha del paciente. */
export function HistoriaClinicaContenido({ pacienteId, embebido = false }: ContenidoProps) {
  const { tieneRol } = useAuth()
  const esOdontologo = tieneRol('Odontologo')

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

  const [modalAbierto, setModalAbierto] = useState(false)
  const [corrigeEntrada, setCorrigeEntrada] = useState<EntradaHistoriaClinicaDto | null>(null)
  const [fechaOdontograma, setFechaOdontograma] = useState<string | null>(null)

  function abrirNueva() {
    setCorrigeEntrada(null)
    setModalAbierto(true)
  }

  function abrirCorreccion(entrada: EntradaHistoriaClinicaDto) {
    setCorrigeEntrada(entrada)
    setModalAbierto(true)
  }

  const volver = (
    <Anchor component={Link} to={RUTAS.pacientes} size="sm">
      <Group gap={4}>
        <IconArrowLeft size={14} />
        Volver a pacientes
      </Group>
    </Anchor>
  )

  if (cargando) {
    return <EstadoCargando filas={5} alto={24} />
  }

  if (!paciente || !historia) {
    return (
      <Stack>
        {!embebido && volver}
        <EstadoVacio mensaje="No se pudo cargar la historia clínica del paciente." />
      </Stack>
    )
  }

  // Copia para entregar al paciente: se abre en otra pestaña lista para imprimir.
  const copia = (
    <Button
      component="a"
      href={rutaImprimirHistoriaClinica(pacienteId)}
      target="_blank"
      rel="noopener"
      variant="default"
      size="xs"
      leftSection={<IconPrinter size={14} />}
    >
      Copia para el paciente
    </Button>
  )

  return (
    <Stack>
      {embebido ? (
        <Group justify="flex-end">
          {copia}
          {esOdontologo && (
            <Button size="xs" leftSection={<IconPlus size={14} />} onClick={abrirNueva}>
              Nueva entrada
            </Button>
          )}
        </Group>
      ) : (
        <>
          <Group justify="space-between">
            {volver}
            <Group gap="xs">
              {copia}
              <Button
                component={Link}
                to={rutaOdontograma(pacienteId)}
                variant="light"
                size="xs"
                leftSection={<IconDental size={14} />}
              >
                Ver odontograma
              </Button>
            </Group>
          </Group>

          <CabeceraPagina
            titulo={`Historia clínica: ${paciente.apellido}, ${paciente.nombre}`}
            descripcion={`DNI ${paciente.dni} · ${entradas.length} entradas`}
            etiquetaAccion={esOdontologo ? 'Nueva entrada' : undefined}
            iconoAccion={<IconPlus size={16} />}
            onAccion={esOdontologo ? abrirNueva : undefined}
          />
        </>
      )}

      <AlertasMedicasPanel
        alertas={historia.alertasMedicas}
        puedeEditar={esOdontologo}
        guardando={guardandoAlertas}
        onGuardar={guardarAlertas}
      />

      <Text fw={600}>Evolución</Text>
      <EvolucionHistoriaClinica
        entradas={entradas}
        nombreOdontologo={nombreOdontologo}
        puedeCorregir={esOdontologo}
        onCorregir={abrirCorreccion}
        renderExtra={(entrada) => (
          <AdjuntosEntrada entradaId={entrada.id} puedeSubir={esOdontologo} />
        )}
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

      <OdontogramaEnFechaModal
        pacienteId={pacienteId}
        fecha={fechaOdontograma}
        onCerrar={() => setFechaOdontograma(null)}
      />

      {esOdontologo && (
        <RegistrarEntradaModal
          abierto={modalAbierto}
          pacienteId={pacienteId}
          corrigeEntrada={corrigeEntrada}
          onCerrar={() => setModalAbierto(false)}
          onRegistrada={forzarRecarga}
        />
      )}
    </Stack>
  )
}
