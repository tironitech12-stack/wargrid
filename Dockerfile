FROM nginx:alpine
RUN apk add --no-cache nodejs npm
WORKDIR /opt/wargrid
COPY deploy/online/package*.json ./
RUN npm ci --omit=dev --ignore-scripts --no-audit --no-fund
COPY deploy/online/server.js deploy/online/accounts.js ./
ENV WARGRID_DB=/data/players.sqlite
COPY deploy/wargrid.conf /etc/nginx/conf.d/default.conf
ADD deploy/web.tar.gz /usr/share/nginx/html/
RUN cd /usr/share/nginx/html && test -s index.html && test -s Build/*.wasm && test -s Build/*.data \
    && chmod -R a+rX . && for file in Build/*.wasm Build/*.data Build/*.js; do gzip -c "$file" > "$file.gz" || exit 1; done && nginx -t
EXPOSE 8080
CMD ["sh","-c","node server.js & relay=$!; nginx -g 'daemon off;' & web=$!; trap 'kill $relay $web' TERM INT; wait -n; kill $relay $web 2>/dev/null; wait"]
