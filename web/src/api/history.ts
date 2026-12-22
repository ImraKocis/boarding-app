import { apiBaseUrl, pageSize } from '../config'

export interface Attempt {
  vehicleCode: string
  atUtc: string
  allowed: boolean
  reason: string | null
}

export interface HistoryPage {
  attempts: Attempt[]
  // Cursor for the next, older page; null on the last page.
  nextBefore: string | null
}

// Thrown when the lookup itself failed, so the page never shows a failure as "no taps".
export class HistoryLookupError extends Error {}

export async function fetchHistoryPage(ticketCode: string, before: string | null = null): Promise<HistoryPage> {
  const query = new URLSearchParams({ limit: String(pageSize) })
  if (before !== null) query.set('before', before)
  const url = `${apiBaseUrl}/api/v1/validations/${encodeURIComponent(ticketCode)}?${query}`

  let response: Response
  try {
    response = await fetch(url)
  } catch {
    throw new HistoryLookupError('The service could not be reached.')
  }
  if (!response.ok) throw new HistoryLookupError(`The service answered with an error (HTTP ${response.status}).`)

  return {
    attempts: (await response.json()) as Attempt[],
    nextBefore: response.headers.get('X-Next-Before'),
  }
}
