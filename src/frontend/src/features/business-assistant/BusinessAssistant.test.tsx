import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { expect, it, vi } from 'vitest';
import { BusinessAssistant, assistantGateway } from './BusinessAssistant';

it('keeps the question after a provider failure and shows the server answer with source actions', async () => {
  const user = userEvent.setup();
  const source = {
    sourceId: 'S1',
    documentType: 'Contract',
    documentId: 'contract',
    code: 'HD-2026-000001',
    status: 'Draft',
    currentHandler: null,
  };
  const gateway = {
    ...assistantGateway,
    context: vi.fn().mockResolvedValue({ items: [source], totalCount: 1, truncated: false }),
    ask: vi
      .fn()
      .mockRejectedValueOnce(new Error('AI chưa sẵn sàng'))
      .mockResolvedValueOnce({
        answer: 'HD-2026-000001 · Bản nháp.',
        retrievedAtUtc: '2026-12-21T10:00:00Z',
        sources: [source],
        totalCount: 1,
        truncated: false,
      }),
  };
  render(<BusinessAssistant accountId="owner" permissions={['CONTRACT_VIEW']} gateway={gateway} />);
  await screen.findByRole('option', { name: /HD-2026-000001/ });
  await user.selectOptions(screen.getByRole('combobox', { name: 'Hồ sơ cụ thể' }), 'S1');
  await user.type(screen.getByRole('textbox', { name: 'Câu hỏi' }), 'Trạng thái hồ sơ?');
  await user.click(screen.getByRole('button', { name: 'Gửi câu hỏi' }));
  await screen.findByRole('alert');
  expect(screen.getByRole('textbox', { name: 'Câu hỏi' })).toHaveValue('Trạng thái hồ sơ?');
  await user.click(screen.getByRole('button', { name: 'Gửi câu hỏi' }));
  expect(await screen.findByText('HD-2026-000001 · Bản nháp.')).toBeInTheDocument();
  expect(screen.getByText(/Dữ liệu nạp lúc/)).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Mở HD-2026-000001' })).toBeInTheDocument();
  expect(gateway.ask).toHaveBeenLastCalledWith('Trạng thái hồ sơ?', 'visible', '', source);
  expect(screen.queryByRole('button', { name: 'Trình duyệt' })).not.toBeInTheDocument();
});

it('clears answers when permissions change', async () => {
  const user = userEvent.setup();
  const gateway = {
    ...assistantGateway,
    context: vi.fn().mockResolvedValue({ items: [], totalCount: 0, truncated: false }),
    ask: vi
      .fn()
      .mockResolvedValue({ answer: 'Dữ liệu cũ', sources: [], totalCount: 0, truncated: false }),
  };
  const { rerender } = render(
    <BusinessAssistant permissions={['CONTRACT_VIEW']} gateway={gateway} />
  );
  await waitFor(() => expect(screen.getByRole('button', { name: 'Gửi câu hỏi' })).toBeDisabled());
  await user.type(screen.getByRole('textbox', { name: 'Câu hỏi' }), 'Hỏi');
  await user.click(screen.getByRole('button', { name: 'Gửi câu hỏi' }));
  await screen.findByText('Dữ liệu cũ');
  rerender(<BusinessAssistant permissions={['PAYMENT_VIEW']} gateway={gateway} />);
  await waitFor(() => expect(screen.queryByText('Dữ liệu cũ')).not.toBeInTheDocument());
});
