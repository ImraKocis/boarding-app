import { afterEach, describe, expect, it, vi } from 'vitest'
import { fetchHistoryPage, HistoryLookupError } from '../api/history'

afterEach(() => vi.unstubAllGlobals())

describe('fetchHistoryPage', () => {
  it('asks for one page and returns the cursor to the next one', async () => {
    const fetchMock = vi.fn().mockResolvedValue(
      new Response('[]', { status: 200, headers: { 'X-Next-Before': '42' } }),
    )
    vi.stubGlobal('fetch', fetchMock)

    const page = await fetchHistoryPage('J-01', '57')

    expect(fetchMock).toHaveBeenCalledWith('http://localhost:5180/api/v1/validations/J-01?limit=20&before=57')
    expect(page.nextBefore).toBe('42')
  })

  it('reports an unreachable service as a failed lookup', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')))

    await expect(fetchHistoryPage('J-01')).rejects.toBeInstanceOf(HistoryLookupError)
  })

  it('reports an error answer as a failed lookup', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('{}', { status: 500 })))

    await expect(fetchHistoryPage('J-01')).rejects.toThrow('HTTP 500')
  })
})
