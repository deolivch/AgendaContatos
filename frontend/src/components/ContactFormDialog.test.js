import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import ContactFormDialog from './ContactFormDialog.vue'

const stubs = {
  Dialog: {
    props: ['visible', 'header'],
    template: '<div v-if="visible"><h2>{{ header }}</h2><slot /></div>'
  },
  InputText: {
    props: ['modelValue'],
    emits: ['update:modelValue'],
    template: '<input :value="modelValue" @input="$emit(\'update:modelValue\', $event.target.value)" />'
  },
  Button: {
    props: ['type', 'label'],
    template: '<button :type="type || \'button\'">{{ label }}<slot /></button>'
  }
}

function renderDialog(props = {}) {
  return mount(ContactFormDialog, { props: { visible: true, ...props }, global: { stubs } })
}

describe('ContactFormDialog', () => {
  it('shows validation errors and does not emit invalid contact data', async () => {
    const wrapper = renderDialog()
    await wrapper.find('form').trigger('submit')

    expect(wrapper.text()).toContain('Informe o nome.')
    expect(wrapper.text()).toContain('Informe um e-mail válido.')
    expect(wrapper.text()).toContain('Informe um telefone válido.')
    expect(wrapper.emitted('save')).toBeUndefined()
  })

  it('trims valid fields and emits the contact', async () => {
    const wrapper = renderDialog()
    const [name, email, phone] = wrapper.findAll('input')
    await name.setValue('  Ana Silva  ')
    await email.setValue(' ana@example.com ')
    await phone.setValue(' +55 11 99999-0000 ')
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('save')).toEqual([[{
      name: 'Ana Silva', email: 'ana@example.com', phone: '+55 11 99999-0000'
    }]])
  })

  it('prefills an existing contact and uses the edit title', () => {
    const wrapper = renderDialog({ contact: { name: 'Ana', email: 'ana@example.com', phone: '12345678' } })

    expect(wrapper.find('h2').text()).toBe('Editar contato')
    expect(wrapper.findAll('input').map(input => input.element.value)).toEqual(['Ana', 'ana@example.com', '12345678'])
  })

  it('emits visibility false when cancelled', async () => {
    const wrapper = renderDialog()
    await wrapper.get('button[type="button"]').trigger('click')

    expect(wrapper.emitted('update:visible')).toEqual([[false]])
  })
})
