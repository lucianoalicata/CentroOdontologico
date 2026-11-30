import { Suspense } from 'react'
import {
  AppShell,
  Avatar,
  Badge,
  Box,
  Burger,
  Button,
  Divider,
  Group,
  NavLink,
  ScrollArea,
  Stack,
  Text,
} from '@mantine/core'
import { useDisclosure } from '@mantine/hooks'
import { IconLogout } from '@tabler/icons-react'
import { Link, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { EstadoCargando } from '../ui/atoms/EstadoCargando/EstadoCargando'
import { LogoSigo } from '../ui/atoms/LogoSigo/LogoSigo'
import { itemActivo, menuParaRoles } from './menu'

const ETIQUETA_ROL: Record<string, string> = {
  Odontologo: 'Odontólogo',
  Secretaria: 'Secretaría',
  Administrador: 'Administración',
  Paciente: 'Paciente',
}

/**
 * Template: estructura visual de la zona autenticada.
 * Responsabilidad única: renderizar cabecera, menú lateral y área de contenido.
 */
export function LayoutPrincipal() {
  const { usuario, logout } = useAuth()
  const [menuAbierto, { toggle, close }] = useDisclosure()
  const { pathname } = useLocation()

  if (!usuario) return null

  const items = menuParaRoles(usuario.roles)
  const activo = itemActivo(items, pathname)
  const iniciales = `${usuario.nombre[0] ?? ''}${usuario.apellido[0] ?? ''}`.toUpperCase()

  return (
    <AppShell
      header={{ height: 64 }}
      navbar={{ width: 256, breakpoint: 'sm', collapsed: { mobile: !menuAbierto } }}
      padding={0}
    >
      <AppShell.Header withBorder>
        <Group h="100%" px="lg" justify="space-between" wrap="nowrap">
          <Group wrap="nowrap" gap="md">
            <Burger
              opened={menuAbierto}
              onClick={toggle}
              hiddenFrom="sm"
              size="sm"
              aria-label="Abrir o cerrar el menú"
            />
            <LogoSigo conNombre />
          </Group>

          <Group gap="sm" wrap="nowrap">
            <Group gap="xs" visibleFrom="sm" wrap="nowrap">
              {usuario.roles.map((rol) => (
                <Badge key={rol} color="clinica" variant="light">
                  {ETIQUETA_ROL[rol] ?? rol}
                </Badge>
              ))}
            </Group>
            <Avatar color="clinica" radius="xl" size={34} visibleFrom="xs">
              {iniciales}
            </Avatar>
          </Group>
        </Group>
      </AppShell.Header>

      <AppShell.Navbar p="sm">
        <AppShell.Section grow component={ScrollArea}>
          <Text size="xs" fw={600} c="dimmed" tt="uppercase" px="sm" pt="xs" pb={6}>
            Menú
          </Text>
          <Stack gap={2}>
            {items.map((item) => {
              const Icono = item.icono
              return (
                <NavLink
                  key={item.ruta}
                  component={Link}
                  to={item.ruta}
                  label={item.etiqueta}
                  leftSection={<Icono size={18} stroke={1.7} />}
                  active={item.ruta === activo?.ruta}
                  variant="light"
                  style={{ borderRadius: 'var(--mantine-radius-md)' }}
                  onClick={close}
                />
              )
            })}
          </Stack>
        </AppShell.Section>

        <AppShell.Section>
          <Divider my="sm" />
          <Group gap="sm" px="xs" wrap="nowrap">
            <Avatar color="clinica" radius="xl" size={36}>
              {iniciales}
            </Avatar>
            <Box style={{ minWidth: 0, flex: 1 }}>
              <Text size="sm" fw={600} truncate>
                {usuario.nombre} {usuario.apellido}
              </Text>
              <Text size="xs" c="dimmed" truncate>
                {usuario.email}
              </Text>
            </Box>
          </Group>
          <Button
            variant="subtle"
            color="gray"
            fullWidth
            justify="flex-start"
            mt="xs"
            leftSection={<IconLogout size={16} />}
            onClick={logout}
          >
            Cerrar sesión
          </Button>
        </AppShell.Section>
      </AppShell.Navbar>

      <AppShell.Main className="fondo-trabajo">
        <Box p={{ base: 'md', md: 'xl' }} maw={1320} mx="auto">
          {/* Las pantallas se cargan bajo demanda: el menú queda visible mientras llega cada una. */}
          <Suspense fallback={<EstadoCargando filas={6} alto={22} />}>
            <Outlet />
          </Suspense>
        </Box>
      </AppShell.Main>
    </AppShell>
  )
}
