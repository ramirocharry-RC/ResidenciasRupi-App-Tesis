// Prueba de carga con k6 (https://k6.io) del acceso: login, lista paginada y salir.
// Objetivo (Estimado, a confirmar con la medición): con 30 usuarios virtuales simultáneos, p95 < 800 ms y menos de 1 % de errores.
// Los 429 del límite de intentos por IP son la defensa funcionando, no un error del sistema: se cuentan aparte.
//
// Uso local:  k6 run -e URL_API=http://localhost:5006 -e USUARIO=admin_demo -e CLAVE='...' tests/carga/acceso.js
import http from 'k6/http';
import { check, sleep } from 'k6';
import { Counter } from 'k6/metrics';

const URL_API = __ENV.URL_API || 'http://localhost:5006';
const limitados = new Counter('respuestas_429');

export const options = {
  stages: [
    { duration: '20s', target: 10 },
    { duration: '40s', target: 30 },
    { duration: '20s', target: 0 },
  ],
  thresholds: {
    http_req_duration: ['p(95)<800'],
    'http_req_failed{esperado:si}': ['rate<0.01'],
    checks: ['rate>0.99'],
  },
};

export function setup() {
  const r = http.post(`${URL_API}/api/auth/login`, JSON.stringify({ userName: __ENV.USUARIO, password: __ENV.CLAVE }),
    { headers: { 'Content-Type': 'application/json' } });
  if (r.status !== 200) throw new Error(`No se pudo iniciar sesión para la prueba (${r.status})`);
  return { token: r.cookies['rupi_token'][0].value };
}

export default function (datos) {
  const cabeceras = { headers: { Authorization: `Bearer ${datos.token}` }, tags: { esperado: 'si' } };

  // Lista paginada con tamaño pedido de más: el servidor lo acota a 100.
  const lista = http.get(`${URL_API}/api/usuarios?pagina=1&tamano=100000`, cabeceras);
  check(lista, { 'lista 200': (x) => x.status === 200 });

  const estado = http.get(`${URL_API}/api/estado`, { tags: { esperado: 'si' } });
  check(estado, { 'estado 200': (x) => x.status === 200 });

  // Login con clave mala: debe dar 401 y, al pasar el límite por IP, 429 (nunca 5xx).
  const mala = http.post(`${URL_API}/api/auth/login`, JSON.stringify({ userName: 'no_existe', password: 'clave-incorrecta-123' }),
    { headers: { 'Content-Type': 'application/json' }, tags: { esperado: 'no' }, responseCallback: http.expectedStatuses(401, 429) });
  check(mala, { 'login malo 401 o 429, nunca 5xx': (x) => x.status === 401 || x.status === 429 });
  if (mala.status === 429) limitados.add(1);

  sleep(1);
}
