import {
  Badge,
  Button,
  Card,
  createTheme,
  Modal,
  Paper,
  Table,
  Tabs,
  type MantineColorsTuple,
} from '@mantine/core'

// Tema único de la aplicación. Cualquier cambio de identidad visual se hace acá.
// Paleta sobria de consultorio: un verde azulado profundo como color de marca sobre grises
// fríos, con tipografía del sistema para que la lectura sea nítida en cualquier equipo.

const clinica: MantineColorsTuple = [
  '#e6f6f7',
  '#cdeaec',
  '#9dd4d9',
  '#69bdc5',
  '#41aab4',
  '#289ea9',
  '#1496a1',
  '#0e7c86',
  '#056f78',
  '#005f68',
]

export const tema = createTheme({
  primaryColor: 'clinica',
  primaryShade: 7,
  colors: { clinica },
  defaultRadius: 'md',
  fontFamily:
    'Inter, -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif',
  headings: {
    fontFamily:
      'Inter, -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif',
    fontWeight: '650',
    sizes: {
      h1: { fontSize: '1.75rem', lineHeight: '1.25' },
      h2: { fontSize: '1.45rem', lineHeight: '1.3' },
      h3: { fontSize: '1.15rem', lineHeight: '1.35' },
      h4: { fontSize: '1rem', lineHeight: '1.4' },
    },
  },
  shadows: {
    xs: '0 1px 2px rgba(16, 42, 51, 0.06)',
    sm: '0 1px 3px rgba(16, 42, 51, 0.08), 0 1px 2px rgba(16, 42, 51, 0.04)',
    md: '0 4px 12px rgba(16, 42, 51, 0.08)',
  },
  components: {
    Button: Button.extend({ defaultProps: { radius: 'md' } }),
    Paper: Paper.extend({ defaultProps: { radius: 'md' } }),
    Card: Card.extend({ defaultProps: { radius: 'md', withBorder: true, shadow: 'xs' } }),
    Badge: Badge.extend({ defaultProps: { variant: 'light', radius: 'sm' } }),
    Modal: Modal.extend({
      defaultProps: {
        centered: true,
        radius: 'md',
        overlayProps: { backgroundOpacity: 0.35, blur: 2 },
      },
    }),
    Table: Table.extend({ defaultProps: { verticalSpacing: 'sm', highlightOnHover: true } }),
    Tabs: Tabs.extend({ defaultProps: { radius: 'md' } }),
  },
})
