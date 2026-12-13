# Web de Rupi: se compila con Node y la sirve nginx, que además reenvía /api a la API (mismo origen: la cookie HttpOnly funciona sin CORS).
FROM node:22 AS build
WORKDIR /web
COPY src/frontend/package.json src/frontend/package-lock.json ./
RUN npm ci
COPY src/frontend/ ./
RUN npx ng build --configuration production

FROM nginxinc/nginx-unprivileged:stable
COPY src/frontend/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /web/dist/rupi-web/browser /usr/share/nginx/html
EXPOSE 8080
