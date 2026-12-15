import { expect, test } from '@playwright/test'

// Flujo crítico de F0: la nota viaja API → outbox → cola → Worker y la UI la muestra procesada.
test('crear una nota y verla procesada por el Worker', async ({ page }) => {
  const title = `Nota E2E ${crypto.randomUUID().slice(0, 8)}`

  await page.goto('/samples/notes')
  await page.getByRole('link', { name: 'Nueva nota' }).click()
  await page.getByLabel('Título').fill(title)
  await page.getByRole('button', { name: 'Guardar' }).click()

  await expect(page.getByText('Nota creada')).toBeVisible()
  const row = page.getByRole('row', { name: new RegExp(title) })
  await expect(row).toBeVisible()
  await expect(row.getByText('Procesada')).toBeVisible({ timeout: 15_000 })
})

test('el formulario exige el título', async ({ page }) => {
  await page.goto('/samples/notes/new')

  await page.getByRole('button', { name: 'Guardar' }).click()

  await expect(page.getByRole('alert')).toHaveText('El título es obligatorio.')
})
