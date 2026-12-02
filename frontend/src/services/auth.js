import { ref } from 'vue'

const apiUrl = import.meta.env.VITE_API_URL || '/api'
const token = ref(sessionStorage.getItem('agenda.accessToken'))

export const auth = {
  token,
  async login(username, password) {
    const response = await fetch(`${apiUrl}/auth/token`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username, password })
    })
    if (!response.ok) throw new Error(response.status === 401 ? 'Usuário ou senha inválidos.' : 'Não foi possível entrar. Tente novamente.')
    const result = await response.json()
    token.value = result.accessToken
    sessionStorage.setItem('agenda.accessToken', result.accessToken)
  },
  logout() {
    token.value = null
    sessionStorage.removeItem('agenda.accessToken')
  }
}
