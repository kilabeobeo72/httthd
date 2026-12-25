import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, expect, it, vi } from 'vitest';
import { ContractPaper } from './ContractPaper';
import type { ContractItem } from './contractGateway';
import { createContractPdf } from './contractPdf';

vi.mock('./contractPdf', () => ({ createContractPdf: vi.fn() }));
const contract = { code: 'HD-01', customerName: 'Hải Đăng' } as ContractItem;

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

it('xem lại đúng tệp đã tạo, bỏ bản cũ khi sửa nội dung', async () => {
  const user = userEvent.setup();
  const revoke = vi.fn();
  vi.stubGlobal('URL', { createObjectURL: () => 'blob:hop-dong', revokeObjectURL: revoke });
  vi.mocked(createContractPdf).mockResolvedValue(new File(['pdf'], 'HD-01.pdf'));
  const view = render(<ContractPaper contract={contract} busy={false} />);
  await user.click(screen.getByText('Tạo PDF'));
  expect(await screen.findByRole('link', { name: 'Xem bản PDF' })).toHaveAttribute('href', 'blob:hop-dong');
  expect(createContractPdf).toHaveBeenCalledWith(contract, undefined);
  expect(screen.getByRole('status').parentElement?.id).toBe('app-notifications');
  await user.click(screen.getByLabelText('Đóng thông báo'));
  expect(screen.queryByRole('status')).toBeNull();
  view.rerender(<ContractPaper contract={{ ...contract, value: 50000 }} busy={false} />);
  expect(revoke).toHaveBeenCalledWith('blob:hop-dong');
  expect(screen.queryByText('Xem bản PDF')).toBeNull();
  expect(screen.getByText('Tạo PDF')).toBeEnabled();
});

it('cho phép tạo lại sau khi tạo PDF lỗi', async () => {
  const user = userEvent.setup();
  vi.mocked(createContractPdf).mockRejectedValueOnce(new Error());
  render(<ContractPaper contract={contract} busy={false} />);
  await user.click(screen.getByText('Tạo PDF'));
  expect(await screen.findByText('Không thể tạo bản hợp đồng.')).toBeVisible();
  expect(screen.getByText('Tạo PDF')).toBeEnabled();
});
