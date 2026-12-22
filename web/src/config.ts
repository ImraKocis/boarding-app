// Where the API runs (VITE_API_URL, see .env.development) and whose clock the page shows times in.
export const apiBaseUrl: string = requireSetting('VITE_API_URL', import.meta.env.VITE_API_URL)
export const operatorTimeZone = 'Europe/Zagreb'
export const pageSize = 20

// A missing address must fail at start, not as "could not reach the service" on every lookup.
function requireSetting(name: string, value: string | undefined): string {
  if (!value) throw new Error(`${name} is not set. Set it in the environment or a .env file, e.g. ${name}=http://localhost:5180.`)
  return value
}
