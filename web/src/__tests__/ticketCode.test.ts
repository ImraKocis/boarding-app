import { describe, expect, it } from 'vitest'
import { isTicketCode, normalizeTicketCode } from '../ticketCode'

describe('normalizeTicketCode', () => {
  it('drops surrounding spaces and uses capitals', () => {
    expect(normalizeTicketCode('  j-01 ')).toBe('J-01')
  })
})

describe('isTicketCode', () => {
  it.each(['J-01', 'V-2', 'M-12', 'J-1234567890'])('accepts %s', (code) => {
    expect(isTicketCode(code)).toBe(true)
  })

  it.each([
    'J01',
    'JJ-01',
    'J-',
    'J-0A',
    'J-12345678901',
    "J-01' OR '1'='1",
    '<script>alert(1)</script>',
    'J-01/../../health',
    'j-01',
  ])('rejects %s', (code) => {
    expect(isTicketCode(code)).toBe(false)
  })
})
