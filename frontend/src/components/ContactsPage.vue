<script setup>
import { onMounted, ref } from 'vue'
import Button from 'primevue/button'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import InputText from 'primevue/inputtext'
import ConfirmDialog from 'primevue/confirmdialog'
import Toast from 'primevue/toast'
import { useConfirm } from 'primevue/useconfirm'
import { useToast } from 'primevue/usetoast'
import ContactFormDialog from './ContactFormDialog.vue'
import { useContacts } from '../composables/useContacts'

const { search, loading, saving, filteredContacts, loadContacts, saveContact: persistContact, deleteContact } = useContacts()
const emit = defineEmits(['logout'])
const dialogVisible = ref(false)
const selected = ref(null)
const confirm = useConfirm()
const toast = useToast()

function notifyError(summary, error) {
  toast.add({ severity: 'error', summary, detail: error.message, life: 4500 })
}

async function refreshContacts() {
  try {
    await loadContacts()
  } catch (error) {
    notifyError('Erro ao carregar agenda', error)
  }
}

function openCreate() {
  selected.value = null
  dialogVisible.value = true
}

function openEdit(contact) {
  selected.value = contact
  dialogVisible.value = true
}

async function saveContact(payload) {
  const editing = Boolean(selected.value)
  try {
    await persistContact(selected.value, payload)
  } catch (error) {
    notifyError('Não foi possível salvar', error)
    return
  }

  dialogVisible.value = false
  toast.add({ severity: 'success', summary: editing ? 'Contato atualizado' : 'Contato adicionado', life: 2500 })
  await refreshContacts()
}

function removeContact(contact) {
  confirm.require({
    message: `Deseja remover ${contact.name} da agenda?`,
    header: 'Excluir contato',
    icon: 'pi pi-exclamation-triangle',
    acceptLabel: 'Excluir',
    rejectLabel: 'Cancelar',
    accept: async () => {
      try {
        await deleteContact(contact.id)
      } catch (error) {
        notifyError('Não foi possível excluir', error)
        return
      }

      toast.add({ severity: 'success', summary: 'Contato removido', life: 2500 })
      await refreshContacts()
    }
  })
}

onMounted(refreshContacts)
</script>

<template>
  <main class="page-shell">
    <Toast /><ConfirmDialog />
    <header class="topbar"><a class="brand" href="#"><span class="brand-icon"><i class="pi pi-address-book" /></span>Agenda</a><div class="topbar-actions"><span class="topbar-note">Seus contatos em um só lugar</span><Button label="Sair" icon="pi pi-sign-out" text severity="secondary" @click="emit('logout')" /></div></header>
    <section class="content">
      <div class="page-heading"><div><div class="eyebrow">ORGANIZAÇÃO PESSOAL</div><h1>Contatos</h1><p>Gerencie os nomes, e-mails e telefones da sua agenda.</p></div><Button label="Novo contato" icon="pi pi-plus" @click="openCreate" /></div>
      <section class="list-card">
        <div class="list-toolbar"><div><h2>Sua agenda</h2><span class="record-count">{{ filteredContacts.length }} {{ filteredContacts.length === 1 ? 'contato' : 'contatos' }}</span></div><span class="search-box"><i class="pi pi-search" /><InputText v-model="search" placeholder="Buscar contatos..." aria-label="Buscar contatos" /></span></div>
        <DataTable :value="filteredContacts" :loading="loading" data-key="id" striped-rows responsive-layout="scroll" :paginator="filteredContacts.length > 8" :rows="8" class="contacts-table">
          <template #empty><div class="empty-state"><i class="pi pi-users" /><strong>{{ search ? 'Nenhum resultado encontrado' : 'Sua agenda está vazia' }}</strong><span>{{ search ? 'Tente buscar por outro nome, e-mail ou telefone.' : 'Adicione seu primeiro contato para começar.' }}</span></div></template>
          <Column header="NOME" field="name"><template #body="slotProps"><div class="person-cell"><span class="avatar">{{ slotProps.data.name.trim().charAt(0).toUpperCase() }}</span><strong>{{ slotProps.data.name }}</strong></div></template></Column>
          <Column header="E-MAIL" field="email"><template #body="slotProps"><a class="contact-link" :href="`mailto:${slotProps.data.email}`">{{ slotProps.data.email }}</a></template></Column>
          <Column header="TELEFONE" field="phone"><template #body="slotProps"><a class="contact-link" :href="`tel:${slotProps.data.phone}`">{{ slotProps.data.phone }}</a></template></Column>
          <Column header="AÇÕES" header-class="actions-head" body-class="actions-cell"><template #body="slotProps"><div class="row-actions"><Button icon="pi pi-pencil" text rounded severity="secondary" aria-label="Editar contato" @click="openEdit(slotProps.data)" /><Button icon="pi pi-trash" text rounded severity="danger" aria-label="Excluir contato" @click="removeContact(slotProps.data)" /></div></template></Column>
        </DataTable>
      </section>
      <footer>Os contatos são armazenados com segurança na sua agenda.</footer>
    </section>
    <ContactFormDialog v-model:visible="dialogVisible" :contact="selected" :saving="saving" @save="saveContact" />
  </main>
</template>
