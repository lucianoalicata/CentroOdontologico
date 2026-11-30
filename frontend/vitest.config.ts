import { defineConfig } from 'vitest/config';

// Las pruebas corren con la zona horaria de la clínica para detectar
// corrimientos de fecha al convertir entre UTC y hora local. La URL de la API solo hace falta
// para poder importar los repositorios (las pruebas no hacen pedidos HTTP).
export default defineConfig({
  test: {
    environment: 'node',
    include: ['src/**/*.test.ts'],
    env: { TZ: 'America/Argentina/Buenos_Aires', VITE_API_URL: 'http://localhost' },
  },
});
