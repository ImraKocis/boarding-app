import { createRouter, type RouterHistory } from 'vue-router'
import HomePage from './pages/HomePage.vue'
import NotFoundPage from './pages/NotFoundPage.vue'
import ValidationHistoryPage from './pages/ValidationHistoryPage.vue'

// Two pages; any other path is "not found". The browser history is passed in, so tests can use memory.
export function createAppRouter(history: RouterHistory) {
  return createRouter({
    history,
    routes: [
      { path: '/', name: 'home', component: HomePage },
      { path: '/validation-history', name: 'validation-history', component: ValidationHistoryPage },
      { path: '/:unknownPath(.*)*', name: 'not-found', component: NotFoundPage },
    ],
  })
}
