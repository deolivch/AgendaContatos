import { afterEach, describe, expect, it, vi } from 'vitest'
import { contactsApi } from './contacts'

afterEach(() => vi.unstubAllGlobals())

describe('contactsApi', () => {
  it('lists contacts from the API', async () => {
    const contacts = [{ id: 1, name: 'Ana' }]
    const fetchMock = vi.fn().mockResolvedValue({ ok: true, status: 200, json: async () => contacts })
    vi.stubGlobal('fetch', fetchMock)

    await expect(contactsApi.list()).resolves.toEqual(contacts)
    expect(fetchMock).toHaveBeenCalledWith('/api/contacts', {
      headers: { 'Content-Type': 'application/json' }
    })
  })

  it('sends create and update requests with JSON payloads', async () => {
    const fetchMock = vi.fn().mockResolvedValue({ ok: true, status: 204 })
    vi.stubGlobal('fetch', fetchMock)
    const contact = { name: 'Ana', email: 'ana@example.com', phone: '12345678' }

    await contactsApi.create(contact)
    await contactsApi.update(7, contact)

    expect(fetchMock).toHaveBeenNthCalledWith(1, '/api/contacts', {
      method: 'POST', body: JSON.stringify(contact), headers: { 'Content-Type': 'application/json' }
    })
    expect(fetchMock).toHaveBeenNthCalledWith(2, '/api/contacts/7', {
      method: 'PUT', body: JSON.stringify(contact), headers: { 'Content-Type': 'application/json' }
    })
  })

  it('returns null for a successful delete response', async () => {
    const fetchMock = vi.fn().mockResolvedValue({ ok: true, status: 204 })
    vi.stubGlobal('fetch', fetchMock)

    await expect(contactsApi.remove(3)).resolves.toBeNull()
    expect(fetchMock).toHaveBeenCalledWith('/api/contacts/3', {
      method: 'DELETE', headers: { 'Content-Type': 'application/json' }
    })
  })

  it('uses API validation details when a request fails', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue({
      ok: false, status: 400, json: async () => ({ errors: { Email: ['E-mail inválido.'] } })
    }))

    await expect(contactsApi.list()).rejects.toThrow('E-mail inválido.')
  })
})
