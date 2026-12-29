FROM nginx:alpine
COPY deploy/wargrid.conf /etc/nginx/conf.d/default.conf
ADD deploy/web.tar.gz /usr/share/nginx/html/
RUN cd /usr/share/nginx/html && test -s index.html && test -s Build/*.wasm && test -s Build/*.data \
    && chmod -R a+rX . && for file in Build/*.wasm Build/*.data Build/*.js; do gzip -c "$file" > "$file.gz" || exit 1; done && nginx -t
EXPOSE 8080
