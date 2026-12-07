const configuredBaseUrl = window.__APP_CONFIG__?.apiBaseUrl || 'http://localhost:8080';
const baseUrl = configuredBaseUrl.replace(/\/$/, '');

export const apiRequest = async (path, options = {}) => {
  const response = await fetch(`${baseUrl}${path}`, {
    ...options,
    headers: {
      ...(options.body ? { 'Content-Type': 'application/json' } : {}),
      ...options.headers,
    },
  });

  const responseText = await response.text();
  let payload = null;

  if (responseText) {
    try {
      payload = JSON.parse(responseText);
    } catch {
      payload = { message: responseText };
    }
  }

  if (!response.ok) {
    throw new Error(payload?.message || payload?.title || `Request failed (${response.status}).`);
  }

  return payload;
};

export const get = (path) => apiRequest(path);

export const post = (path, body) => apiRequest(path, {
  method: 'POST',
  body: JSON.stringify(body),
});

export const patch = (path, body) => apiRequest(path, {
  method: 'PATCH',
  body: JSON.stringify(body),
});
