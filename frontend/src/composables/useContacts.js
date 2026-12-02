import { computed, ref } from 'vue'
import { contactsApi } from '../services/contacts'

/**
 * Holds the contact list use cases and state.
 * The API can be replaced with a test double or another implementation.
 */
export function useContacts(api = contactsApi) {
  const contacts = ref([])
  const search = ref('')
  const loading = ref(false)
  const saving = ref(false)

  const filteredContacts = computed(() => {
    const query = search.value.toLowerCase().trim()
    return contacts.value.filter(contact =>
      `${contact.name} ${contact.email} ${contact.phone}`.toLowerCase().includes(query)
    )
  })

  async function loadContacts() {
    loading.value = true
    try {
      contacts.value = await api.list()
      return contacts.value
    } finally {
      loading.value = false
    }
  }

  async function saveContact(contact, payload) {
    saving.value = true
    try {
      if (contact) await api.update(contact.id, payload)
      else await api.create(payload)
    } finally {
      saving.value = false
    }
  }

  function deleteContact(id) {
    return api.remove(id)
  }

  return { contacts, search, loading, saving, filteredContacts, loadContacts, saveContact, deleteContact }
}
