<script setup>
import ContactsPage from './components/ContactsPage.vue'
import LoginPage from './components/LoginPage.vue'
import { auth } from './services/auth'
const token = auth.token
</script>

<template>
  <LoginPage v-if="!token" />
  <ContactsPage v-else @logout="auth.logout" />
</template>
