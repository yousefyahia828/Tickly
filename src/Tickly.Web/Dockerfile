# Use the official Node.js image
FROM node:22-alpine AS builder

# Set working directory
WORKDIR /app

# Copy package files
COPY package.json package-lock.json ./

# Install dependencies
RUN npm ci

# Copy source files
COPY . .

# Build the app
RUN npm run build

# Use the official Nginx image
FROM nginx:stable-alpine3.24-perl

# Copy built assets from builder
COPY --from=builder /app/dist /usr/share/nginx/html

# Copy custom Nginx configuration template (envsubst at runtime)
COPY nginx.conf.template /etc/nginx/templates/default.conf.template

ENV PORT=80 \
    DNS_RESOLVER=127.0.0.11 \
    API_UPSTREAM=http://api:8080 \
    NGINX_ENVSUBST_FILTER='^(PORT|DNS_RESOLVER|API_UPSTREAM)$'

# Expose port 80
EXPOSE 80

# Start Nginx
CMD ["nginx", "-g", "daemon off;"]