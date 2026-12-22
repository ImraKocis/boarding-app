import { ref } from 'vue'
import { fetchHistoryPage, HistoryLookupError, type Attempt } from '../api/history'
import { isTicketCode, normalizeTicketCode } from '../ticketCode'

export type LookupStatus = 'idle' | 'invalid' | 'loading' | 'loaded' | 'failed'

// The state of one ticket lookup: the taps found so far, the cursor to older ones, and any failure.
export function useTicketHistory() {
  const status = ref<LookupStatus>('idle')
  const ticketCode = ref('')
  const attempts = ref<Attempt[]>([])
  const nextBefore = ref<string | null>(null)
  const loadingOlder = ref(false)
  const errorMessage = ref<string | null>(null)
  // Only the newest search may change the state; an answer to an older one is dropped.
  let currentSearch = 0

  async function search(typedCode: string) {
    const code = normalizeTicketCode(typedCode)
    if (code === '') return
    const thisSearch = ++currentSearch
    ticketCode.value = code
    attempts.value = []
    nextBefore.value = null
    // A "Load older taps" still running belongs to the previous search; its answer will be dropped.
    loadingOlder.value = false
    errorMessage.value = null
    // Checked here, so no way into the page (typing, a link, Back) can send other input to the service.
    if (!isTicketCode(code)) {
      status.value = 'invalid'
      return
    }
    status.value = 'loading'
    try {
      const page = await fetchHistoryPage(code)
      if (thisSearch !== currentSearch) return
      attempts.value = page.attempts
      nextBefore.value = page.nextBefore
      status.value = 'loaded'
    } catch (error) {
      if (thisSearch !== currentSearch) return
      errorMessage.value = describe(error)
      status.value = 'failed'
    }
  }

  // Back to the empty page, e.g. when the browser goes back to the URL without a ticket.
  function clear() {
    currentSearch++
    status.value = 'idle'
    ticketCode.value = ''
    attempts.value = []
    nextBefore.value = null
    loadingOlder.value = false
    errorMessage.value = null
  }

  async function loadOlder() {
    if (nextBefore.value === null || loadingOlder.value) return
    const thisSearch = currentSearch
    loadingOlder.value = true
    errorMessage.value = null
    try {
      const page = await fetchHistoryPage(ticketCode.value, nextBefore.value)
      if (thisSearch !== currentSearch) return
      attempts.value = [...attempts.value, ...page.attempts]
      nextBefore.value = page.nextBefore
    } catch (error) {
      if (thisSearch !== currentSearch) return
      // The taps already shown stay; only the next page is missing.
      errorMessage.value = describe(error)
    } finally {
      if (thisSearch === currentSearch) loadingOlder.value = false
    }
  }

  return { status, ticketCode, attempts, nextBefore, loadingOlder, errorMessage, search, loadOlder, clear }
}

function describe(error: unknown): string {
  return error instanceof HistoryLookupError ? error.message : 'Something went wrong while loading the history.'
}
