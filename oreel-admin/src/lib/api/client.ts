// Typed API client for Oreel.Api — generated from the backend's OpenAPI spec
// once oreel-api's chore/openapi-documentation branch lands. Placeholder base
// fetch wrapper until then.
const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000';

export async function apiFetch<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(`${API_BASE_URL}${path}`, init);
  if (!res.ok) throw new Error(`API request failed: ${res.status}`);
  return res.json() as Promise<T>;
}
