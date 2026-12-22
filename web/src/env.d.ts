/// <reference types="vite/client" />

interface ImportMetaEnv {
  // Base address of the boarding API, e.g. http://localhost:5180, from .env.development or the build's environment.
  readonly VITE_API_URL?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
