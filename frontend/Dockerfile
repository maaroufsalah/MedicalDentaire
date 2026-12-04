FROM node:22-alpine AS deps
WORKDIR /app
RUN corepack enable
COPY package.json pnpm-lock.yaml ./
RUN pnpm install --frozen-lockfile

FROM node:22-alpine AS build
WORKDIR /app
RUN corepack enable
COPY --from=deps /app/node_modules ./node_modules
COPY . .
# Next.js bakes rewrite destinations at build time: the /api proxy (used when the web port is reached without
# nginx, e.g. the internal SSH tunnel) must point at the real API, not at the development default.
ARG API_URL=http://127.0.0.1:4131
ENV API_URL=$API_URL
RUN pnpm build

# Standalone output: only the traced files and a minimal server, no full node_modules.
FROM node:22-alpine AS web
WORKDIR /app
ENV NODE_ENV=production PORT=3000 HOSTNAME=0.0.0.0
COPY --from=build /app/.next/standalone ./
COPY --from=build /app/.next/static ./.next/static
# Next.js writes its image / fetch cache under .next/cache at runtime: the non-root user must own it,
# otherwise every write fails with EACCES and the cache only lives in memory.
RUN mkdir -p .next/cache && chown -R node:node .next/cache
USER node
EXPOSE 3000
CMD ["node", "server.js"]
