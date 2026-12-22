// What support staff type, cleaned and checked before it goes anywhere.

// One capital letter, a dash and 1 to 9 digits: J-01, V-2, M-123456789.
const ticketCodeFormat = /^[A-Z]-\d{1,9}$/

// The longest a code can be (11), with room for spaces typed around it.
export const typedCodeMaxLength = 32

// Drop surrounding spaces and use capitals, as tickets are printed.
export function normalizeTicketCode(typedCode: string): string {
  return typedCode.trim().toUpperCase()
}

// Anything else is never sent to the service.
export function isTicketCode(code: string): boolean {
  return ticketCodeFormat.test(code)
}
