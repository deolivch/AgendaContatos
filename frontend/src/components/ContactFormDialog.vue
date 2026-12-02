<script setup>
import { computed, reactive, watch } from 'vue'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Button from 'primevue/button'

const props = defineProps({ visible: Boolean, contact: { type: Object, default: null }, saving: Boolean })
const emit = defineEmits(['update:visible', 'save'])
const form = reactive({ name: '', email: '', phone: '' })
const errors = reactive({ name: '', email: '', phone: '' })
const title = computed(() => props.contact ? 'Editar contato' : 'Novo contato')

watch(() => [props.visible, props.contact], () => {
  form.name = props.contact?.name || ''
  form.email = props.contact?.email || ''
  form.phone = props.contact?.phone || ''
  Object.keys(errors).forEach(key => { errors[key] = '' })
}, { immediate: true })

function submit() {
  Object.keys(errors).forEach(key => { errors[key] = '' })
  if (!form.name.trim()) errors.name = 'Informe o nome.'
  if (!/^\S+@\S+\.\S+$/.test(form.email.trim())) errors.email = 'Informe um e-mail válido.'
  if (!/^[0-9+() .-]{8,20}$/.test(form.phone.trim())) errors.phone = 'Informe um telefone válido.'
  if (Object.values(errors).some(Boolean)) return
  emit('save', { name: form.name.trim(), email: form.email.trim(), phone: form.phone.trim() })
}
</script>

<template>
  <Dialog :visible="visible" :header="title" modal :style="{ width: 'min(94vw, 32rem)' }" @update:visible="emit('update:visible', $event)">
    <form class="contact-form" @submit.prevent="submit">
      <label for="name">Nome</label><InputText id="name" v-model="form.name" maxlength="100" autocomplete="name" :invalid="!!errors.name" /><small v-if="errors.name" class="field-error">{{ errors.name }}</small>
      <label for="email">E-mail</label><InputText id="email" v-model="form.email" maxlength="254" type="email" autocomplete="email" :invalid="!!errors.email" /><small v-if="errors.email" class="field-error">{{ errors.email }}</small>
      <label for="phone">Telefone</label><InputText id="phone" v-model="form.phone" maxlength="20" autocomplete="tel" :invalid="!!errors.phone" /><small v-if="errors.phone" class="field-error">{{ errors.phone }}</small>
      <div class="dialog-actions"><Button type="button" label="Cancelar" severity="secondary" text @click="emit('update:visible', false)" /><Button type="submit" :label="saving ? 'Salvando...' : 'Salvar contato'" icon="pi pi-check" :loading="saving" /></div>
    </form>
  </Dialog>
</template>
