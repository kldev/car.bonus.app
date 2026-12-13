# syntax=docker/dockerfile:1
# Front do showcase-ef (ten sam co w showcase/): build Vite w Node 24, serwowanie przez nginx z proxy /api do backendu.

FROM node:24-alpine AS build
WORKDIR /src
RUN corepack enable
COPY package.json yarn.lock .yarnrc.yml ./
RUN --mount=type=cache,target=/root/.yarn/berry/cache yarn install --immutable
COPY . .
RUN yarn build

FROM nginxinc/nginx-unprivileged:alpine
COPY --from=build /src/dist /usr/share/nginx/html
COPY --from=showcase-config nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 8080
HEALTHCHECK --start-period=10s --start-interval=1s --interval=10s --timeout=3s --retries=3 \
  CMD ["wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/"]
