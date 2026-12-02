<script setup>
import { ref } from 'vue'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Password from 'primevue/password'
import { auth } from '../services/auth'

const username = ref('')
const password = ref('')
const error = ref('')
const submitting = ref(false)

async function submit() {
  error.value = ''
  submitting.value = true
  try {
    await auth.login(username.value.trim(), password.value)
  } catch (exception) {
    error.value = exception.message
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <main class="login-shell">
    <form class="login-card" @submit.prevent="submit">
      <span class="brand-icon login-icon"><i class="pi pi-address-book" /></span>
      <div class="eyebrow">AGENDA DE CONTATOS</div>
      <h1>Acesse sua agenda</h1>
      <p>Entre com as credenciais configuradas no servidor.</p>
      <label for="username">Usuário</label>
      <InputText id="username" v-model="username" autocomplete="username" required autofocus />
      <label for="password">Senha</label>
      <Password input-id="password" v-model="password" :feedback="false" toggle-mask autocomplete="current-password" required />
      <small v-if="error" class="field-error login-error" role="alert">{{ error }}</small>
      <Button type="submit" label="Entrar" icon="pi pi-sign-in" :loading="submitting" />
    </form>
  </main>
</template>
