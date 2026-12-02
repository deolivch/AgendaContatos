import { describe, expect, it, vi } from 'vitest'
import { useContacts } from './useContacts'

describe('useContacts', () => {
  it('filters contacts by any field without case or surrounding whitespace sensitivity', async () => {
    const api = {
      list: vi.fn().mockResolvedValue([
        { id: 1, name: 'Ana Silva', email: 'ana@example.com', phone: '+55 11 99999-0000' },
        { id: 2, name: 'Bruno Lima', email: 'bruno@example.com', phone: '55551234' }
      ])
    }
    const state = useContacts(api)

    await state.loadContacts()
    state.search.value = '  BRUNO@ '

    expect(state.filteredContacts.value).toEqual([
      { id: 2, name: 'Bruno Lima', email: 'bruno@example.com', phone: '55551234' }
    ])
  })

  it('delegates create, update, and delete operations to the injected API', async () => {
    const api = {
      list: vi.fn(),
      create: vi.fn(),
      update: vi.fn(),
      remove: vi.fn()
    }
    const state = useContacts(api)
    const payload = { name: 'Ana', email: 'ana@example.com', phone: '12345678' }
    const existing = { id: 9 }

    await state.saveContact(null, payload)
    await state.saveContact(existing, payload)
    await state.deleteContact(existing.id)

    expect(api.create).toHaveBeenCalledWith(payload)
    expect(api.update).toHaveBeenCalledWith(9, payload)
    expect(api.remove).toHaveBeenCalledWith(9)
    expect(state.saving.value).toBe(false)
  })

  it('resets loading state when loading fails and propagates the error', async () => {
    const failure = new Error('API indisponível')
    const state = useContacts({ list: vi.fn().mockRejectedValue(failure) })

    await expect(state.loadContacts()).rejects.toBe(failure)
    expect(state.loading.value).toBe(false)
  })
})
