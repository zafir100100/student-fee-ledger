#!/bin/sh
set -eu

: "${API_BASE_URL:=http://localhost:8080}"
export API_BASE_URL

envsubst '${API_BASE_URL}' \
  < /usr/share/nginx/html/config.template.js \
  > /usr/share/nginx/html/config.js
