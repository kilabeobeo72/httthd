import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { WorkflowConfig } from './WorkflowConfig';
import { workflowGateway, type Definition, type DefinitionInput } from './workflowGateway';

describe('WorkflowConfig', () => {
  it('creates a configured draft and publishes it for new submissions', async () => {
    const user = userEvent.setup();
    const rows: Definition[] = [];
    const gateway = {
      ...workflowGateway,
      types: vi
        .fn()
        .mockResolvedValue([
          { code: 'Contract', name: 'Hợp đồng', isEnabled: true, isSupported: true, version: 1 },
        ]),
      roles: vi.fn().mockResolvedValue([{ id: 'sales', code: 'SALES', name: 'Kinh doanh' }]),
      assignees: vi.fn().mockResolvedValue([{ id: 'reviewer', name: 'Nguyễn An' }]),
      definitions: vi.fn(async () => [...rows]),
      saveDefinition: vi.fn(async (input: DefinitionInput) => {
        const row = { ...input, id: 'definition', revision: 1, rowVersion: 1, status: 'Draft' };
        rows.push(row);
        return row;
      }),
      publish: vi.fn(async () => {
        rows[0] = { ...rows[0], status: 'Published', rowVersion: 2 };
        return rows[0];
      }),
    };
    render(<WorkflowConfig gateway={gateway} />);
    await screen.findByRole('button', { name: 'Hợp đồng · Đang dùng' });
    await user.type(screen.getByLabelText('Tên quy trình'), 'Duyệt hợp đồng');
    await user.type(screen.getByLabelText('Tên bước 1'), 'Kiểm tra hồ sơ');
    await user.selectOptions(screen.getByLabelText('Vai trò bước 1'), 'sales');
    await screen.findByRole('option', { name: 'Nguyễn An' });
    await user.selectOptions(screen.getByLabelText('Người xử lý bước 1'), 'reviewer');
    await user.click(screen.getByRole('button', { name: 'Lưu bản nháp' }));
    expect(await screen.findByText('Đã lưu bản nháp quy trình.')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Xuất bản phiên bản 1' }));
    expect(
      await screen.findByText('Đã xuất bản quy trình cho các lượt trình duyệt mới.')
    ).toBeInTheDocument();
    expect(screen.getByText(/Phiên bản 1 · Đang áp dụng/)).toBeInTheDocument();
  });
});
