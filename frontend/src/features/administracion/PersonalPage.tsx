import { useState } from 'react'
import {
  Alert,
  Badge,
  Button,
  Group,
  Modal,
  Paper,
  PasswordInput,
  SegmentedControl,
  Stack,
  Table,
  Text,
} from '@mantine/core'
import { IconKey, IconRestore, IconUserMinus, IconUserPlus } from '@tabler/icons-react'
import { usePersonal } from '../../application/personal/usePersonal'
import { useAuth } from '../../auth/useAuth'
import {
  describirPerfil,
  esUsuarioActual,
  etiquetasRoles,
  type PersonalDto,
  type TipoAlta,
} from '../../domain/personal/types'
import { formatearFecha } from '../../shared/utils/fechas'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { ModalConfirmacion } from '../../ui/molecules/ModalConfirmacion/ModalConfirmacion'
import { AltaPersonalModal } from '../../ui/organisms/AltaPersonalModal/AltaPersonalModal'

/** Page: gestión del personal (alta, baja, reactivación y contraseña provisoria). Solo administrador. */
export function PersonalPage() {
  const { usuario } = useAuth()
  const [vista, setVista] = useState<'activos' | 'bajas'>('activos')
  const p = usePersonal(vista === 'bajas')
  const [alta, setAlta] = useState<TipoAlta | null>(null)
  const [aBaja, setABaja] = useState<PersonalDto | null>(null)
  const [aRestablecer, setARestablecer] = useState<PersonalDto | null>(null)
  const [password, setPassword] = useState('')

  async function confirmarBaja() {
    if (aBaja && (await p.darDeBaja(aBaja.usuarioId))) setABaja(null)
  }

  async function confirmarRestablecer() {
    if (!aRestablecer) return
    if (await p.restablecerContrasena(aRestablecer.usuarioId, password)) {
      setARestablecer(null)
      setPassword('')
    }
  }

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Personal"
        descripcion="Cuentas de odontólogos, secretarías y administración."
        extra={
          <Group gap="xs">
            <Button leftSection={<IconUserPlus size={16} />} onClick={() => setAlta('odontologo')}>
              Nuevo odontólogo
            </Button>
            <Button
              variant="light"
              leftSection={<IconUserPlus size={16} />}
              onClick={() => setAlta('secretaria')}
            >
              Nueva secretaría
            </Button>
          </Group>
        }
      />

      <SegmentedControl
        w="fit-content"
        value={vista}
        onChange={(v) => setVista(v as 'activos' | 'bajas')}
        data={[
          { label: 'Activos', value: 'activos' },
          { label: 'Dados de baja', value: 'bajas' },
        ]}
      />

      <Paper withBorder p="md">
        {p.cargando && p.personal.length === 0 ? (
          <EstadoCargando filas={4} alto={28} />
        ) : p.error ? (
          <Alert color="red" variant="light">
            {p.error}
          </Alert>
        ) : p.personal.length === 0 ? (
          <EstadoVacio
            mensaje={
              vista === 'activos' ? 'No hay personal activo.' : 'No hay personal dado de baja.'
            }
          />
        ) : (
          <Table.ScrollContainer minWidth={760}>
            <Table striped verticalSpacing="xs">
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>Apellido y nombre</Table.Th>
                  <Table.Th>Email</Table.Th>
                  <Table.Th>Rol</Table.Th>
                  <Table.Th>Perfil</Table.Th>
                  <Table.Th ta="right">Acciones</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {p.personal.map((persona) => {
                  const propio = esUsuarioActual(persona, usuario?.id)
                  return (
                    <Table.Tr key={persona.usuarioId}>
                      <Table.Td>
                        {persona.apellido}, {persona.nombre}
                        {propio && (
                          <Text span size="xs" c="dimmed">
                            {' '}
                            (vos)
                          </Text>
                        )}
                      </Table.Td>
                      <Table.Td>{persona.email}</Table.Td>
                      <Table.Td>
                        <Group gap={4}>
                          {etiquetasRoles(persona.roles).map((r) => (
                            <Badge key={r} variant="light">
                              {r}
                            </Badge>
                          ))}
                        </Group>
                      </Table.Td>
                      <Table.Td>
                        {describirPerfil(persona)}
                        {persona.fechaBaja && (
                          <Text size="xs" c="dimmed">
                            Baja: {formatearFecha(persona.fechaBaja)}
                          </Text>
                        )}
                      </Table.Td>
                      <Table.Td>
                        <Group gap="xs" justify="flex-end" wrap="nowrap">
                          {persona.activo ? (
                            !propio && (
                              <>
                                <Button
                                  size="xs"
                                  variant="default"
                                  leftSection={<IconKey size={14} />}
                                  onClick={() => setARestablecer(persona)}
                                >
                                  Contraseña
                                </Button>
                                <Button
                                  size="xs"
                                  variant="light"
                                  color="red"
                                  leftSection={<IconUserMinus size={14} />}
                                  onClick={() => setABaja(persona)}
                                >
                                  Dar de baja
                                </Button>
                              </>
                            )
                          ) : (
                            <Button
                              size="xs"
                              variant="light"
                              leftSection={<IconRestore size={14} />}
                              loading={p.procesando}
                              onClick={() => void p.reactivar(persona.usuarioId)}
                            >
                              Reactivar
                            </Button>
                          )}
                        </Group>
                      </Table.Td>
                    </Table.Tr>
                  )
                })}
              </Table.Tbody>
            </Table>
          </Table.ScrollContainer>
        )}
      </Paper>

      <AltaPersonalModal
        key={alta ?? 'cerrado'}
        tipo={alta}
        guardando={p.procesando}
        onCerrar={() => setAlta(null)}
        onAltaOdontologo={p.altaOdontologo}
        onAltaSecretaria={p.altaSecretaria}
      />

      <ModalConfirmacion
        abierto={aBaja !== null}
        titulo="Dar de baja la cuenta"
        mensaje={aBaja ? `¿Confirmás la baja de ${aBaja.apellido}, ${aBaja.nombre}?` : ''}
        detalle="La persona ya no podrá ingresar. Sus registros (turnos, atenciones, cobros) se conservan y la cuenta se puede reactivar. Un odontólogo con turnos pendientes no se da de baja hasta reprogramarlos o cancelarlos."
        etiquetaConfirmar="Dar de baja"
        color="red"
        cargando={p.procesando}
        onConfirmar={() => void confirmarBaja()}
        onCerrar={() => setABaja(null)}
      />

      <Modal
        opened={aRestablecer !== null}
        onClose={() => setARestablecer(null)}
        title="Restablecer contraseña"
        centered
      >
        {aRestablecer && (
          <Stack>
            <Text size="sm">
              Contraseña provisoria para {aRestablecer.apellido}, {aRestablecer.nombre}. La actual
              deja de funcionar.
            </Text>
            <PasswordInput
              label="Contraseña provisoria"
              description="Al menos 8 caracteres, con letras y números."
              autoComplete="new-password"
              value={password}
              onChange={(e) => setPassword(e.currentTarget.value)}
            />
            <Group justify="flex-end">
              <Button variant="default" onClick={() => setARestablecer(null)}>
                Cancelar
              </Button>
              <Button
                loading={p.procesando}
                disabled={!password}
                onClick={() => void confirmarRestablecer()}
              >
                Guardar
              </Button>
            </Group>
          </Stack>
        )}
      </Modal>
    </Stack>
  )
}
