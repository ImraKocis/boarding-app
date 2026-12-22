<script setup lang="ts">
import { typedCodeMaxLength } from '../ticketCode'

defineProps<{ busy: boolean }>()
// The parent owns the typed code, so a code from the URL can fill the box too.
const typedCode = defineModel<string>({ required: true })
const emit = defineEmits<{ search: [typedCode: string] }>()
</script>

<template>
  <form class="search" @submit.prevent="emit('search', typedCode)">
    <label for="ticket-code">Ticket code</label>
    <input id="ticket-code" v-model="typedCode" :maxlength="typedCodeMaxLength" placeholder="e.g. J-01" autocomplete="off" />
    <button type="submit" :disabled="busy || typedCode.trim() === ''">Look up</button>
  </form>
</template>
