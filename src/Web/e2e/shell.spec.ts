import { expect, test } from '@playwright/test'

test.use({ colorScheme: 'light' })

test('una ruta desconocida muestra la página 404', async ({ page }) => {
  await page.goto('/ruta-que-no-existe')

  await expect(
    page.getByRole('heading', { name: 'Página no encontrada' }),
  ).toBeVisible()
  await page.getByRole('link', { name: 'Volver al inicio' }).click()
  await expect(page.getByRole('heading', { name: 'Inicio' })).toBeVisible()
})

test('el usuario alterna entre tema claro y oscuro', async ({ page }) => {
  await page.goto('/')
  const html = page.locator('html')

  await page.getByRole('button', { name: 'Usar tema oscuro' }).click()
  await expect(html).toHaveClass(/dark/)

  await page.getByRole('button', { name: 'Usar tema claro' }).click()
  await expect(html).not.toHaveClass(/dark/)
})
