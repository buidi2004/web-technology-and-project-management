import { afterEach, expect, test, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { ApplyDialog, createApplicationApi } from '@/features/applications'

afterEach(cleanup)
const page = (items: unknown[]) => Response.json({ items, page: 1, pageSize: 20, totalItems: items.length })
function mount(send: typeof fetch) {
  render(<MemoryRouter><ApplyDialog api={createApplicationApi(send)} postId="abc" postTitle="Frontend" /></MemoryRouter>)
}

test('đơn đã rút vẫn chặn nộp lại', async () => {
  const send = vi.fn().mockResolvedValue(page([{ applicationId: '42', status: 'WITHDRAWN' }]))
  mount(send)
  expect((await screen.findByRole('link')).getAttribute('href')).toBe('/student/applications/42')
  expect(send.mock.calls[0][0]).toBe('/api/v1/applications/me?postId=abc')
  expect(screen.queryByRole('button')).toBeNull()
})

test('chỉ gửi CV đang hoạt động và ghi chú đã trim', async () => {
  const send = vi.fn().mockResolvedValueOnce(page([])).mockResolvedValueOnce(page([
    { cvId: 'a', originalFilename: 'old.pdf', archivedAt: '2026-01-01', sizeBytes: 10 },
    { cvId: 'b', originalFilename: 'new.pdf', archivedAt: null, sizeBytes: 10 },
  ])).mockResolvedValueOnce(Response.json({ applicationId: '1', status: 'SUBMITTED' }))
  mount(send)
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Ứng tuyển' }))
  const picker = await screen.findByRole('combobox')
  expect(screen.queryByText(/old.pdf/)).toBeNull()
  const button = screen.getByRole('button', { name: 'Gửi đơn' })
  expect(button.hasAttribute('disabled')).toBe(true)
  await user.selectOptions(picker, 'b')
  await user.type(screen.getByRole('textbox'), ' Xin chào ')
  await user.click(button)
  await screen.findByRole('link')
  expect(JSON.parse(send.mock.calls[2][1].body)).toEqual({ postId: 'abc', cvId: 'b', note: 'Xin chào' })
})

test('xử lý lỗi theo mã và tải lại khi chưa có CV', async () => {
  const send = vi.fn().mockResolvedValueOnce(Response.json({ code: 'RETRY_LATER' }, { status: 503 }))
    .mockResolvedValueOnce(page([])).mockResolvedValueOnce(page([]))
  mount(send)
  const user = userEvent.setup()
  await screen.findByText(/Hệ thống đang bận/)
  await user.click(screen.getByText('Tải lại'))
  await user.click(await screen.findByRole('button', { name: 'Ứng tuyển' }))
  await screen.findByText(/Chưa có CV/)
  expect(screen.getByRole('button', { name: 'Gửi đơn' }).hasAttribute('disabled')).toBe(true)
})
