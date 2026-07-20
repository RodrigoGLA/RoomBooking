FROM node:22-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
ARG NG_BUILD_CONFIG=production
RUN npx ng build --configuration=$NG_BUILD_CONFIG

FROM nginx:1.27-alpine AS final
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/roomBookingWeb/browser /usr/share/nginx/html

EXPOSE 80
