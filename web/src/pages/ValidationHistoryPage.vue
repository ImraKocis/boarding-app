<script setup lang="ts">
import { ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import AttemptTable from '../components/AttemptTable.vue'
import TicketSearch from '../components/TicketSearch.vue'
import { useTicketHistory } from '../composables/useTicketHistory'
import { isTicketCode, normalizeTicketCode } from '../ticketCode'

const { status, ticketCode, attempts, nextBefore, loadingOlder, errorMessage, search, loadOlder, clear } = useTicketHistory()
const route = useRoute()
const router = useRouter()
const typedCode = ref('')

// The looked-up code lives in ?ticket=, so a link opens that ticket's history and Back returns to the
// previous one. A search only changes the URL; the watcher below does the lookup.
function lookUp(code: string) {
  const ticket = normalizeTicketCode(code)
  if (ticket === '') return
  // Not a code: say so, and keep it out of the URL, so it cannot be shared as a link.
  if (!isTicketCode(ticket) || route.query.ticket === ticket) search(ticket)
  else router.push({ query: { ticket } })
}

function showTicketFromUrl(codeInUrl: unknown) {
  const code = typeof codeInUrl === 'string' ? codeInUrl : ''
  const ticket = normalizeTicketCode(code)
  // A link written as " j-01": correct it in place, without a Back step; the watcher runs again.
  if (ticket !== code) {
    router.replace({ query: ticket === '' ? {} : { ticket } })
    return
  }
  typedCode.value = ticket
  if (ticket === '') clear()
  else search(ticket)
}

watch(() => route.query.ticket, showTicketFromUrl, { immediate: true })
</script>

<template>
  <h1>Ticket validation history</h1>
  <TicketSearch v-model="typedCode" :busy="status === 'loading'" @search="lookUp" />

  <p v-if="status === 'invalid'" class="error" role="alert">
    "{{ ticketCode }}" is not a ticket code. A code is a capital letter, a dash and 1 to 10 digits, for example J-01.
  </p>
  <p v-else-if="status === 'loading'" role="status">Looking up {{ ticketCode }}…</p>
  <p v-else-if="status === 'failed'" class="error" role="alert">
    Could not load the history for {{ ticketCode }}. {{ errorMessage }} Try again in a moment.
  </p>
  <template v-else-if="status === 'loaded'">
    <p v-if="attempts.length === 0" role="status">No taps recorded for {{ ticketCode }}.</p>
    <template v-else>
      <h2>{{ ticketCode }}, newest first</h2>
      <AttemptTable :attempts="attempts" />
      <p v-if="errorMessage" class="error" role="alert">Could not load older taps. {{ errorMessage }}</p>
      <button v-if="nextBefore" type="button" :disabled="loadingOlder" @click="loadOlder">
        {{ loadingOlder ? 'Loading…' : 'Load older taps' }}
      </button>
    </template>
  </template>
</template>
