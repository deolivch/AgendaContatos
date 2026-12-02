import { auth } from './auth'

const apiUrl = import.meta.env.VITE_API_URL || '/api'

async function request(path = '', options = {}) {
  const response = await fetch(`${apiUrl}/contacts${path}`, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      ...(auth.token.value ? { Authorization: `Bearer ${auth.token.value}` } : {}),
      ...options.headers
    }
  })
  if (response.status === 401) {
    auth.logout()
    throw new Error('Sua sessão expirou. Entre novamente.')
  }
  if (!response.ok) {
    const body = await response.json().catch(() => ({}))
    const message = body.detail || body.title || Object.values(body.errors || {}).flat().join(' ') || 'Não foi possível concluir a operação.'
    throw new Error(message)
  }
  return response.status === 204 ? null : response.json()
}

export const contactsApi = {
  list: () => request(),
  create: (contact) => request('', { method: 'POST', body: JSON.stringify(contact) }),
  update: (id, contact) => request(`/${id}`, { method: 'PUT', body: JSON.stringify(contact) }),
  remove: (id) => request(`/${id}`, { method: 'DELETE' })
}
