import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { createMemoryHistory } from 'vue-router'
import App from '../App.vue'
import { createAppRouter } from '../router'

afterEach(() => vi.unstubAllGlobals())
// A page left mounted would keep reacting to route changes in later tests.
enableAutoUnmount(afterEach)

const tap = { vehicleCode: '17', atUtc: '2026-04-12T06:00:00Z', allowed: true, reason: null }
const olderTap = { vehicleCode: '9', atUtc: '2026-04-11T06:00:00Z', allowed: false, reason: 'used' }

function answer(attempts: unknown[], nextBefore?: string) {
  const headers = nextBefore ? { 'X-Next-Before': nextBefore } : undefined
  return new Response(JSON.stringify(attempts), { status: 200, headers })
}

async function openPage(path: string) {
  const router = createAppRouter(createMemoryHistory())
  await router.push(path)
  const page = mount(App, { global: { plugins: [router] } })
  await flushPromises()
  return { page, router }
}

type MountedPage = Awaited<ReturnType<typeof openPage>>['page']

async function lookUp(typedCode: string) {
  const opened = await openPage('/validation-history')
  await searchFor(opened.page, typedCode)
  return opened
}

async function searchFor(page: MountedPage, typedCode: string) {
  await page.get('#ticket-code').setValue(typedCode)
  await page.get('form').trigger('submit')
  await flushPromises()
}

function typedCodeIn(page: MountedPage) {
  return (page.get('#ticket-code').element as HTMLInputElement).value
}

describe('pages', () => {
  it('links from the home page to the validation history', async () => {
    const { page } = await openPage('/')

    expect(page.get('a').attributes('href')).toBe('/validation-history')
  })

  it('shows only "404 - Not Found" on any other path', async () => {
    const { page } = await openPage('/sdasdasd')

    expect(page.text()).toBe('404 - Not Found')
    expect(page.find('a').exists()).toBe(false)
  })
})

describe('validation history page', () => {
  it('shows the taps of the ticket that was typed, in capitals and without spaces', async () => {
    const fetchMock = vi.fn().mockResolvedValue(answer([tap]))
    vi.stubGlobal('fetch', fetchMock)

    const { page } = await lookUp(' j-01 ')

    expect(fetchMock.mock.calls[0][0]).toContain('/api/v1/validations/J-01?')
    const row = page.get('tbody tr').findAll('td').map((cell) => cell.text())
    // 06:00 UTC is 08:00 in Zagreb (summer time).
    expect(row[0]).toContain('08:00:00')
    expect(row.slice(1)).toEqual(['17', 'Allowed', ''])
  })

  it('says so when a ticket has no taps', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(answer([])))

    const { page } = await lookUp('J-02')

    expect(page.text()).toContain('No taps recorded for J-02.')
  })

  it('never shows a failed lookup as "no taps"', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')))

    const { page } = await lookUp('J-01')

    expect(page.get('[role="alert"]').text()).toContain('Could not load the history for J-01.')
    expect(page.text()).not.toContain('No taps')
  })

  it('loads older taps from the cursor and keeps the ones already shown', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(answer([tap], '57'))
      .mockResolvedValueOnce(answer([olderTap]))
    vi.stubGlobal('fetch', fetchMock)
    const { page } = await lookUp('J-01')

    await page.get('button[type="button"]').trigger('click')
    await flushPromises()

    expect(fetchMock.mock.calls[1][0]).toContain('before=57')
    expect(page.findAll('tbody tr')).toHaveLength(2)
    expect(page.findAll('tbody tr')[1].text()).toContain('Already used')
    // Last page: no cursor, no button.
    expect(page.find('button[type="button"]').exists()).toBe(false)
  })

  it('puts the looked-up code in the URL, so the link can be shared', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(answer([tap])))

    const { router } = await lookUp(' j-02 ')

    expect(router.currentRoute.value.fullPath).toBe('/validation-history?ticket=J-02')
  })

  it('opens the ticket from a shared link and corrects how the code is written', async () => {
    const fetchMock = vi.fn().mockResolvedValue(answer([tap]))
    vi.stubGlobal('fetch', fetchMock)

    const { page, router } = await openPage('/validation-history?ticket=%20m-04')

    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(fetchMock.mock.calls[0][0]).toContain('/api/v1/validations/M-04?')
    expect(typedCodeIn(page)).toBe('M-04')
    expect(router.currentRoute.value.fullPath).toBe('/validation-history?ticket=M-04')
    expect(page.findAll('tbody tr')).toHaveLength(1)
  })

  it('follows Back to the previous ticket and then to the empty page', async () => {
    const fetchMock = vi.fn().mockImplementation(async () => answer([tap]))
    vi.stubGlobal('fetch', fetchMock)
    const { page, router } = await lookUp('J-01')
    await searchFor(page, 'J-02')

    router.back()
    await flushPromises()
    expect(fetchMock.mock.calls[2][0]).toContain('/api/v1/validations/J-01?')
    expect(page.get('h2').text()).toContain('J-01')

    router.back()
    await flushPromises()
    expect(page.find('table').exists()).toBe(false)
    expect(typedCodeIn(page)).toBe('')
  })

  it('never sends input that is not a ticket code to the service', async () => {
    const fetchMock = vi.fn()
    vi.stubGlobal('fetch', fetchMock)

    const { page, router } = await lookUp("J-01' OR '1'='1")

    expect(fetchMock).not.toHaveBeenCalled()
    expect(page.get('[role="alert"]').text()).toContain('is not a ticket code')
    expect(router.currentRoute.value.fullPath).toBe('/validation-history')
  })

  it('checks a code that comes from a link as well', async () => {
    const fetchMock = vi.fn()
    vi.stubGlobal('fetch', fetchMock)

    const { page } = await openPage('/validation-history?ticket=J-12345678901')

    expect(fetchMock).not.toHaveBeenCalled()
    expect(page.get('[role="alert"]').text()).toContain('is not a ticket code')
  })

  it('shows HTML in what was typed as plain text', async () => {
    vi.stubGlobal('fetch', vi.fn())

    const { page } = await lookUp('<img src=x onerror=alert(1)>')

    expect(page.find('img').exists()).toBe(false)
    expect(page.get('[role="alert"]').text()).toContain('"<IMG SRC=X ONERROR=ALERT(1)>" is not a ticket code')
  })

  it('shows HTML in data from the service as plain text', async () => {
    const reasonWithHtml = '<img src=x onerror=alert(1)>'
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(answer([{ ...olderTap, reason: reasonWithHtml }])))

    const { page } = await lookUp('J-01')

    expect(page.find('img').exists()).toBe(false)
    expect(page.get('tbody tr').text()).toContain(reasonWithHtml)
  })

  it('lets a new ticket load its older taps after searching during a slow "Load older taps"', async () => {
    // The older page of M-04 hangs, like a slow network, until the test lets it answer.
    let answerOlderPage: (response: Response) => void = () => {}
    const olderPageOfM04 = new Promise<Response>((resolve) => { answerOlderPage = resolve })
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(answer([tap], '57'))
      .mockReturnValueOnce(olderPageOfM04)
      .mockResolvedValueOnce(answer([tap], '31'))
      .mockResolvedValueOnce(answer([olderTap]))
    vi.stubGlobal('fetch', fetchMock)
    const { page } = await lookUp('M-04')
    await page.get('button[type="button"]').trigger('click')

    await searchFor(page, 'V-01')
    answerOlderPage(answer([olderTap]))
    await flushPromises()

    const loadOlderButton = page.get('button[type="button"]')
    expect(loadOlderButton.text()).toBe('Load older taps')
    expect(loadOlderButton.attributes('disabled')).toBeUndefined()
    await loadOlderButton.trigger('click')
    await flushPromises()
    expect(fetchMock.mock.calls[3][0]).toContain('/api/v1/validations/V-01?limit=20&before=31')
    expect(page.findAll('tbody tr')).toHaveLength(2)
  })
})
