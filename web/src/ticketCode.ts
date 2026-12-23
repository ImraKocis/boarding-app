// What support staff type, cleaned and checked before it goes anywhere.

// One capital letter, a dash and 1 to 10 digits: J-01, V-2, M-1234567890.
// At most 12 characters, the same limit the API sets.
const ticketCodeFormat = /^[A-Z]-\d{1,10}$/

// The longest a code can be (12), with room for spaces typed around it.
export const typedCodeMaxLength = 32

// Drop surrounding spaces and use capitals, as tickets are printed.
export function normalizeTicketCode(typedCode: string): string {
  return typedCode.trim().toUpperCase()
}

// Anything else is never sent to the service.
export function isTicketCode(code: string): boolean {
  return ticketCodeFormat.test(code)
}
