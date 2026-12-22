// Where the API runs and whose clock the page shows times in. Override with VITE_API_URL.
export const apiBaseUrl: string = import.meta.env.VITE_API_URL ?? 'http://localhost:5180'
export const operatorTimeZone = 'Europe/Zagreb'
export const pageSize = 20
