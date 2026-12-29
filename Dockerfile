FROM nginx:alpine
COPY deploy/wargrid.conf /etc/nginx/conf.d/default.conf
COPY Unity/Builds/Web/ /usr/share/nginx/html/
RUN cd /usr/share/nginx/html && test -s index.html && test -s Build/*.wasm && test -s Build/*.data && nginx -t
EXPOSE 8080
